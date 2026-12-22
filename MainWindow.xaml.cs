using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using BimmerDock.Shared;
using ESeriesSwitch.Localization;
using ESeriesSwitch.Services;

namespace ESeriesSwitch
{
    public partial class MainWindow : Window
    {
        UpdateInfo? _update;

        public MainWindow()
        {
            Loc.Instance.SetLanguage(AppSettings.LoadLanguage());
            InitializeComponent();
            VersionRun.Text = "v" + AppInfo.VersionText;
            SizeChanged += (_, _) => FitToScreen();
            // The window opens sized to its content, then keeps that size: expanding a list scrolls inside the
            // window instead of making the whole window grow and jump (it can still be resized by hand)
            ContentRendered += (_, _) => SizeToContent = SizeToContent.Manual;
            Loaded += async (_, _) =>
            {
                FitToScreen();
                RefreshStatus();
                // The ESeries Link's state file: the ICOM card follows it live
                _linkWatcher = new LinkStateWatcher();
                _linkWatcher.Changed += state => Dispatcher.BeginInvoke(() => OnLinkState(state));
                _update = await UpdateChecker.CheckAsync();
                ShowUpdate();
            };
        }

        // Small laptop screens: the window is sized to its content, which can be taller than the screen.
        // Cap it to the monitor's work area (the content then scrolls) and keep the title bar on screen.
        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ApplyLayout();
            FitToScreen();
        }

        // Two columns side by side when the screen is wide enough, otherwise the right column goes under the left one
        void ApplyLayout()
        {
            const double twoColumnWidth = 1120, oneColumnWidth = 640;
            var area = GetWorkArea();
            bool twoColumns = area.Width >= twoColumnWidth + 40;

            GapColumn.Width = new GridLength(twoColumns ? 20 : 0);
            RightColumn.Width = twoColumns ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetRow(RightPanel, twoColumns ? 0 : 1);
            Grid.SetColumn(RightPanel, twoColumns ? 2 : 0);
            RightPanel.Margin = new Thickness(0, twoColumns ? 0 : 16, 0, 0);

            Grid.SetRow(BrandingText, twoColumns ? 0 : 1);
            Grid.SetColumn(BrandingText, twoColumns ? 2 : 0);
            Grid.SetColumnSpan(BrandingText, twoColumns ? 1 : 3);
            BrandingText.Margin = new Thickness(0, twoColumns ? 0 : 12, 0, 0);

            Width = Math.Min(twoColumns ? twoColumnWidth : oneColumnWidth, area.Width);
            Left = area.Left + (area.Width - Width) / 2;
        }

        void FitToScreen()
        {
            var area = GetWorkArea();
            if (MaxHeight != area.Height)
                MaxHeight = area.Height;

            if (ActualHeight > 0)
            {
                if (Top + ActualHeight > area.Bottom)
                    Top = area.Bottom - ActualHeight;
                if (Top < area.Top)
                    Top = area.Top;
            }
        }

        /// <summary>Work area (screen minus taskbar) of the monitor the window is on, in WPF units.</summary>
        Rect GetWorkArea()
        {
            var area = SystemParameters.WorkArea;
            var hwnd = new WindowInteropHelper(this).Handle;
            var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            var source = PresentationSource.FromVisual(this);
            if (hwnd != IntPtr.Zero && source?.CompositionTarget != null
                && GetMonitorInfo(MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST), ref info))
            {
                var toWpf = source.CompositionTarget.TransformFromDevice;
                area = new Rect(
                    toWpf.Transform(new Point(info.rcWork.Left, info.rcWork.Top)),
                    toWpf.Transform(new Point(info.rcWork.Right, info.rcWork.Bottom)));
            }
#if DEBUG
            // Test hook: simulate a small screen, e.g. set ESS_TEST_SCREEN_HEIGHT=700 / ESS_TEST_SCREEN_WIDTH=1024
            if (double.TryParse(Environment.GetEnvironmentVariable("ESS_TEST_SCREEN_HEIGHT"), out var testHeight))
                area = new Rect(area.X, area.Y, area.Width, Math.Min(area.Height, testHeight));
            if (double.TryParse(Environment.GetEnvironmentVariable("ESS_TEST_SCREEN_WIDTH"), out var testWidth))
                area = new Rect(area.X, area.Y, Math.Min(area.Width, testWidth), area.Height);
#endif
            return area;
        }

        const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

        [DllImport("user32.dll")]
        static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll")]
        static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        void ShowUpdate()
        {
            UpdateBanner.Visibility = _update != null ? Visibility.Visible : Visibility.Collapsed;
            if (_update != null)
                UpdateText.Text = Loc.T("UpdateAvailable", _update.Version.ToString(3), AppInfo.VersionText);
        }

        void DownloadUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (_update != null)
                OpenUrl(_update.Url);
        }

        void DismissUpdate_Click(object sender, RoutedEventArgs e)
        {
            _update = null;
            ShowUpdate();
        }

        // Via explorer.exe, so the browser does not inherit the app's administrator rights
        static void OpenUrl(string url) =>
            Process.Start(new ProcessStartInfo("explorer.exe", url) { UseShellExecute = true });

        void RefreshStatus()
        {
            UpdateLanguageButtons();
            ShowUpdate();

            EnvStatus status;
            try
            {
                status = EnvironmentSwitcher.GetStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("ErrReadEnv", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var (title, subtitle, brushKey) = status.Mode switch
            {
                ToolMode.Ista => (Loc.T("ModeIsta"), Loc.T("ModeIstaDesc"), "IstaBrush"),
                ToolMode.ESeries => (Loc.T("ModeESeries"), Loc.T("ModeESeriesDesc"), "ESeriesBrush"),
                _ => (Loc.T("ModeMixed"), Loc.T("ModeMixedDesc"), "MixedBrush")
            };

            var brush = (Brush)FindResource(brushKey);
            StatusTitle.Text = title;
            StatusSubtitle.Text = subtitle;
            StatusStripe.Background = brush;
            StatusDot.Fill = brush;

            ConfigDirText.Text = string.IsNullOrWhiteSpace(status.ConfigDirValue)
                ? Loc.T("NotSet")
                : "✓  " + status.ConfigDirValue;
            PathText.Text = status.PathContainsEdiabas
                ? Loc.T("PathContains", status.EdiabasBin)
                : Loc.T("PathMissing");

            ToESeriesButton.Visibility = status.Mode == ToolMode.ESeries ? Visibility.Collapsed : Visibility.Visible;
            ToIstaButton.Visibility = status.Mode == ToolMode.Ista ? Visibility.Collapsed : Visibility.Visible;

            WarningText.Text = string.Join("\n", status.Warnings.Select(w => "⚠  " + w));
            WarningBox.Visibility = status.Warnings.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            RefreshInterface();

            _mode = status.Mode;
            RefreshShortcuts();
            RefreshIsta(); // then hides / puts back the shortcuts: it has to know which ISTA+ is active
            RefreshQuickSwitch();
        }

        SettingsData _settings = AppSettings.Load();
        ToolMode? _mode;
        bool _updatingShortcutsUi;
        string? _shortcutsWarning;

        // E-series list: hidden in ISTA+ mode. F/G list: hidden in E-series mode. The partial state changes nothing.
        void SyncShortcuts()
        {
            if (_mode is not { } mode || _inactiveIstaShortcuts is not { } inactiveIsta)
                return;
            try
            {
                var result = DesktopShortcuts.ApplyForMode(_settings, mode, inactiveIsta.Select(i => i.Key));
                if (result == null)
                    return;
                var messages = new List<string>();
                if (result.Skipped.Count > 0)
                    messages.Add(Loc.T("ShortcutsSkipped", string.Join(", ", result.Skipped), DesktopShortcuts.StoreDir));
                if (result.Errors.Count > 0)
                    messages.Add(Loc.T("ShortcutsError", string.Join("\n", result.Errors)));
                _shortcutsWarning = messages.Count > 0 ? string.Join("\n", messages) : null;
            }
            catch (Exception ex)
            {
                _shortcutsWarning = Loc.T("ShortcutsError", Loc.Error(ex));
            }
        }

        // The two shortcut lists share their code: E-series ("E") and F/G-series ("Fg")
        sealed record ShortcutSection(bool IsFg, CheckBox Toggle, StackPanel Panel, TextBlock Status, Expander Expander, StackPanel List);

        ShortcutSection Section(bool isFg) => isFg
            ? new(true, FgShortcutsToggle, FgShortcutsPanel, FgShortcutsStatus, FgShortcutsExpander, FgShortcutList)
            : new(false, ShortcutsToggle, ShortcutsPanel, ShortcutsStatus, ShortcutsExpander, ShortcutList);

        static bool IsFgSender(object sender) => (string)((FrameworkElement)sender).Tag == "Fg";

        bool ListEnabled(bool isFg) => isFg ? _settings.HideFgShortcuts : _settings.HideShortcuts;

        List<string> ListKeys(bool isFg) => isFg ? _settings.FgShortcutKeys : _settings.ShortcutKeys;

        static Func<ShortcutItem, bool> Suggested(bool isFg) =>
            isFg ? DesktopShortcuts.IsSuggestedFg : DesktopShortcuts.IsSuggestedESeries;

        void RefreshShortcuts()
        {
            ShortcutsWarning.Text = _shortcutsWarning ?? "";
            ShortcutsWarning.Visibility = _shortcutsWarning != null ? Visibility.Visible : Visibility.Collapsed;

            List<ShortcutItem>? items = null; // read once for both lists
            foreach (var isFg in new[] { false, true })
            {
                var section = Section(isFg);
                _updatingShortcutsUi = true;
                section.Toggle.IsChecked = ListEnabled(isFg);
                section.Expander.IsExpanded = isFg ? _settings.FgShortcutListExpanded : _settings.ShortcutListExpanded;
                _updatingShortcutsUi = false;

                section.Panel.Visibility = ListEnabled(isFg) ? Visibility.Visible : Visibility.Collapsed;
                if (ListEnabled(isFg))
                    FillSection(section, items ??= DesktopShortcuts.List());
            }
        }

        void FillSection(ShortcutSection section, List<ShortcutItem> items)
        {
            var mine = new HashSet<string>(ListKeys(section.IsFg), StringComparer.OrdinalIgnoreCase);
            var other = new HashSet<string>(ListKeys(!section.IsFg), StringComparer.OrdinalIgnoreCase);

            int count = items.Count(i => mine.Contains(i.Key));
            section.Status.Text = Loc.T((section.IsFg, _mode) switch
            {
                (false, ToolMode.Ista) => "ShortcutsStatusIsta",
                (false, ToolMode.ESeries) => "ShortcutsStatusESeries",
                (true, ToolMode.ESeries) => "FgShortcutsStatusESeries",
                (true, ToolMode.Ista) => "FgShortcutsStatusIsta",
                _ => "ShortcutsStatusMixed"
            }, count);

            var secondary = (Brush)FindResource("TextFillColorSecondaryBrush");
            var hiddenBrush = (Brush)FindResource("ESeriesBrush");
            section.List.Children.Clear();
            if (items.Count == 0)
                section.List.Children.Add(new TextBlock { Text = Loc.T("ShortcutsNone"), Foreground = secondary, Margin = new Thickness(0, 4, 0, 4) });

            // The suggested tools of this list come first (the sort keeps the alphabetical order within each group)
            foreach (var item in items.OrderByDescending(Suggested(section.IsFg)))
            {
                bool inOther = other.Contains(item.Key);
                var detail = Loc.T(item.Location == DesktopLocation.User ? "ShortcutUserDesktop" : "ShortcutPublicDesktop")
                    + "  ·  " + Loc.T(item.IsHidden ? "ShortcutHidden" : "ShortcutVisible")
                    + (inOther ? "  ·  " + Loc.T("ShortcutInOtherList") : "");
                var content = new StackPanel();
                content.Children.Add(new TextBlock { Text = item.Name });
                content.Children.Add(new TextBlock
                {
                    Text = detail,
                    FontSize = 11,
                    Foreground = item.IsHidden ? hiddenBrush : secondary
                });

                // A shortcut belongs to one list only: in the other list it is shown, but cannot be ticked
                var box = new CheckBox
                {
                    Content = content,
                    Tag = (item.Key, section.IsFg),
                    IsChecked = mine.Contains(item.Key),
                    IsEnabled = !inOther,
                    ToolTip = item.Target,
                    Margin = new Thickness(0, 2, 0, 2)
                };
                box.Checked += ShortcutItem_Changed;
                box.Unchecked += ShortcutItem_Changed;
                section.List.Children.Add(box);
            }
        }

        void ShortcutsToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingShortcutsUi)
                return;

            bool isFg = IsFgSender(sender);
            bool on = ((CheckBox)sender).IsChecked == true;
            if (isFg)
                _settings.HideFgShortcuts = on;
            else
                _settings.HideShortcuts = on;

            // First time on: preselect the suggested tools of this list
            if (on && ListKeys(isFg).Count == 0)
                AddSuggested(isFg);
            AppSettings.Save(_settings);

            SyncShortcuts();
            RefreshShortcuts();
        }

        // Adds the suggested tools to the list; never unselects anything and never takes a shortcut of the other list
        void AddSuggested(bool isFg)
        {
            var keys = ListKeys(isFg);
            var taken = new HashSet<string>(keys.Concat(ListKeys(!isFg)), StringComparer.OrdinalIgnoreCase);
            foreach (var item in DesktopShortcuts.List().Where(Suggested(isFg)))
                if (taken.Add(item.Key))
                    keys.Add(item.Key);
        }

        void ShortcutsExpander_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingShortcutsUi)
                return;
            var expander = (Expander)sender;
            if (IsFgSender(sender))
                _settings.FgShortcutListExpanded = expander.IsExpanded;
            else
                _settings.ShortcutListExpanded = expander.IsExpanded;
            AppSettings.Save(_settings);
        }

        void SelectSuggestedShortcuts_Click(object sender, RoutedEventArgs e)
        {
            AddSuggested(IsFgSender(sender));
            AppSettings.Save(_settings);

            SyncShortcuts();
            RefreshShortcuts();
        }

        void ShortcutItem_Changed(object sender, RoutedEventArgs e)
        {
            var box = (CheckBox)sender;
            var (key, isFg) = ((string, bool))box.Tag;
            var keys = ListKeys(isFg);
            keys.RemoveAll(k => k.Equals(key, StringComparison.OrdinalIgnoreCase));
            if (box.IsChecked == true && !ListKeys(!isFg).Contains(key, StringComparer.OrdinalIgnoreCase))
                keys.Add(key);
            AppSettings.Save(_settings);

            SyncShortcuts();
            RefreshShortcuts();
        }

        void RefreshQuickSwitch()
        {
            bool exists = QuickSwitch.DesktopShortcutExists;
            QuickStatus.Text = exists ? Loc.T("QuickExists", QuickSwitch.Hotkey) : Loc.T("QuickMissing");
            QuickStatus.Foreground = (Brush)FindResource(exists ? "IstaBrush" : "TextFillColorSecondaryBrush");
            QuickCreateButton.Content = Loc.T(exists ? "QuickRecreate" : "QuickCreate");
        }

        void CreateQuickShortcut_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                QuickSwitch.CreateDesktopShortcut();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("ErrCreateShortcut", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            RefreshQuickSwitch();
        }

        InterfaceKind _interfaceKind = InterfaceKind.Other;
        string _loadedHost = "";
        LinkStateWatcher? _linkWatcher;
        LinkState? _linkState;

        protected override void OnClosed(EventArgs e)
        {
            _linkWatcher?.Dispose();
            StopIniWatch();
            base.OnClosed(e);
        }

        string? _linkReservations;

        void OnLinkState(LinkState? state)
        {
            _linkState = state;
            // A reservation or an address changed: the Link may have changed EDIABAS too, so read it again (unless an
            // address is being typed). Otherwise (battery, a heartbeat) only the panel.
            string reservations = state == null ? "" : string.Join("|", state.Devices.Select(d => $"{d.Key},{d.Address},{d.Reservation},{d.ReservedHere}"));
            bool changed = reservations != _linkReservations;
            _linkReservations = reservations;
            if (changed && !EditingHost)
                RefreshInterface();
            else
                UpdateLinkPanel();
        }

        void UpdateLinkPanel()
        {
            var state = _linkState;
            if (state == null || InterfaceCard.Visibility != Visibility.Visible)
            {
                LinkPanel.Visibility = Visibility.Collapsed;
                return;
            }
            LinkPanel.Visibility = Visibility.Visible;
            bool live = LinkStateFile.IsLive(state, DateTimeOffset.UtcNow);

            var devices = state.Devices.OrderByDescending(d => d.ReservedHere).ThenByDescending(d => d.Responding).Take(3).ToList();
            var lines = devices.Select(LinkInfo.Describe).ToList();
            if (lines.Count == 0)
                lines.Add(Loc.T("LinkNoIcom"));
            if (!live)
                lines.Add(Loc.T("LinkNotRunning", state.Updated.ToLocalTime().ToString("HH:mm")));

            LinkTitle.Text = Loc.T("LinkTitle");
            LinkText.Text = string.Join("\n", lines);
            LinkText.Foreground = (Brush)FindResource(live ? "TextFillColorPrimaryBrush" : "TextFillColorSecondaryBrush");

            // EDIABAS on ICOM, but with another address than the ICOM reserved in the Link: one click to take it over
            var reserved = live ? LinkInfo.ReservedHere(state) : null;
            if (reserved?.Address is { } address && _interfaceKind == InterfaceKind.Icom && HostBox.IsEnabled && _loadedHost != address)
            {
                UseLinkAddressButton.Content = Loc.T("LinkUseAddress", address);
                UseLinkAddressButton.Tag = address;
                UseLinkAddressButton.Visibility = Visibility.Visible;
            }
            else
            {
                UseLinkAddressButton.Visibility = Visibility.Collapsed;
            }

            // Reserve / release through the Link: the ICOM reserved here, otherwise the first free one that answers
            var target = !LinkInfo.TakesCommands(state) ? null
                : reserved ?? state.Devices.FirstOrDefault(d => d.Responding && d.Reservation == LinkReservation.Free);
            if (target != null && !_linkCommandRunning)
            {
                bool release = target.ReservedHere;
                LinkActionButton.Content = Loc.T(release ? "LinkRelease" : "LinkReserve");
                LinkActionButton.ToolTip = LinkInfo.Name(target);
                LinkActionButton.Tag = (release ? LinkCommand.Release : LinkCommand.Reserve, target);
                LinkActionButton.Visibility = Visibility.Visible;
            }
            else if (!_linkCommandRunning)
            {
                LinkActionButton.Visibility = Visibility.Collapsed;
            }
        }

        bool _linkCommandRunning;

        async void LinkAction_Click(object sender, RoutedEventArgs e)
        {
            if (LinkActionButton.Tag is not (LinkCommand command, LinkDevice device) || _linkState is not { } state)
                return;
            _linkCommandRunning = true;
            LinkActionButton.IsEnabled = false;
            ShowLinkStatus(Loc.T(command == LinkCommand.Reserve ? "LinkReserving" : "LinkReleasing", LinkInfo.Name(device)), "TextFillColorSecondaryBrush");
            var response = await Task.Run(() => LinkInfo.Send(state, command, device));
            Log.Info($"ESeries Link {command} {LinkInfo.Name(device)} (button): {response.Result}{(response.Message is { } m ? " – " + m : "")}");
            _linkCommandRunning = false;
            LinkActionButton.IsEnabled = true;
            if (response.Ok)
                ShowLinkStatus(Loc.T(command == LinkCommand.Reserve ? "LinkReservedDone" : "LinkReleasedDone", LinkInfo.Name(device)), "IstaBrush");
            else
                ShowLinkStatus(Loc.T("LinkCommandFailed", LinkInfo.Explain(response)), "MixedBrush");
            // The state file follows in a moment; until then show what is known
            UpdateLinkPanel();
        }

        void ShowLinkStatus(string text, string brushKey)
        {
            LinkStatus.Text = text;
            LinkStatus.Foreground = (Brush)FindResource(brushKey);
            LinkStatus.Visibility = Visibility.Visible;
        }

        void UseLinkAddress_Click(object sender, RoutedEventArgs e)
        {
            if (UseLinkAddressButton.Tag is not string address)
                return;
            try
            {
                OwnIniChange();
                EdiabasConfig.SetIcomHost(address);
            }
            catch (Exception ex)
            {
                IniWriteFailed(ex);
                return;
            }
            RefreshInterface();
            ShowHostStatus(Loc.T("Saved"), "IstaBrush");
        }

        void RefreshInterface()
        {
            string? value;
            try
            {
                value = EdiabasConfig.ReadInterface();
            }
            catch (Exception ex)
            {
                InterfaceCard.Visibility = Visibility.Visible;
                InterfaceTitle.Text = Loc.T("InterfaceUnreadable");
                InterfaceValue.Text = EdiabasConfig.IniPath;
                InterfaceHint.Text = Loc.Error(ex);
                SetInterfaceButtonsEnabled(false);
                HostRow.Visibility = HostStatus.Visibility = Visibility.Collapsed;
                return;
            }

            if (value == null)
            {
                InterfaceCard.Visibility = Visibility.Collapsed;
                return;
            }

            InterfaceCard.Visibility = Visibility.Visible;
            SetInterfaceButtonsEnabled(true);
            InterfaceValue.Text = "Interface = " + value;
            _interfaceKind = EdiabasConfig.Classify(value);

            (InterfaceTitle.Text, InterfaceHint.Text) = _interfaceKind switch
            {
                InterfaceKind.Icom => (Loc.T("InterfaceIcomTitle"), Loc.T("InterfaceHintIcom")),
                InterfaceKind.Enet => (Loc.T("InterfaceEnetTitle"), Loc.T("InterfaceHintEnet")),
                InterfaceKind.KDcan => (Loc.T("InterfaceKDcanTitle"), Loc.T("InterfaceHintKDcan")),
                InterfaceKind.Offline => (Loc.T("InterfaceOfflineTitle"), Loc.T("InterfaceHintOffline")),
                _ => (Loc.T("InterfaceOtherTitle"), Loc.T("InterfaceHintOther")),
            };

            SetToggle(IcomButton, _interfaceKind == InterfaceKind.Icom);
            SetToggle(EnetButton, _interfaceKind == InterfaceKind.Enet);
            SetToggle(KDcanButton, _interfaceKind == InterfaceKind.KDcan);
            SetToggle(OfflineButton, _interfaceKind == InterfaceKind.Offline);

            RefreshLoadWin64();
            RefreshEnetVariant();
            RefreshHost();
            RefreshNfs(value);
            UpdateLinkPanel();
            NoteEdiabas();
        }

        void IniWriteFailed(Exception ex)
        {
            Log.Error("Writing EDIABAS failed", ex);
            MessageBox.Show(this, Loc.T("ErrIniWrite", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }

        // WinKFP / NFS: NFS.INI [INSTANZ] should use the same interface as EDIABAS
        void RefreshNfs(string ediabasInterface)
        {
            NfsStatus? nfs;
            try
            {
                nfs = NfsConfig.Read();
            }
            catch
            {
                nfs = null;
            }

            NfsPanel.Visibility = nfs != null ? Visibility.Visible : Visibility.Collapsed;
            if (nfs == null)
                return;

            bool matches = NfsConfig.MatchesEdiabas(nfs, ediabasInterface);
            NfsStatusText.Text = matches ? Loc.T("NfsMatches") : Loc.T("NfsDiffers");
            NfsStatusText.Foreground = (Brush)FindResource(matches ? "IstaBrush" : "ESeriesBrush");

            var channels = string.Join("  ", nfs.ChannelInterfaces.Select((c, i) => $"Interface_{i + 1}={c}"));
            NfsValueText.Text = $"Interface = {nfs.Interface}   MEHRKANAL = {nfs.MultiChannel ?? "–"}\n{channels}";
            NfsSyncButton.Visibility = matches ? Visibility.Collapsed : Visibility.Visible;
        }

        void NfsSync_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var ediabasInterface = EdiabasConfig.ReadInterface();
                OwnIniChange();
                if (ediabasInterface != null)
                    NfsConfig.SyncWith(ediabasInterface);
            }
            catch (Exception ex)
            {
                IniWriteFailed(ex);
            }
            RefreshInterface();
        }

        bool _loadWin64Mismatch;

        // ICOM / ENET need the 64-bit EDIABAS (LoadWin64 = 1), K+DCAN the 32-bit one (0)
        void RefreshLoadWin64()
        {
            _loadWin64Mismatch = false;
            LoadWin64Warning.Visibility = Visibility.Collapsed;

            var current = EdiabasConfig.ReadLoadWin64();
            var required = EdiabasConfig.RequiredLoadWin64(_interfaceKind);
            InterfaceValue.Text += $"   LoadWin64 = {current ?? "–"}";
            if (required == null)
                return;

            var name = InterfaceName(_interfaceKind);
            if (current == null)
            {
                // Missing line = EDIABAS default 0; only a problem if 1 is needed
                if (required != "0")
                    ShowLoadWin64Warning(Loc.T("LoadWin64Missing", name, required));
            }
            else if (current != required)
            {
                _loadWin64Mismatch = true;
                ShowLoadWin64Warning(Loc.T("LoadWin64Mismatch", current, name, required));
            }
        }

        void ShowLoadWin64Warning(string text)
        {
            LoadWin64Warning.Text = "⚠  " + text;
            LoadWin64Warning.Visibility = Visibility.Visible;
        }

        static string InterfaceName(InterfaceKind kind) => kind switch
        {
            InterfaceKind.Icom => "ICOM",
            InterfaceKind.Enet => "ENET",
            InterfaceKind.KDcan => "K+DCAN",
            _ => kind.ToString()
        };

        void RefreshEnetVariant()
        {
            bool isEnet = _interfaceKind == InterfaceKind.Enet;
            EnetVariantRow.Visibility = isEnet ? Visibility.Visible : Visibility.Collapsed;
            EnetPortsText.Visibility = EnetVariantRow.Visibility;
            if (!isEnet)
                return;

            var variant = EdiabasConfig.ReadEnetVariant(out var control, out var diagnostic);
            SetToggle(EnetCableButton, variant == EnetVariant.Cable);
            SetToggle(EnetIcomButton, variant == EnetVariant.Icom);
            EnetPortsText.Text = $"ControlPort = {control ?? "–"}   DiagnosticPort = {diagnostic ?? "–"}"
                + (variant == EnetVariant.Custom ? "   (" + Loc.T("EnetCustomPorts") + ")" : "");
        }

        void EnetVariant_Click(object sender, RoutedEventArgs e)
        {
            var variant = Enum.Parse<EnetVariant>((string)((Button)sender).Tag);
            if (EdiabasConfig.ReadEnetVariant(out _, out _) == variant)
                return;

            try
            {
                OwnIniChange();
                EdiabasConfig.SetEnetVariant(variant);
            }
            catch (Exception ex)
            {
                IniWriteFailed(ex);
            }
            RefreshInterface();
        }

        // The address-like setting of the selected interface, always read fresh from its INI file:
        // ICOM IP (Rplus.ini), ENET RemoteHost (EDIABAS.INI) or K+DCAN COM port (obd.ini)
        void RefreshHost()
        {
            HostStatus.Visibility = Visibility.Collapsed;
            if (_interfaceKind is not (InterfaceKind.Icom or InterfaceKind.Enet or InterfaceKind.KDcan))
            {
                HostRow.Visibility = Visibility.Collapsed;
                return;
            }

            HostRow.Visibility = Visibility.Visible;
            var (labelKey, missingKey) = _interfaceKind switch
            {
                InterfaceKind.Icom => ("HostLabelIcom", "HostMissingIcom"),
                InterfaceKind.Enet => ("HostLabelEnet", "HostMissingEnet"),
                _ => ("HostLabelKDcan", "HostMissingKDcan"),
            };
            HostLabel.Text = Loc.T(labelKey);

            string? host = null;
            try
            {
                host = _interfaceKind switch
                {
                    InterfaceKind.Icom => EdiabasConfig.ReadIcomHost(),
                    InterfaceKind.Enet => EdiabasConfig.ReadEnetHost(),
                    _ => EdiabasConfig.ReadKDcanPort(),
                };
            }
            catch (Exception ex)
            {
                ShowHostStatus(Loc.Error(ex), "MixedBrush");
            }

            _loadedHost = host ?? "";
            HostBox.IsEnabled = host != null;
            HostBox.Text = _loadedHost;

            if (host == null && HostStatus.Visibility != Visibility.Visible)
                ShowHostStatus(Loc.T(missingKey), "MixedBrush");
            else if (_interfaceKind == InterfaceKind.Icom && host != null && (host == "0.0.0.0" || !EdiabasConfig.IsIPv4(host)))
                ShowHostStatus(Loc.T("HostNotSetIcom"), "ESeriesBrush");

            UpdateSaveButton();
        }
        void ShowHostStatus(string text, string brushKey)
        {
            HostStatus.Text = text;
            HostStatus.Foreground = (Brush)FindResource(brushKey);
            HostStatus.Visibility = Visibility.Visible;
        }

        void UpdateSaveButton() =>
            SaveHostButton.IsEnabled = HostBox.IsEnabled && HostBox.Text.Trim() != _loadedHost;

        void HostBox_TextChanged(object sender, TextChangedEventArgs e) => UpdateSaveButton();

        void HostBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && SaveHostButton.IsEnabled)
                SaveHost();
        }

        void SaveHost_Click(object sender, RoutedEventArgs e) => SaveHost();

        void SaveHost()
        {
            var text = HostBox.Text.Trim();

            string? value = _interfaceKind switch
            {
                InterfaceKind.Icom => EdiabasConfig.IsIPv4(text) ? text : null,
                InterfaceKind.Enet => text.Equals(EdiabasConfig.Autodetect, StringComparison.OrdinalIgnoreCase)
                    ? EdiabasConfig.Autodetect
                    : EdiabasConfig.IsIPv4(text) ? text : null,
                InterfaceKind.KDcan => EdiabasConfig.NormalizeComPort(text),
                _ => null
            };

            if (value == null)
            {
                var errorKey = _interfaceKind switch
                {
                    InterfaceKind.Icom => "ErrInvalidIcomIp",
                    InterfaceKind.Enet => "ErrInvalidEnetHost",
                    _ => "ErrInvalidComPort",
                };
                MessageBox.Show(this, Loc.T(errorKey, text), Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                OwnIniChange();
                switch (_interfaceKind)
                {
                    case InterfaceKind.Icom: EdiabasConfig.SetIcomHost(value); break;
                    case InterfaceKind.Enet: EdiabasConfig.SetEnetHost(value); break;
                    case InterfaceKind.KDcan: EdiabasConfig.SetKDcanPort(value); break;
                }
            }
            catch (Exception ex)
            {
                IniWriteFailed(ex);
                return;
            }

            RefreshInterface();
            ShowHostStatus(Loc.T("Saved"), "IstaBrush");
        }
        void Interface_Click(object sender, RoutedEventArgs e)
        {
            var kind = Enum.Parse<InterfaceKind>((string)((Button)sender).Tag);
            // Clicking the active interface again only makes sense to fix its LoadWin64 value
            if (kind == _interfaceKind && !_loadWin64Mismatch)
                return;

            try
            {
                OwnIniChange();
                EdiabasConfig.SetInterface(kind);
                // WinKFP / NFS follows the EDIABAS interface (no-op if NFS is not installed)
                NfsConfig.SyncWith(EdiabasConfig.InterfaceValue(kind));
            }
            catch (Exception ex)
            {
                IniWriteFailed(ex);
            }
            RefreshInterface();
        }

        void SetInterfaceButtonsEnabled(bool enabled)
        {
            foreach (var button in new[] { IcomButton, EnetButton, KDcanButton, OfflineButton })
                button.IsEnabled = enabled;
        }

        // Active option: blue accent button. Inactive: the theme's normal (rounded) button.
        // ClearValue instead of Style = null, otherwise WPF falls back to the old square system style.
        void SetToggle(Button button, bool active)
        {
            if (active)
                button.Style = (Style)FindResource("AccentButtonStyle");
            else
                button.ClearValue(StyleProperty);
        }

        void UpdateLanguageButtons()
        {
            bool hungarian = Loc.Instance.Language == AppLanguage.Hungarian;
            SetToggle(EnglishButton, !hungarian);
            SetToggle(HungarianButton, hungarian);
        }

        void English_Click(object sender, RoutedEventArgs e) => ChangeLanguage(AppLanguage.English);

        void Hungarian_Click(object sender, RoutedEventArgs e) => ChangeLanguage(AppLanguage.Hungarian);

        void ChangeLanguage(AppLanguage language)
        {
            Loc.Instance.SetLanguage(language);
            _settings.Language = language.ToString();
            AppSettings.Save(_settings);
            QuickSwitch.ConfigureJumpList(Application.Current);
            RefreshStatus();
        }

        async void ToESeries_Click(object sender, RoutedEventArgs e) => await SwitchTo(ToolMode.ESeries);

        async void ToIsta_Click(object sender, RoutedEventArgs e) => await SwitchTo(ToolMode.Ista);

        async Task SwitchTo(ToolMode target)
        {
            if (!EdiabasProcesses.ConfirmNoToolRunning((text, buttons, image) => MessageBox.Show(this, text, Title, buttons, image)))
                return;

            // ISTA+ cannot use an ICOM the ESeries Link still holds
            if (target == ToolMode.Ista && !LinkInfo.ConfirmIsta((text, buttons, image) => MessageBox.Show(this, text, Title, buttons, image)))
                return;

            SetBusy(true);
            try
            {
                await Task.Run(() => EnvironmentSwitcher.SwitchTo(target));
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show(this, Loc.T("ErrNoPermission"), Title, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("ErrSwitchFailed", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            finally
            {
                SetBusy(false);
                RefreshStatus();
            }

            RebootBanner.Visibility = Visibility.Visible;

            var modeName = Loc.T(target == ToolMode.ESeries ? "SwitchedESeries" : "SwitchedIsta");
            var icomNote = target == ToolMode.ESeries && EdiabasConfig.IsIcomActive() ? Loc.T("IcomNote") : "";
            var answer = MessageBox.Show(this, Loc.T("SwitchSuccess", modeName, icomNote),
                Title, MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (answer == MessageBoxResult.Yes)
                Restart();
        }

        // ----- Two ISTA+ versions on this PC (Standalone and AOS): one uses the shared registry settings at a time -----

        List<IstaInstallation> _istas = [];
        List<ShortcutItem>? _inactiveIstaShortcuts; // null until the first search is done
        int _istaRefresh;

        /// <summary>
        /// Looks for the installed ISTA+ versions in the background and saves the active one's settings. The card only
        /// appears when both kinds are installed; with one ISTA+ the window looks the same as without this feature.
        /// </summary>
        async void RefreshIsta()
        {
            int refresh = ++_istaRefresh;
            var state = IstaRegistryState.Unknown;
            string? error = null;
            List<ShortcutItem> inactive = [];
            var saved = new HashSet<IstaKind>();
            var istas = await Task.Run(() =>
            {
                var found = IstaInstallations.Find();
                try
                {
                    if (found.Count > 0)
                        state = IstaProfiles.Default.Capture();
                    if (found.Count > 1)
                    {
                        saved = found.Select(i => i.Kind).Where(IstaProfiles.Default.HasProfile).ToHashSet();
                        inactive = DesktopShortcuts.OfInactiveIsta(found, IstaProfiles.KindOf(state));
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("The ISTA+ settings cannot be read or saved", ex);
                    error = ex.Message;
                }
                return found;
            });

            if (refresh != _istaRefresh)
                return; // a newer refresh is on its way with the current state

            if (!istas.SequenceEqual(_istas))
                Log.Info("ISTA+ found: " + (istas.Count == 0 ? "none" : string.Join("; ", istas.Select(i => $"{i.Kind} {i.Version ?? "?"} ({i.ExePath})"))));
            _istas = istas;
            _inactiveIstaShortcuts = inactive;
            ShowIsta(state, saved, error);
            SyncShortcuts();
            RefreshShortcuts();
        }

        void ShowIstaShortcuts()
        {
            _updatingShortcutsUi = true;
            IstaShortcutsToggle.IsChecked = _settings.HideInactiveIstaShortcuts;
            _updatingShortcutsUi = false;
            var names = _settings.HideInactiveIstaShortcuts && _mode != ToolMode.Mixed
                ? string.Join(", ", (_inactiveIstaShortcuts ?? []).Select(i => i.Name.Trim()))
                : "";
            IstaShortcutsText.Text = Loc.T("IstaShortcutsHidden", names);
            IstaShortcutsText.Visibility = names.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        void IstaShortcutsToggle_Changed(object sender, RoutedEventArgs e)
        {
            if (_updatingShortcutsUi)
                return;
            _settings.HideInactiveIstaShortcuts = IstaShortcutsToggle.IsChecked == true;
            AppSettings.Save(_settings);
            ShowIstaShortcuts();
            SyncShortcuts();
            RefreshShortcuts();
        }

        void ShowIsta(IstaRegistryState state, HashSet<IstaKind> saved, string? error)
        {
            if (_istas.Count < 2)
            {
                IstaCard.Visibility = Visibility.Collapsed;
                return;
            }

            var active = IstaProfiles.KindOf(state);
            foreach (var (button, kind) in new[] { (IstaStandaloneButton, IstaKind.Standalone), (IstaAosButton, IstaKind.Aos) })
            {
                var ista = _istas.First(i => i.Kind == kind);
                button.Tag = kind;
                button.Content = IstaName(ista);
                button.ToolTip = ista.ExePath;
                button.IsEnabled = active == kind || (error == null && saved.Contains(kind));
                SetToggle(button, active == kind);
            }

            // Outside ISTA+ mode only a line says which version is active; the choice belongs to ISTA+ mode
            bool istaMode = _mode == ToolMode.Ista;
            IstaButtons.Visibility = istaMode ? Visibility.Visible : Visibility.Collapsed;

            var missing = _istas.Where(i => i.Kind != active && !saved.Contains(i.Kind)).Select(IstaName).ToList();
            if (error != null)
                IstaText.Text = Loc.T("IstaReadError", error);
            else if (active is { } kind && !istaMode)
                IstaText.Text = Loc.T("IstaActiveLater", IstaName(_istas.First(i => i.Kind == kind)));
            else if (missing.Count > 0)
                IstaText.Text = Loc.T("IstaNoProfile", string.Join(", ", missing));
            else if (active == null)
                IstaText.Text = Loc.T(istaMode ? "IstaMixed" : "IstaMixedLater");
            else
                IstaText.Text = Loc.T("IstaHint");

            ShowIstaShortcuts();

            bool appears = IstaCard.Visibility != Visibility.Visible;
            IstaCard.Visibility = Visibility.Visible;
            // The window was sized before the card was there: make room for it once
            if (appears && WindowState == WindowState.Normal && SizeToContent == SizeToContent.Manual)
            {
                IstaCard.UpdateLayout();
                Height = Math.Min(ActualHeight + IstaCard.ActualHeight + IstaCard.Margin.Top, MaxHeight);
            }
        }

        static string IstaName(IstaInstallation ista) =>
            Loc.T(ista.Kind == IstaKind.Aos ? "IstaAos" : "IstaStandalone") + (ista.Version != null ? " " + ista.Version : "");

        async void IstaVersion_Click(object sender, RoutedEventArgs e)
        {
            var kind = (IstaKind)((Button)sender).Tag;
            if (!EdiabasProcesses.ConfirmNoIstaRunning((text, buttons, image) => MessageBox.Show(this, text, Title, buttons, image)))
                return;

            SetBusy(true);
            try
            {
                await Task.Run(() => IstaProfiles.Default.SwitchTo(kind));
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show(this, Loc.T("ErrNoPermission"), Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (IstaProfileMissingException)
            {
                MessageBox.Show(this, Loc.T("IstaNoProfile", IstaName(_istas.First(i => i.Kind == kind))), Title,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("ErrSwitchFailed", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetBusy(false);
                RefreshStatus();
            }
        }

        void Reboot_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(this, Loc.T("ConfirmRestart"), Title, MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer == MessageBoxResult.Yes)
                Restart();
        }

        void Restart()
        {
            try
            {
                EnvironmentSwitcher.RestartComputer();
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Loc.T("ErrRestart", Loc.Error(ex)), Title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        void Refresh_Click(object sender, RoutedEventArgs e) => RefreshStatus();

        void OpenBackups_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(EnvironmentSwitcher.BackupDir);
            Process.Start(new ProcessStartInfo("explorer.exe", EnvironmentSwitcher.BackupDir) { UseShellExecute = true });
        }

        async void EdiabasRestart_Click(object sender, RoutedEventArgs e)
        {
            var tools = EdiabasProcesses.RunningTools();
            if (tools.Count > 0)
            {
                var answer = MessageBox.Show(this, Loc.T("EdiabasRestartConfirm", string.Join(", ", tools)), Title,
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
                Log.Info($"EDIABAS restart while {string.Join(", ", tools)} running: {answer}");
                if (answer != MessageBoxResult.Yes)
                    return;
            }

            EdiabasRestartButton.IsEnabled = false;
            var (stopped, failed) = await Task.Run(EdiabasProcesses.Stop);
            EdiabasRestartButton.IsEnabled = true;
            Log.Info($"EDIABAS restart: {stopped} stopped, {failed.Count} failed");

            EdiabasRestartStatus.Visibility = Visibility.Visible;
            if (failed.Count > 0)
            {
                EdiabasRestartStatus.Text = Loc.T("EdiabasRestartFailed", string.Join(", ", failed));
                EdiabasRestartStatus.SetResourceReference(TextBlock.ForegroundProperty, "MixedBrush");
            }
            else
            {
                EdiabasRestartStatus.Text = stopped == 0 ? Loc.T("EdiabasRestartNone") : Loc.T("EdiabasRestartDone", stopped);
                EdiabasRestartStatus.SetResourceReference(TextBlock.ForegroundProperty, "IstaBrush");
            }
        }

        void OpenLogs_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(Log.Folder);
            Process.Start(new ProcessStartInfo("explorer.exe", Log.Folder) { UseShellExecute = true });
        }

        void About_Click(object sender, RoutedEventArgs e)
        {
            var answer = MessageBox.Show(this, Loc.T("AboutText", AppInfo.VersionText, AppInfo.WebsiteUrl, AppInfo.RepositoryUrl),
                Title, MessageBoxButton.YesNo, MessageBoxImage.Information);
            if (answer == MessageBoxResult.Yes)
                OpenUrl(AppInfo.WebsiteUrl);
        }

        void Link_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            OpenUrl(e.Uri.AbsoluteUri);
            e.Handled = true;
        }

        void SetBusy(bool busy)
        {
            ToESeriesButton.IsEnabled = !busy;
            ToIstaButton.IsEnabled = !busy;
            IstaButtons.IsEnabled = !busy;
            Cursor = busy ? Cursors.Wait : null;
        }
    }
}
