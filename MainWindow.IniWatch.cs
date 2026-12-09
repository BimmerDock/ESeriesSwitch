using System.IO;
using System.Windows.Threading;
using ESeriesSwitch.Services;

namespace ESeriesSwitch
{
    // The EDIABAS INI files can change outside the app (the ESeries Link sets the ICOM on reserve, a text editor...):
    // the interface card follows them, and every change is logged with what EDIABAS is set to now.
    public partial class MainWindow
    {
        readonly List<FileSystemWatcher> _iniWatchers = [];
        string _watchedFolders = "";
        DispatcherTimer? _iniSettle;
        string? _iniSignature;
        string? _ediabasSnapshot;
        bool _ownIniChange;

        /// <summary>
        /// An address is being typed (or changed and not saved yet): reading the INI again would overwrite it. Only while
        /// the address row is shown: for Offline it is hidden, and its Save button keeps whatever state it had.
        /// </summary>
        bool EditingHost => HostRow.Visibility == System.Windows.Visibility.Visible
                            && (SaveHostButton.IsEnabled || HostBox.IsKeyboardFocusWithin);

        /// <summary>Call right before the app itself writes an INI file: the log then says who changed it.</summary>
        void OwnIniChange() => _ownIniChange = true;

        /// <summary>After the card was read: logs what changed, and watches the folders of the INI files.</summary>
        void NoteEdiabas()
        {
            _iniSignature = IniSignature();
            var snapshot = DescribeEdiabas();
            if (snapshot != _ediabasSnapshot)
            {
                Log.Info(_ediabasSnapshot == null
                    ? $"EDIABAS ({EnvironmentSwitcher.EdiabasBin}): {snapshot}"
                    : $"EDIABAS changed {(_ownIniChange ? "by the Switch" : "outside the Switch")}: {snapshot}");
                _ediabasSnapshot = snapshot;
            }
            _ownIniChange = false;
            WatchIniFolders();
        }

        static string DescribeEdiabas()
        {
            static string Safe(Func<string?> read)
            {
                try
                {
                    return read() ?? "-";
                }
                catch (Exception ex)
                {
                    return "? (" + ex.GetType().Name + ")";
                }
            }
            return $"Interface {Safe(EdiabasConfig.ReadInterface)}, LoadWin64 {Safe(EdiabasConfig.ReadLoadWin64)}, " +
                   $"ICOM_P {Safe(EdiabasConfig.ReadIcomHost)}, ENET {Safe(() => EdiabasConfig.ReadEnetVariant(out _, out _).ToString())} " +
                   $"{Safe(EdiabasConfig.ReadEnetHost)}, K+DCAN {Safe(EdiabasConfig.ReadKDcanPort)}, NFS {Safe(() => NfsConfig.Read()?.Interface)}";
        }

        static IEnumerable<string> IniFiles()
        {
            yield return EdiabasConfig.IniPath;
            yield return EdiabasConfig.RplusIniPath;
            yield return EdiabasConfig.ObdIniPath;
            string? nfs = null;
            try
            {
                nfs = NfsConfig.FindIniPath();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
            }
            if (nfs != null)
                yield return nfs;
        }

        // What the files look like on disk: changes when anyone writes one of them
        static string IniSignature() => string.Join("|", IniFiles().Select(path =>
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? $"{info.LastWriteTimeUtc.Ticks}:{info.Length}" : "-";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                return "?";
            }
        }));

        void WatchIniFolders()
        {
            var folders = IniFiles().Select(Path.GetDirectoryName).OfType<string>()
                .Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var key = string.Join("|", folders);
            if (key == _watchedFolders)
                return;
            StopIniWatch();
            _watchedFolders = key;
            foreach (var folder in folders)
            {
                try
                {
                    var watcher = new FileSystemWatcher(folder, "*.ini")
                    {
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                    };
                    watcher.Changed += OnIniEvent;
                    watcher.Created += OnIniEvent;
                    watcher.Renamed += OnIniEvent;
                    watcher.EnableRaisingEvents = true;
                    _iniWatchers.Add(watcher);
                }
                catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
                {
                    Log.Warn($"Cannot watch {folder}: {ex.Message}");
                }
            }
        }

        void StopIniWatch()
        {
            foreach (var watcher in _iniWatchers)
                watcher.Dispose();
            _iniWatchers.Clear();
            _watchedFolders = "";
        }

        // A save raises several events: one look after they settle
        void OnIniEvent(object sender, FileSystemEventArgs e) => Dispatcher.BeginInvoke(() =>
        {
            _iniSettle ??= new DispatcherTimer(TimeSpan.FromMilliseconds(400), DispatcherPriority.Background, OnIniSettled, Dispatcher);
            _iniSettle.Stop();
            _iniSettle.Start();
        });

        void OnIniSettled(object? sender, EventArgs e)
        {
            _iniSettle?.Stop();
            if (IniSignature() == _iniSignature)
                return;
            // An address being typed is not overwritten; the card is read again after it is saved
            if (EditingHost)
                return;
            RefreshInterface();
        }
    }
}
