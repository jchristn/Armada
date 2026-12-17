namespace Armada.Core.ApiSurface
{
    using System;
    using System.Globalization;

    /// <summary>
    /// The answer to a client whose contract major differs from the Admiral's: both versions and the side to update. The
    /// Admiral sends it as the Data of a refusal, and the clients build the same one from the version the Admiral reports.
    /// </summary>
    public class ContractMismatchNotice
    {
        #region Public-Members

        /// <summary>
        /// The code of the refusal.
        /// </summary>
        public const string MismatchCode = "ContractMismatch";

        /// <summary>
        /// Value of <see cref="Update"/> when the client is the older side.
        /// </summary>
        public const string UpdateClient = "Client";

        /// <summary>
        /// Value of <see cref="Update"/> when the Admiral is the older side.
        /// </summary>
        public const string UpdateAdmiral = "Admiral";

        /// <summary>
        /// Always <c>ContractMismatch</c>.
        /// </summary>
        public string Code { get; set; } = MismatchCode;

        /// <summary>
        /// Contract version of the client.
        /// </summary>
        public string ClientContract { get; set; } = String.Empty;

        /// <summary>
        /// Contract version of the Admiral.
        /// </summary>
        public string AdmiralContract { get; set; } = String.Empty;

        /// <summary>
        /// The side to update: <c>Client</c> or <c>Admiral</c>.
        /// </summary>
        public string Update { get; set; } = UpdateClient;

        /// <summary>
        /// Where the upgrade is explained.
        /// </summary>
        public string Link { get; set; } = RetiredSurface.UpgradeGuideUrl;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Compare two contract versions by their major part.
        /// </summary>
        /// <param name="clientContract">Version of the client, or null when it named none.</param>
        /// <param name="admiralContract">Version of the Admiral, or null when it named none.</param>
        /// <returns>The notice when the majors differ, or null when they match or a side named no version. A version that
        /// cannot be read counts as a mismatch of the side that sent it.</returns>
        public static ContractMismatchNotice? Compare(string? clientContract, string? admiralContract)
        {
            if (String.IsNullOrWhiteSpace(clientContract) || String.IsNullOrWhiteSpace(admiralContract)) return null;
            int? client = Major(clientContract);
            int? admiral = Major(admiralContract);
            if (client != null && client == admiral) return null;
            bool admiralIsOlder = client != null && (admiral == null || client > admiral);
            return new ContractMismatchNotice
            {
                ClientContract = Printable(clientContract),
                AdmiralContract = Printable(admiralContract),
                Update = admiralIsOlder ? UpdateAdmiral : UpdateClient
            };
        }

        /// <summary>
        /// The refusal in words, for a person.
        /// </summary>
        /// <returns>Message.</returns>
        public string ToMessage()
        {
            string versions = "This client speaks contract " + ClientContract + " and the Admiral speaks contract " + AdmiralContract + ". ";
            return versions + (String.Equals(Update, UpdateAdmiral, StringComparison.Ordinal)
                ? "Update the Admiral to a release that speaks contract " + ClientContract + ", or use a client made for the Admiral's release."
                : "Update the client to a release that speaks contract " + AdmiralContract + ".") + " See " + Link + ".";
        }

        #endregion

        #region Private-Methods

        private static int? Major(string version)
        {
            string head = version.Trim().Split('.')[0];
            return Int32.TryParse(head, NumberStyles.None, CultureInfo.InvariantCulture, out int major) ? major : null;
        }

        private static string Printable(string version)
        {
            // The value comes from a header and goes into a message: bound it.
            string trimmed = version.Trim();
            return trimmed.Length > 16 ? trimmed.Substring(0, 16) : trimmed;
        }

        #endregion
    }
}
