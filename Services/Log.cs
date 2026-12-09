using System.Globalization;
using System.IO;

namespace ESeriesSwitch.Services
{
    /// <summary>
    /// A small file log: one file per day in C:\ProgramData\ESeriesSwitch\Logs. Files older than <see cref="MaxAge"/>
    /// are removed at every start, so the logs never fill the disk.
    /// </summary>
    public static class Log
    {
        static readonly object Gate = new();

        /// <summary>How long a day's log is kept.</summary>
        public static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

        public static string Folder { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "ESeriesSwitch", "Logs");

        static string CurrentFile => Path.Combine(Folder, $"ESeriesSwitch_{DateTime.Now:yyyy-MM-dd}.log");

        public static void Info(string message) => Write("INFO", message);

        public static void Warn(string message) => Write("WARN", message);

        public static void Error(string message, Exception? ex = null) =>
            Write("ERROR", ex == null ? message : $"{message}{Environment.NewLine}{ex}");

        public static void Start(string arguments)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                RemoveOld(new DirectoryInfo(Folder), DateTime.Now - MaxAge);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
            Info($"ESeries Switch {AppInfo.VersionText} started{(arguments.Length > 0 ? " " + arguments : "")} ({Environment.OSVersion})");
        }

        /// <summary>Removes the day files older than the limit (by the day in their name).</summary>
        internal static int RemoveOld(DirectoryInfo folder, DateTime limit)
        {
            int removed = 0;
            foreach (var file in folder.GetFiles("ESeriesSwitch_*.log"))
            {
                var day = file.Name["ESeriesSwitch_".Length..^".log".Length];
                if (!DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    || date >= limit.Date)
                    continue;
                try
                {
                    file.Delete();
                    removed++;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }
            return removed;
        }

        static void Write(string level, string message)
        {
            try
            {
                lock (Gate)
                {
                    Directory.CreateDirectory(Folder);
                    File.AppendAllText(CurrentFile, $"{DateTime.Now:HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Logging must never break the app
            }
        }
    }
}
