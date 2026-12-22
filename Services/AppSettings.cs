using System.Globalization;
using System.IO;
using System.Text.Json;
using ESeriesSwitch.Localization;

namespace ESeriesSwitch.Services
{
    public sealed class SettingsData
    {
        public string? Language { get; set; }

        /// <summary>Hide the selected E-series shortcuts while ISTA+ mode is active.</summary>
        public bool HideShortcuts { get; set; }

        /// <summary>Selected E-series shortcuts, as keys from <see cref="DesktopShortcuts.KeyOf"/>.</summary>
        public List<string> ShortcutKeys { get; set; } = [];

        /// <summary>Whether the E-series shortcut list is expanded. Expanded until the user collapses it.</summary>
        public bool ShortcutListExpanded { get; set; } = true;

        /// <summary>Hide the selected F/G-series shortcuts (ISTA+, E-Sys …) while E-series mode is active.</summary>
        public bool HideFgShortcuts { get; set; }

        /// <summary>Selected F/G-series shortcuts. A shortcut is never in both lists.</summary>
        public List<string> FgShortcutKeys { get; set; } = [];

        public bool FgShortcutListExpanded { get; set; } = true;

        /// <summary>With two ISTA+ versions: only show the desktop shortcuts of the active one.</summary>
        public bool HideInactiveIstaShortcuts { get; set; } = true;
    }

    /// <summary>
    /// App preferences, stored next to the backups in the app's own folder:
    /// C:\ProgramData\ESeriesSwitch\settings.json
    /// </summary>
    public static class AppSettings
    {
        static string FilePath => AppInfo.TestFolder is { } test ? Path.Combine(test, "settings.json") : Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ESeriesSwitch", "settings.json");

        public static SettingsData Load()
        {
            var data = new SettingsData();
            try
            {
                if (File.Exists(FilePath))
                    data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath)) ?? data;
            }
            catch
            {
                // A corrupt settings file must never stop the app from starting
            }

            // A shortcut belongs to one list only; the E-series list wins if a file was edited by hand
            var eSeries = new HashSet<string>(data.ShortcutKeys, StringComparer.OrdinalIgnoreCase);
            data.FgShortcutKeys.RemoveAll(eSeries.Contains);
            return data;
        }

        public static void Save(SettingsData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, JsonSerializer.Serialize(data));
            }
            catch
            {
                // Not being able to remember a preference is not worth an error dialog
            }
        }

        /// <summary>Saved language, or Hungarian on a Hungarian Windows and English everywhere else.</summary>
        public static AppLanguage LoadLanguage()
        {
            if (Enum.TryParse<AppLanguage>(Load().Language, out var saved))
                return saved;

            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "hu"
                ? AppLanguage.Hungarian
                : AppLanguage.English;
        }
    }
}
