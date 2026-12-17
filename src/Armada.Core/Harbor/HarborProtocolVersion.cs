namespace Armada.Core.Harbor
{
    using System;
    using System.Globalization;

    /// <summary>
    /// Compares the Harbor protocol versions of the two ends of a link. Both ends must speak the same major version: the
    /// Admiral checks the version in a Harbor's handshake, the Harbor checks the version in the Admiral's reply, and the
    /// side that refuses says which of the two to update. Inside one major the capability flags
    /// (<see cref="HarborCapabilityFlags"/>) carry every difference. Pure.
    /// </summary>
    public static class HarborProtocolVersion
    {
        #region Public-Members

        /// <summary>
        /// The first Armada release whose Admiral and Harbor speak <see cref="HarborProtocol.Version"/>'s major.
        /// </summary>
        public const string FirstRelease = "2.0.0";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The major number of a protocol version.
        /// </summary>
        /// <param name="version">Version text, for example "2.0".</param>
        /// <returns>The major, or null when the text is missing or not a version.</returns>
        public static int? Major(string? version)
        {
            if (String.IsNullOrWhiteSpace(version)) return null;
            string trimmed = version!.Trim();
            int dot = trimmed.IndexOf('.');
            string head = dot < 0 ? trimmed : trimmed.Substring(0, dot);
            return Int32.TryParse(head, NumberStyles.None, CultureInfo.InvariantCulture, out int major) ? major : (int?)null;
        }

        /// <summary>
        /// Why an Admiral of this build refuses a Harbor, or null when it accepts the Harbor's version.
        /// </summary>
        /// <param name="harborVersion">The version in the Harbor's handshake; missing from a Harbor that does not state one.</param>
        /// <returns>The reason, which says what to install and where, or null.</returns>
        public static string? RefuseHarbor(string? harborVersion)
        {
            int own = Major(HarborProtocol.Version)!.Value;
            int? other = Major(harborVersion);
            if (other == own) return null;

            string facts = "This Admiral runs Armada " + Constants.ProductVersion + " and speaks Harbor protocol " + HarborProtocol.Version
                + ". This Harbor " + Describe(harborVersion) + ". ";
            if (other.HasValue && other.Value > own)
                return facts + "Update the Admiral to the release this Harbor came from, or install Armada Harbor " + Constants.ProductVersion + " on this computer.";
            return facts + "Install Armada Harbor " + FirstRelease + " or later on this computer and start it.";
        }

        /// <summary>
        /// Why a Harbor of this build refuses an Admiral, or null when it accepts the Admiral's version.
        /// </summary>
        /// <param name="admiralVersion">The version in the Admiral's handshake reply; a 1.x Admiral sends none.</param>
        /// <returns>The reason, which says what to install and where, or null.</returns>
        public static string? RefuseAdmiral(string? admiralVersion)
        {
            int own = Major(HarborProtocol.Version)!.Value;
            int? other = Major(admiralVersion);
            if (other == own) return null;

            string facts = "This Harbor is version " + Constants.ProductVersion + " and speaks Harbor protocol " + HarborProtocol.Version + ". ";
            if (other.HasValue && other.Value > own)
                return facts + "The Admiral " + Describe(admiralVersion) + ". Install the Armada Harbor release that matches the Admiral on this computer.";
            return facts + "The Admiral " + (other.HasValue ? Describe(admiralVersion) : "is an Armada 1.x release")
                + ". Install Armada " + FirstRelease + " or later on the Admiral's computer, or use the Harbor release that matches the Admiral.";
        }

        #endregion

        #region Private-Methods

        private static string Describe(string? version)
        {
            return Major(version).HasValue ? "speaks " + version!.Trim() : "does not state a protocol version";
        }

        #endregion
    }
}
