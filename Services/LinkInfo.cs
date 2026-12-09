using System.Globalization;
using System.Windows;
using System.Windows.Input;
using BimmerDock.Shared;
using ESeriesSwitch.Localization;

namespace ESeriesSwitch.Services
{
    /// <summary>
    /// What the ESeries Link sees, from its state file (BimmerDock.Shared): the ICOMs, which one it reserved here, the
    /// car's battery. Without the Link nothing is shown and nothing changes.
    /// </summary>
    public static class LinkInfo
    {
        /// <summary>The state of a Link that runs right now, or null.</summary>
        public static LinkState? ReadLive()
        {
            var state = LinkStateFile.Read();
            return state != null && LinkStateFile.IsLive(state, DateTimeOffset.UtcNow) ? state : null;
        }

        /// <summary>The ICOM the Link on this PC reserved, if any.</summary>
        public static LinkDevice? ReservedHere(LinkState? state) => state?.Devices.FirstOrDefault(d => d.ReservedHere);

        static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(20);

        /// <summary>Whether the running Link takes commands (a Link from 0.4 on, with its pipe open).</summary>
        public static bool TakesCommands(LinkState? state) =>
            state?.CommandPipe != null && LinkStateFile.IsLive(state, DateTimeOffset.UtcNow);

        /// <summary>Asks the running Link to reserve or release; blocks until it answered (a few seconds at most).</summary>
        public static LinkResponse Send(LinkState state, LinkCommand command, LinkDevice device)
        {
            if (state.CommandPipe is not { } pipe)
                return LinkResponse.Of(LinkResult.NotReachable);
            var request = new LinkRequest { Command = command, Device = device.Key, Client = "ESeries Switch" };
            return Task.Run(() => LinkPipeClient.SendAsync(pipe, request, CommandTimeout)).GetAwaiter().GetResult();
        }

        /// <summary>Why a command did not work, for the user.</summary>
        public static string Explain(LinkResponse response) => response.Result switch
        {
            LinkResult.NotReachable => Loc.T("LinkResultNotReachable"),
            LinkResult.UnknownDevice => Loc.T("LinkResultUnknown"),
            LinkResult.NotResponding => Loc.T("LinkResultSilent"),
            LinkResult.NotFree => Loc.T("LinkResultNotFree"),
            LinkResult.NotYours => Loc.T("LinkResultNotYours"),
            LinkResult.Unsupported or LinkResult.BadRequest => Loc.T("LinkResultUnsupported"),
            _ => Loc.T("LinkResultFailed", response.Message ?? "?"),
        };

        /// <summary>
        /// Before switching to ISTA+: ISTA+ cannot use an ICOM the ESeries Link still holds. With a Link that takes
        /// commands, it offers to release it first. True when the switch may go on.
        /// </summary>
        public static bool ConfirmIsta(Func<string, MessageBoxButton, MessageBoxImage, MessageBoxResult> ask)
        {
            var state = ReadLive();
            if (ReservedHere(state) is not { } device)
                return true;
            string name = Name(device);
            if (!TakesCommands(state))
                return ask(Loc.T("LinkIstaWarning", name), MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;

            var answer = ask(Loc.T("LinkIstaRelease", name), MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
            Log.Info($"Switch to ISTA+ while the ESeries Link holds {name}: {answer}");
            if (answer == MessageBoxResult.No)
                return true;
            if (answer != MessageBoxResult.Yes)
                return false;

            LinkResponse response;
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                response = Send(state!, LinkCommand.Release, device);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
            Log.Info($"ESeries Link Release {name} (before ISTA+): {response.Result}{(response.Message is { } m ? " – " + m : "")}");
            return response.Ok
                || ask(Loc.T("LinkIstaReleaseFailed", name, Explain(response)), MessageBoxButton.YesNo, MessageBoxImage.Warning)
                    == MessageBoxResult.Yes;
        }

        public static string Name(LinkDevice device) =>
            device.Serial is { Length: > 0 } serial ? $"{device.Name} {serial}" : device.Name;

        /// <summary>"ICOM Next ICOM0000001 · 169.254.5.120 · reserved by you · battery 12.6 V"</summary>
        public static string Describe(LinkDevice device)
        {
            var parts = new List<string> { Name(device) };
            if (device.Address != null)
                parts.Add(device.Address);
            parts.Add(!device.Responding ? Loc.T("LinkSilent")
                : device.ReservedHere ? Loc.T("LinkReservedHere")
                : device.Reservation == LinkReservation.Reserved
                    ? device.Holder is { } holder ? Loc.T("LinkReservedBy", holder) : Loc.T("LinkReserved")
                : device.Reservation == LinkReservation.Free ? Loc.T("LinkFree")
                : "?");
            if (device.Responding && device.BatteryVolts is { } volts && volts >= 3)
            {
                var culture = Loc.Instance.Language == AppLanguage.Hungarian ? CultureInfo.GetCultureInfo("hu-HU") : CultureInfo.InvariantCulture;
                string text = Loc.T("LinkBattery", volts.ToString("0.0", culture));
                if (device.Battery is LinkBattery.Low or LinkBattery.Critical)
                    text += " ⚠";
                parts.Add(text);
            }
            return string.Join(" · ", parts);
        }
    }
}
