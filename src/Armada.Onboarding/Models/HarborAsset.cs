namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A Harbor installer.
    /// </summary>
    public class HarborAsset
    {
        /// <summary>
        /// macOS, Windows or Linux.
        /// </summary>
        public string Os { get; set; } = "";

        /// <summary>
        /// x64 or arm64.
        /// </summary>
        public string Arch { get; set; } = "";

        /// <summary>
        /// dmg, installer, deb or rpm.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// Asset name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Download URL.
        /// </summary>
        public string Url { get; set; } = "";

        /// <summary>
        /// Size.
        /// </summary>
        public long SizeBytes { get; set; } = 0;
    }
}
