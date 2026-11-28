namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Parses a login status from the words the tables print ("signed-in", "not-verified", "host-unreachable",
    /// "check-failed") as well as the API names (<c>SignedIn</c>, <c>Unverified</c>, <c>Unreachable</c>, <c>Error</c>).
    /// </summary>
    public static class RuntimeLoginStatusParser
    {
        /// <summary>
        /// The values <c>--status</c> accepts, as shown in help and errors.
        /// </summary>
        public const string AcceptedValues = "signed-in, signed-out, expired, not-verified, host-unreachable, check-failed";

        /// <summary>
        /// Parse a status.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <param name="status">Parsed status.</param>
        /// <returns>True when the text names a status.</returns>
        public static bool TryParse(string? value, out RuntimeLoginStatusEnum status)
        {
            status = RuntimeLoginStatusEnum.Unverified;
            if (String.IsNullOrWhiteSpace(value)) return false;
            string key = value.Trim().Replace("-", "", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).Replace(" ", "", StringComparison.Ordinal).ToLowerInvariant();
            switch (key)
            {
                case "signedin": status = RuntimeLoginStatusEnum.SignedIn; return true;
                case "signedout": status = RuntimeLoginStatusEnum.SignedOut; return true;
                case "expired": status = RuntimeLoginStatusEnum.Expired; return true;
                case "notverified":
                case "unverified": status = RuntimeLoginStatusEnum.Unverified; return true;
                case "hostunreachable":
                case "unreachable": status = RuntimeLoginStatusEnum.Unreachable; return true;
                case "checkfailed":
                case "error": status = RuntimeLoginStatusEnum.Error; return true;
                default: return false;
            }
        }
    }
}
