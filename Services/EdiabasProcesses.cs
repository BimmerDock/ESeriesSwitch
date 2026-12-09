using System.Diagnostics;
using System.IO;

namespace ESeriesSwitch.Services
{
    /// <summary>
    /// The background processes of the E-series EDIABAS (EDIABAS server, IFH server and proxy). When a tool hangs or is
    /// killed during communication they can stay stuck (IFH-0009 / IFH-0018 errors until a reboot). Stopping them is
    /// safe while no tool uses EDIABAS: the next INPA / Tool32 / NCS Expert / WinKFP start launches them again.
    /// </summary>
    public static class EdiabasProcesses
    {
        // EDIABAS 7.x server side; started on demand by api32.dll / api64.dll
        static readonly string[] ServerNames =
        [
            "ebas32", "ebas64", "ebasmt32", "ebasmt64", "ifhsrv32", "ifhsrv64", "ifhpro32", "ifhpro64",
            "api32", "api64", "apital32", "apital64",
        ];

        // Programs that use EDIABAS: stopping the servers under them breaks their session
        static readonly (string Process, string Name)[] ToolNames =
        [
            ("INPALOAD", "INPA"), ("INPA", "INPA"), ("INPA_IST", "INPA"), ("Tool32", "Tool32"),
            ("NCSEXPER", "NCS Expert"), ("winkfp", "WinKFP"), ("winkfpt", "WinKFP"), ("nfs", "WinKFP / NFS"),
            ("Best2Win", "Best/2"), ("ISTAGUI", "ISTA+"), ("ESeriesStudio", "ESeries Studio"),
        ];

        /// <summary>The EDIABAS background processes running from the E-series EDIABAS\BIN folder.</summary>
        public static List<Process> FindServers()
        {
            var bin = NormalizeFolder(EnvironmentSwitcher.EdiabasBin);
            var found = new List<Process>();
            foreach (var name in ServerNames)
            {
                foreach (var process in Process.GetProcessesByName(name))
                {
                    // Only this EDIABAS: ISTA+ brings its own copy with the same names
                    string? path = null;
                    try
                    {
                        path = process.MainModule?.FileName;
                    }
                    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                    {
                    }
                    if (path != null && string.Equals(NormalizeFolder(Path.GetDirectoryName(path)), bin, StringComparison.OrdinalIgnoreCase))
                        found.Add(process);
                    else
                        process.Dispose();
                }
            }
            return found;
        }

        /// <summary>Names of the running programs that use EDIABAS (each once).</summary>
        public static List<string> RunningTools()
        {
            var names = new List<string>();
            foreach (var (processName, name) in ToolNames)
            {
                var processes = Process.GetProcessesByName(processName);
                if (processes.Length > 0 && !names.Contains(name))
                    names.Add(name);
                foreach (var process in processes)
                    process.Dispose();
            }
            return names;
        }

        /// <summary>Stops the EDIABAS background processes. Returns how many stopped and the names of those that did not.</summary>
        public static (int Stopped, List<string> Failed) Stop()
        {
            int stopped = 0;
            var failed = new List<string>();
            foreach (var process in FindServers())
            {
                using (process)
                {
                    var name = $"{process.ProcessName}.exe ({process.Id})";
                    try
                    {
                        process.Kill();
                        if (process.WaitForExit(5000))
                        {
                            stopped++;
                            Log.Info($"EDIABAS restart: stopped {name}");
                            continue;
                        }
                    }
                    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
                    {
                        // Already exited: nothing to do
                        if (ex is InvalidOperationException)
                        {
                            stopped++;
                            continue;
                        }
                        Log.Warn($"EDIABAS restart: {name} could not be stopped: {ex.Message}");
                    }
                    failed.Add(name);
                }
            }
            return (stopped, failed);
        }

        static string NormalizeFolder(string? folder) =>
            string.IsNullOrEmpty(folder) ? "" : Path.GetFullPath(Environment.ExpandEnvironmentVariables(folder)).TrimEnd(Path.DirectorySeparatorChar);
    }
}
