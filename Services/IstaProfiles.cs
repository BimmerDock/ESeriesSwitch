using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using Microsoft.Win32;

namespace ESeriesSwitch.Services
{
    /// <summary>Whose settings are in the registry keys both ISTA+ versions use.</summary>
    public enum IstaRegistryState
    {
        Empty,
        Standalone,
        Aos,
        /// <summary>One version was installed over the settings of the other.</summary>
        Mixed,
        Unknown
    }

    /// <summary>No settings of this version were saved yet, so there is nothing to switch to.</summary>
    public sealed class IstaProfileMissingException(IstaKind kind) : Exception($"No saved settings of {kind}")
    {
        public IstaKind Kind { get; } = kind;
    }

    /// <summary>
    /// Both ISTA+ versions keep their settings in the same registry keys (Rheingold and ISTA below
    /// SOFTWARE\BMWGroup\ISPI, in HKLM and HKCU) and these override their configuration files, so only one version
    /// can work properly at a time. This class swaps the contents of these keys.
    /// No ISTA+ value is written from here: what is in the keys is saved as the active version's settings, so whatever
    /// a newer version writes is picked up. Two values are only used to tell the versions apart.
    /// </summary>
    public sealed class IstaProfiles
    {
        const string SharedKey = @"SOFTWARE\BMWGroup\ISPI";
        const string LmRheingold = @"HKLM\Rheingold", LmIsta = @"HKLM\ISTA", CuRheingold = @"HKCU\Rheingold", CuIsta = @"HKCU\ISTA";
        static readonly string[] Roots = [LmRheingold, LmIsta, CuRheingold, CuIsta];

        static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

        readonly Lock _gate = new();
        readonly string _folder;
        readonly string _backupFolder;
        readonly Func<string, bool, RegistryKey?> _openHive;

        /// <param name="folder">Where the saved settings are.</param>
        /// <param name="backupFolder">Where the previous state goes before every change.</param>
        /// <param name="openHive">Opens the key that holds the shared keys of "HKLM" / "HKCU": writable (created if needed) or read-only (null if missing).</param>
        internal IstaProfiles(string folder, string backupFolder, Func<string, bool, RegistryKey?> openHive)
        {
            _folder = folder;
            _backupFolder = backupFolder;
            _openHive = openHive;
        }

        public static IstaProfiles Default { get; } = Create();

        static IstaProfiles Create()
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ESeriesSwitch", "IstaProfiles");
            if (AppInfo.TestFolder is { } test)
                return new(test, Path.Combine(test, "Backups"), (hive, write) => Open(Registry.CurrentUser, @"Software\ESeriesSwitchTest\" + hive, write));
            return new(folder, EnvironmentSwitcher.BackupDir, OpenRealHive);
        }

        static RegistryKey? Open(RegistryKey root, string path, bool write) => write ? root.CreateSubKey(path) : root.OpenSubKey(path);

        static RegistryKey? OpenRealHive(string hive, bool write)
        {
            if (hive == "HKLM")
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                return Open(hklm, SharedKey, write);
            }
            // The app runs elevated: when another account approved the UAC prompt, HKCU is that account's.
            // ISTA+ runs as the user who is signed in, so that user's settings are the ones to switch.
            using var users = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
            using var user = users.OpenSubKey(SignedInUserSid(), write)
                ?? throw new IOException("The registry of the signed-in user is not loaded.");
            return Open(user, SharedKey, write);
        }

        // ----- state -----

        public IstaRegistryState GetState() => StateOf(Read());

        IstaRegistryState StateOf(RegistryContent content)
        {
            var state = MarkersOf(content);
            // A later AOS version may drop the values it is recognised by: then the version set last counts
            return state == IstaRegistryState.Unknown && LastActive == IstaKind.Aos ? IstaRegistryState.Aos : state;
        }

        static IstaRegistryState MarkersOf(RegistryContent content)
        {
            bool standalone = content.Has(LmIsta, "InstallLocation");
            bool aos = content.Has(LmRheingold, "StealthMode") || content.Has(CuRheingold, "BMW.Rheingold.CoreFramework.OSSModeActive");
            return (standalone, aos) switch
            {
                (true, true) => IstaRegistryState.Mixed,
                (true, false) => IstaRegistryState.Standalone,
                (false, true) => IstaRegistryState.Aos,
                _ => content.Values.Any(v => v.Key.StartsWith("HKLM")) ? IstaRegistryState.Unknown : IstaRegistryState.Empty
            };
        }

        /// <summary>The version whose settings these are, null when it cannot be told.</summary>
        public static IstaKind? KindOf(IstaRegistryState state) => state switch
        {
            IstaRegistryState.Standalone => IstaKind.Standalone,
            IstaRegistryState.Aos => IstaKind.Aos,
            _ => null
        };

        static IstaKind Other(IstaKind kind) => kind == IstaKind.Aos ? IstaKind.Standalone : IstaKind.Aos;

        public bool HasProfile(IstaKind kind) => LoadProfile(kind) != null;

        // ----- saving -----

        /// <summary>
        /// Saves the settings of the active version, so they are there when the other one is needed (and before another
        /// ISTA+ is installed). When a second version was installed over the first, the new one's settings are what the
        /// saved ones of the first do not contain. The registry is only read.
        /// </summary>
        public IstaRegistryState Capture()
        {
            using var _ = _gate.EnterScope();
            var live = Read();
            var state = StateOf(live);
            if (KindOf(state) is { } active)
            {
                SaveProfile(active, live);
                LastActive = active;
            }
            else if (state == IstaRegistryState.Mixed)
            {
                Separate(live);
            }
            return state;
        }

        void Separate(RegistryContent live)
        {
            // The version that was there first: the one active last, or the only one with saved settings
            IstaKind? first = LastActive
                ?? (HasProfile(IstaKind.Aos), HasProfile(IstaKind.Standalone)) switch
                {
                    (true, false) => IstaKind.Aos,
                    (false, true) => IstaKind.Standalone,
                    _ => null
                };
            if (first is not { } known || LoadProfile(known) is not { } saved)
                return;

            var old = saved.Values.ToHashSet();
            var added = new RegistryContent(live.Values.Where(v => !old.Contains(v)).ToList());
            if (KindOf(MarkersOf(added)) == Other(known))
                SaveProfile(Other(known), added);
        }

        // ----- switching -----

        /// <summary>
        /// Puts the saved settings of a version into the registry. The current ones are backed up and, when they belong
        /// to the other version, saved as its settings. If anything fails, the previous state is put back.
        /// </summary>
        public void SwitchTo(IstaKind target)
        {
            using var _ = _gate.EnterScope();
            var before = Capture();
            if (KindOf(before) == target)
                return;
            var profile = LoadProfile(target) ?? throw new IstaProfileMissingException(target);

            var live = Read();
            WriteFile(BackupFile("ista_registry"), live);
            try
            {
                Write(profile);
                if (!Read().SameAs(profile))
                    throw new IOException("The ISTA+ settings in the registry are not the expected ones after the switch.");
            }
            catch (Exception ex)
            {
                Log.Error($"ISTA+ switch to {target} failed, restoring the previous settings", ex);
                Write(live);
                throw;
            }
            LastActive = target;
            Log.Info($"ISTA+ settings switched: {before} -> {target}");
        }

        // ----- registry -----

        RegistryContent Read()
        {
            var values = new List<RegistryItem>();
            foreach (var root in Roots)
            {
                using var hive = _openHive(root[..4], false);
                using var key = hive?.OpenSubKey(root[5..]);
                if (key != null)
                    ReadKey(key, root, values);
            }
            return new RegistryContent(values);
        }

        static void ReadKey(RegistryKey key, string path, List<RegistryItem> values)
        {
            foreach (var name in key.GetValueNames())
            {
                var kind = key.GetValueKind(name);
                var data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                values.Add(new RegistryItem(path, name, kind, RegistryItem.ToText(kind, data)));
            }
            foreach (var name in key.GetSubKeyNames())
            {
                using var sub = key.OpenSubKey(name);
                if (sub != null)
                    ReadKey(sub, path + @"\" + name, values);
            }
        }

        // The four keys are emptied rather than removed when they are needed again: this keeps their permissions
        void Write(RegistryContent content)
        {
            foreach (var root in Roots)
            {
                using var hive = _openHive(root[..4], true)!;
                var name = root[5..];
                var items = content.Values.Where(v => IsBelow(v.Key, root)).ToList();
                if (items.Count == 0)
                {
                    hive.DeleteSubKeyTree(name, throwOnMissingSubKey: false);
                    continue;
                }
                using var key = hive.CreateSubKey(name);
                foreach (var sub in key.GetSubKeyNames())
                    key.DeleteSubKeyTree(sub);
                foreach (var value in key.GetValueNames())
                    key.DeleteValue(value);
                foreach (var item in items)
                {
                    using var sub = item.Key.Length > root.Length ? key.CreateSubKey(item.Key[(root.Length + 1)..]) : null;
                    (sub ?? key).SetValue(item.Name, RegistryItem.FromText(item.Kind, item.Data), item.Kind);
                }
            }
        }

        static bool IsBelow(string key, string root) =>
            key.Equals(root, StringComparison.OrdinalIgnoreCase) || key.StartsWith(root + @"\", StringComparison.OrdinalIgnoreCase);

        // ----- files -----

        string ProfileFile(IstaKind kind) => Path.Combine(_folder, kind + ".json");

        string LastActiveFile => Path.Combine(_folder, "active.txt");

        string BackupFile(string name) => Path.Combine(_backupFolder, $"{name}_{DateTime.Now:yyyyMMdd_HHmmss}.json");

        IstaKind? LastActive
        {
            get => File.Exists(LastActiveFile) && Enum.TryParse<IstaKind>(File.ReadAllText(LastActiveFile).Trim(), out var kind) ? kind : null;
            set
            {
                if (value == LastActive)
                    return;
                Directory.CreateDirectory(_folder);
                File.WriteAllText(LastActiveFile, value.ToString());
            }
        }

        // Null when there is none, or when the file is damaged or does not belong to this version
        RegistryContent? LoadProfile(IstaKind kind)
        {
            try
            {
                if (!File.Exists(ProfileFile(kind)))
                    return null;
                var items = JsonSerializer.Deserialize<List<RegistryItem>>(File.ReadAllText(ProfileFile(kind)));
                if (items == null || items.Count == 0 || items.Any(i => !Roots.Any(root => IsBelow(i.Key, root))))
                    return null;
                foreach (var item in items)
                    RegistryItem.FromText(item.Kind, item.Data);
                var content = new RegistryContent(items);
                var state = MarkersOf(content);
                bool belongs = KindOf(state) == kind || (kind == IstaKind.Aos && state == IstaRegistryState.Unknown);
                return belongs ? content : null;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or FormatException
                or ArgumentException or NullReferenceException)
            {
                Log.Warn($"The saved ISTA+ settings cannot be read ({ProfileFile(kind)}): {ex.Message}");
                return null;
            }
        }

        void SaveProfile(IstaKind kind, RegistryContent content)
        {
            var file = ProfileFile(kind);
            if (LoadProfile(kind)?.SameAs(content) == true)
                return;
            if (File.Exists(file))
            {
                Directory.CreateDirectory(_backupFolder);
                File.Copy(file, BackupFile("ista_" + kind), overwrite: true);
            }
            WriteFile(file, content);
            Log.Info($"ISTA+ settings saved: {kind} ({content.Values.Count} values)");
        }

        // Through a temporary file: an interrupted write never damages the saved settings
        static void WriteFile(string file, RegistryContent content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(content.Values, Json));
            File.Move(file + ".tmp", file, overwrite: true);
        }

        // ----- the signed-in user -----

        static string SignedInUserSid()
        {
            var user = SessionInfo(WTSUserName);
            var domain = SessionInfo(WTSDomainName);
            if (user.Length > 0)
            {
                try
                {
                    return new NTAccount(domain, user).Translate(typeof(SecurityIdentifier)).Value;
                }
                catch (Exception ex) when (ex is IdentityNotMappedException or SystemException)
                {
                    Log.Warn($"The signed-in user cannot be identified, using the app's own: {ex.Message}");
                }
            }
            return WindowsIdentity.GetCurrent().User!.Value;
        }

        static string SessionInfo(int what)
        {
            if (!WTSQuerySessionInformation(IntPtr.Zero, WTS_CURRENT_SESSION, what, out var buffer, out _))
                return "";
            try
            {
                return Marshal.PtrToStringUni(buffer) ?? "";
            }
            finally
            {
                WTSFreeMemory(buffer);
            }
        }

        const int WTS_CURRENT_SESSION = -1, WTSUserName = 5, WTSDomainName = 7;

        [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, EntryPoint = "WTSQuerySessionInformationW", SetLastError = true)]
        static extern bool WTSQuerySessionInformation(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytes);

        [DllImport("wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr memory);
    }

    /// <summary>One registry value: Key is e.g. "HKLM\Rheingold", Data its text form (see <see cref="ToText"/>).</summary>
    sealed record RegistryItem(string Key, string Name, RegistryValueKind Kind, string Data)
    {
        internal static string ToText(RegistryValueKind kind, object? data) => kind switch
        {
            RegistryValueKind.String or RegistryValueKind.ExpandString => (string?)data ?? "",
            RegistryValueKind.DWord => ((int)data!).ToString(),
            RegistryValueKind.QWord => ((long)data!).ToString(),
            RegistryValueKind.MultiString => JsonSerializer.Serialize((string[])data!),
            RegistryValueKind.Binary or RegistryValueKind.None => Convert.ToBase64String((byte[]?)data ?? []),
            _ => throw new NotSupportedException($"Registry value type {kind} is not supported.")
        };

        internal static object FromText(RegistryValueKind kind, string text) => kind switch
        {
            RegistryValueKind.String or RegistryValueKind.ExpandString => text,
            RegistryValueKind.DWord => int.Parse(text),
            RegistryValueKind.QWord => long.Parse(text),
            RegistryValueKind.MultiString => JsonSerializer.Deserialize<string[]>(text)!,
            RegistryValueKind.Binary or RegistryValueKind.None => Convert.FromBase64String(text),
            _ => throw new FormatException($"Registry value type {kind} is not supported.")
        };
    }

    sealed record RegistryContent(List<RegistryItem> Values)
    {
        internal bool Has(string key, string name) => Values.Any(v =>
            v.Key.Equals(key, StringComparison.OrdinalIgnoreCase) && v.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        internal bool SameAs(RegistryContent other) => Values.ToHashSet().SetEquals(other.Values);
    }
}
