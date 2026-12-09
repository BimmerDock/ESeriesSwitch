using System.IO;
using ESeriesSwitch.Localization;

namespace ESeriesSwitch.Services
{
    public sealed record EnvStatus(
        ToolMode Mode,
        string EdiabasBin,
        string? ConfigDirValue,
        bool PathContainsEdiabas,
        IReadOnlyList<string> Warnings);

    /// <summary>
    /// Switches the system-wide (HKLM) environment variables between the legacy E-series tools
    /// (INPA, WinKFP, NCS Expert, Tool32) and the factory ISTA+. The work is done by the shared
    /// BimmerDock.Ediabas library (<see cref="EdiabasEnvironment"/>); this class adds the Switch's own
    /// translated warnings and backup folder.
    /// </summary>
    public static class EnvironmentSwitcher
    {
        public const string ConfigDirName = EdiabasEnvironment.ConfigDirName;

        public static string BackupDir { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ESeriesSwitch", "Backups");

        /// <summary>The EDIABAS\BIN folder the app works with. Refreshed by <see cref="GetStatus"/>.</summary>
        public static string EdiabasBin => EdiabasEnvironment.EdiabasBin;

        public static EnvStatus GetStatus()
        {
            var status = EdiabasEnvironment.GetStatus();
            var warnings = new List<string>();

            if (status.ConfigDirFolderMissing)
                warnings.Add(Loc.T("WarnConfigDirMissingFolder", ConfigDirName, status.ConfigDirValue));
            else if (status.EdiabasBinMissing)
                warnings.Add(Loc.T("WarnFolderMissing", status.EdiabasBin));

            // User-level variables can override the system ones. They are only reported, never changed.
            if (status.UserConfigVarSet)
                warnings.Add(Loc.T("WarnUserVar", ConfigDirName));
            if (status.UserPathHasEdiabas)
                warnings.Add(Loc.T("WarnUserPath"));

            return new EnvStatus(status.Mode, status.EdiabasBin, status.ConfigDirValue, status.PathContainsEdiabas, warnings);
        }

        /// <summary>Switches to the given mode. Returns the path of the backup file.</summary>
        public static string SwitchTo(ToolMode target)
        {
            try
            {
                var backup = EdiabasEnvironment.SwitchTo(target, BackupDir);
                Log.Info($"Switched to {target} (backup {Path.GetFileName(backup)})");
                return backup;
            }
            catch (Exception ex)
            {
                Log.Error($"Switching to {target} failed", ex);
                throw;
            }
        }

        public static void RestartComputer()
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("shutdown", "/r /t 5")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            });
        }
    }
}
