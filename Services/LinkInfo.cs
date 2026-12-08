using System.Globalization;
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

        /// <summary>Asked before switching to ISTA+: the Link still holds an ICOM, which ISTA+ cannot use then. Null if not.</summary>
        public static string? IstaWarning() =>
            ReservedHere(ReadLive()) is { } device ? Loc.T("LinkIstaWarning", Name(device)) : null;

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
