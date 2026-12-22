using System.Windows;
using ESeriesSwitch.Localization;
using ESeriesSwitch.Services;

namespace ESeriesSwitch
{
    public partial class App : Application
    {
        const string AppTitle = "E-Series ⇄ ISTA+ Switch";

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Log.Start(string.Join(" ", e.Args));
            DispatcherUnhandledException += (_, args) => Log.Error("Unhandled exception", args.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Error("Unhandled exception", args.ExceptionObject as Exception);
            // Backups older than 30 days go, the newest 5 of each file always stay
            _ = Task.Run(() =>
            {
                int removed = BimmerDock.Ediabas.BackupCleanup.Prune(EnvironmentSwitcher.BackupDir, BimmerDock.Ediabas.BackupCleanup.DefaultMaxAge);
                if (removed > 0)
                    Log.Info($"{removed} backups older than 30 days removed");
            });
            // INI backups stay in the Switch's own folder, next to its environment backups
            IniFile.BackupDirectory = EnvironmentSwitcher.BackupDir;
            Loc.Instance.SetLanguage(AppSettings.LoadLanguage());
            QuickSwitch.ConfigureJumpList(this);

            // --eseries / --ista / --toggle (jump list, desktop shortcut): switch without opening the window
            var arg = e.Args.FirstOrDefault()?.Trim().ToLowerInvariant();
            if (arg is QuickSwitch.ArgESeries or QuickSwitch.ArgIsta or QuickSwitch.ArgToggle)
            {
                if (RunQuickSwitch(arg))
                {
                    Shutdown();
                    return;
                }
            }

            new MainWindow().Show();
        }

        /// <summary>Returns false when the window should open instead (toggle from the partial state).</summary>
        static bool RunQuickSwitch(string arg)
        {
            EnvStatus status;
            try
            {
                status = EnvironmentSwitcher.GetStatus();
            }
            catch (Exception ex)
            {
                Message(Loc.T("ErrReadEnv", Loc.Error(ex)), MessageBoxButton.OK, MessageBoxImage.Error);
                return true;
            }

            ToolMode target;
            if (arg == QuickSwitch.ArgToggle)
            {
                // Partial state: which way to go is the user's decision, so show the window
                if (status.Mode == ToolMode.Mixed)
                    return false;
                target = status.Mode == ToolMode.Ista ? ToolMode.ESeries : ToolMode.Ista;
            }
            else
            {
                target = arg == QuickSwitch.ArgIsta ? ToolMode.Ista : ToolMode.ESeries;
            }

            var settings = AppSettings.Load();
            var modeName = Loc.T(target == ToolMode.ESeries ? "SwitchedESeries" : "SwitchedIsta");

            if (status.Mode == target)
            {
                TryApplyShortcuts(settings, target);
                Message(Loc.T("QuickAlready", modeName), MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }

            if (!EdiabasProcesses.ConfirmNoToolRunning(Message))
                return true;

            // ISTA+ cannot use an ICOM the ESeries Link still holds
            if (target == ToolMode.Ista && !LinkInfo.ConfirmIsta(Message))
                return true;

            try
            {
                EnvironmentSwitcher.SwitchTo(target);
            }
            catch (UnauthorizedAccessException)
            {
                Message(Loc.T("ErrNoPermission"), MessageBoxButton.OK, MessageBoxImage.Error);
                return true;
            }
            catch (Exception ex)
            {
                Message(Loc.T("ErrSwitchFailed", Loc.Error(ex)), MessageBoxButton.OK, MessageBoxImage.Error);
                return true;
            }

            TryApplyShortcuts(settings, target);

            var icomNote = target == ToolMode.ESeries && EdiabasConfig.IsIcomActive() ? Loc.T("IcomNote") : "";
            var answer = Message(Loc.T("SwitchSuccess", modeName, icomNote), MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer == MessageBoxResult.Yes)
            {
                try
                {
                    EnvironmentSwitcher.RestartComputer();
                }
                catch (Exception ex)
                {
                    Message(Loc.T("ErrRestart", Loc.Error(ex)), MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            return true;
        }

        static void TryApplyShortcuts(SettingsData settings, ToolMode mode)
        {
            // Without this, a quick switch would put the hidden shortcuts of the inactive ISTA+ back
            List<string> inactiveIsta = [];
            try
            {
                var active = IstaProfiles.KindOf(IstaProfiles.Default.GetState());
                inactiveIsta = [.. DesktopShortcuts.OfInactiveIsta(IstaInstallations.Find(), active).Select(i => i.Key)];
            }
            catch (Exception ex)
            {
                Log.Error("The ISTA+ shortcuts cannot be looked up", ex);
            }

            try
            {
                DesktopShortcuts.ApplyForMode(settings, mode, inactiveIsta);
            }
            catch
            {
                // The switch itself succeeded; the window shows shortcut problems the next time it opens
            }
        }

        // Without a window a message box can open behind other windows, so it gets a topmost, invisible owner
        static MessageBoxResult Message(string text, MessageBoxButton buttons, MessageBoxImage image)
        {
            var owner = new Window
            {
                Topmost = true,
                ShowInTaskbar = false,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Opacity = 0,
                Width = 1,
                Height = 1,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            owner.Show();
            try
            {
                return MessageBox.Show(owner, text, AppTitle, buttons, image);
            }
            finally
            {
                owner.Close();
            }
        }
    }
}
