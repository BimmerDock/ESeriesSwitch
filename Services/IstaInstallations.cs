using System.Diagnostics;
using System.IO;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace ESeriesSwitch.Services
{
    /// <summary>The two kinds of ISTA+ that can be installed next to each other.</summary>
    public enum IstaKind
    {
        /// <summary>ISTA+ Standalone: works offline.</summary>
        Standalone,

        /// <summary>ISTA+ downloaded from BMW's Aftersales Online System: needs the portal and a licence.</summary>
        Aos
    }

    /// <summary>An installed ISTA+. The version is null when it cannot be read.</summary>
    public sealed record IstaInstallation(IstaKind Kind, string ExePath, string? Version)
    {
        // <TRIC>\ISTA\TesterGUI\bin\Release\ISTAGUI.exe: the tools installed with it are next to the ISTA folder
        string ProgramFolder => Path.GetFullPath(Path.Combine(ExePath, @"..\..\..\..\.."));

        // Protocols and other data: each kind has its own folder
        string DataFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "BMW", Kind == IstaKind.Aos ? "ISTA" : "ISPI");

        /// <summary>Whether a shortcut with this target belongs to this ISTA+: the program, its tools or its data.</summary>
        public bool Owns(string? target) => target != null
            && (IsBelow(target, ProgramFolder) || IsBelow(target, DataFolder));

        static bool IsBelow(string path, string folder) =>
            (path.TrimEnd('\\') + @"\").StartsWith(folder.TrimEnd('\\') + @"\", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Finds the installed ISTA+ versions on any drive. It only looks at the places an installation leaves a trace in and
    /// at the usual folders of every fixed drive; it never walks a whole disk.
    /// </summary>
    public static class IstaInstallations
    {
        const string IstaFolder = @"BMW\ISPI\TRIC\ISTA";
        const string ExeInIsta = @"TesterGUI\bin\Release\ISTAGUI.exe";
        const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

        /// <summary>At most one installation of each kind: the first one found (installed programs come first).</summary>
        public static List<IstaInstallation> Find()
        {
#if DEBUG
            // Test hook: ESS_TEST_ISTA_EXES=<path;path> replaces the search
            if (Environment.GetEnvironmentVariable("ESS_TEST_ISTA_EXES") is { } test)
                return FromCandidates(test.Split(';', StringSplitOptions.RemoveEmptyEntries));
#endif
            return FromCandidates(
                FromInstalledPrograms()
                    .Concat(FromFileAssociation())
                    .Concat(FromShortcuts())
                    .Concat(FromDrives()));
        }

        internal static List<IstaInstallation> FromCandidates(IEnumerable<string> exePaths)
        {
            var found = new List<IstaInstallation>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var candidate in exePaths)
            {
                try
                {
                    var path = Path.GetFullPath(candidate);
                    if (!seen.Add(path) || !File.Exists(path))
                        continue;
                    var kind = KindOf(path);
                    if (found.All(i => i.Kind != kind))
                        found.Add(new IstaInstallation(kind, path, VersionOf(path)));
                }
                catch (Exception ex) when (IsReadError(ex))
                {
                }
            }
            return [.. found.OrderBy(i => i.Kind)];
        }

        // The AOS version says so in its own configuration file
        static IstaKind KindOf(string exePath)
        {
            var config = exePath + ".config";
            if (!File.Exists(config))
                return IstaKind.Standalone;
            bool aos = XDocument.Load(config).Descendants("add").Any(e =>
                ((string?)e.Attribute("key"))?.EndsWith("OSSModeActive", StringComparison.OrdinalIgnoreCase) == true
                && string.Equals((string?)e.Attribute("value"), "true", StringComparison.OrdinalIgnoreCase));
            return aos ? IstaKind.Aos : IstaKind.Standalone;
        }

        static string? VersionOf(string exePath)
        {
            var info = FileVersionInfo.GetVersionInfo(exePath);
            return info.FileMajorPart == 0 ? null : $"{info.FileMajorPart}.{info.FileMinorPart}.{info.FileBuildPart}";
        }

        static string ExeBelow(string folder) => Path.Combine(folder, IstaFolder, ExeInIsta);

        static IEnumerable<string> FromInstalledPrograms()
        {
            var paths = new List<string>();
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                ReadRegistry(view, hklm =>
                {
                    using var uninstall = hklm.OpenSubKey(UninstallKey);
                    foreach (var name in uninstall?.GetSubKeyNames() ?? [])
                    {
                        using var product = uninstall!.OpenSubKey(name);
                        if (product?.GetValue("DisplayName") is string display
                            && display.StartsWith("BMW Group ISTA", StringComparison.OrdinalIgnoreCase)
                            && product.GetValue("InstallLocation") is string { Length: > 0 } location)
                        {
                            paths.Add(ExeBelow(location));
                            paths.Add(Path.Combine(location, ExeInIsta));
                        }
                    }
                });
            }
            // Written by the Standalone installer
            ReadRegistry(RegistryView.Registry64, hklm =>
            {
                using var ista = hklm.OpenSubKey(@"SOFTWARE\BMWGroup\ISPI\ISTA");
                if (ista?.GetValue("InstallLocation") is string { Length: > 0 } location)
                    paths.Add(Path.Combine(location, ExeInIsta));
            });
            return paths;
        }

        // .istastartcfg files open with the AOS version: "C:\...\ISTAGUI.exe" "%1"
        static IEnumerable<string> FromFileAssociation()
        {
            var paths = new List<string>();
            ReadRegistry(RegistryView.Registry64, hklm =>
            {
                using var key = hklm.OpenSubKey(@"SOFTWARE\Classes\ISTAGui.istastartcfg\shell\open\command");
                if (key?.GetValue(null) is string command && command.StartsWith('"') && command.IndexOf('"', 1) is > 1 and var end)
                    paths.Add(command[1..end]);
            });
            return paths;
        }

        static IEnumerable<string> FromShortcuts()
        {
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 4 };
            foreach (var folder in new[]
            {
                Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.DesktopDirectory,
                Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs,
            })
            {
                var path = Environment.GetFolderPath(folder);
                if (!Directory.Exists(path))
                    continue;
                foreach (var link in Directory.EnumerateFiles(path, "*ISTA*.lnk", options))
                {
                    if (DesktopShortcuts.ReadTarget(link) is { } target
                        && Path.GetFileName(target).Equals("ISTAGUI.exe", StringComparison.OrdinalIgnoreCase))
                        yield return target;
                }
            }
        }

        // <drive>:\BMW\ISPI\TRIC\ISTA, or the same one folder deeper (Program Files, or a folder of the user's choice)
        static IEnumerable<string> FromDrives()
        {
            var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            foreach (var drive in DriveInfo.GetDrives())
            {
                var folders = new List<string>();
                try
                {
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady)
                        continue;
                    folders.Add(drive.Name);
                    folders.AddRange(Directory.EnumerateDirectories(drive.Name, "*", options));
                }
                catch (Exception ex) when (IsReadError(ex))
                {
                }
                foreach (var folder in folders)
                    yield return ExeBelow(folder);
            }
        }

        static void ReadRegistry(RegistryView view, Action<RegistryKey> read)
        {
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                read(hklm);
            }
            catch (Exception ex) when (IsReadError(ex))
            {
            }
        }

        static bool IsReadError(Exception ex) => ex is IOException or UnauthorizedAccessException
            or System.Security.SecurityException or ArgumentException or NotSupportedException or XmlException;
    }
}
