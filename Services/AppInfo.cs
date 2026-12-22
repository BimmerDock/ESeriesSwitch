namespace ESeriesSwitch.Services
{
    public static class AppInfo
    {
        public const string Publisher = "BimmerDock";
        public const string WebsiteUrl = "https://bimmerdock.com";
        public const string RepositoryUrl = "https://github.com/BimmerDock/ESeriesSwitch";
        public const string LatestReleaseApiUrl = "https://api.github.com/repos/BimmerDock/ESeriesSwitch/releases/latest";

        public static Version Version { get; } = Normalize(typeof(AppInfo).Assembly.GetName().Version ?? new Version(0, 0, 0));

        public static string VersionText => Version.ToString(3);

        /// <summary>
        /// Debug builds only: ESS_TEST_ISTA=&lt;folder&gt; keeps the settings, the desktops, the hidden shortcuts and the saved
        /// ISTA+ settings in that folder, and the ISTA+ registry keys below HKCU\Software\ESeriesSwitchTest.
        /// </summary>
        internal static string? TestFolder
        {
            get
            {
#if DEBUG
                return Environment.GetEnvironmentVariable("ESS_TEST_ISTA") is { Length: > 0 } folder ? folder : null;
#else
                return null;
#endif
            }
        }

        /// <summary>Major.Minor.Build only, so that 1.2.0 and 1.2.0.0 compare as equal.</summary>
        public static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
    }
}
