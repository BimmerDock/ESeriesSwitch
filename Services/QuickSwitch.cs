using System.IO;
using System.Windows;
using System.Windows.Shell;
using ESeriesSwitch.Localization;

namespace ESeriesSwitch.Services
{
    /// <summary>
    /// Switching without opening the window: command-line arguments, the taskbar jump list (right-click on the
    /// pinned icon) and a desktop shortcut that toggles between the two modes, with a hotkey.
    /// </summary>
    public static class QuickSwitch
    {
        public const string ArgESeries = "--eseries";
        public const string ArgIsta = "--ista";
        public const string ArgToggle = "--toggle";

        public const string Hotkey = "Ctrl+Alt+S";

        static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "ESeriesSwitch.exe");

        // Plain ASCII on purpose: WScript.Shell cannot save a shortcut whose name contains "⇄"
        public static string DesktopShortcutPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "E-Series - ISTA+ Switch.lnk");

        public static bool DesktopShortcutExists => File.Exists(DesktopShortcutPath);

        /// <summary>
        /// Creates (or updates, e.g. after the exe was moved) the desktop shortcut that toggles the mode.
        /// Windows only honours a shortcut hotkey for shortcuts on the desktop or in the Start menu.
        /// </summary>
        public static void CreateDesktopShortcut()
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("WScript.Shell is not available.");
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(DesktopShortcutPath);
            shortcut.TargetPath = ExePath;
            shortcut.Arguments = ArgToggle;
            shortcut.WorkingDirectory = Path.GetDirectoryName(ExePath);
            shortcut.IconLocation = ExePath + ",0";
            shortcut.Description = Loc.T("QuickShortcutDescription");
            shortcut.Hotkey = Hotkey.ToUpperInvariant();
            shortcut.Save();
        }

        /// <summary>Right-click menu of the taskbar / Start icon: "Switch to E-series tools" and "Switch to ISTA+".</summary>
        public static void ConfigureJumpList(Application app)
        {
            try
            {
                var list = new JumpList { ShowRecentCategory = false, ShowFrequentCategory = false };
                list.JumpItems.Add(Task(Loc.T("JumpToESeries"), ArgESeries));
                list.JumpItems.Add(Task(Loc.T("JumpToIsta"), ArgIsta));
                JumpList.SetJumpList(app, list);
                list.Apply();
            }
            catch
            {
                // The jump list is a convenience; never fail the start because of it
            }
        }

        static JumpTask Task(string title, string arguments) => new()
        {
            Title = title,
            Arguments = arguments,
            ApplicationPath = ExePath,
            IconResourcePath = ExePath,
            IconResourceIndex = 0
        };
    }
}
