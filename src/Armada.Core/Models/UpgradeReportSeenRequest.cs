namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Says on which kind of client the caller has seen the What Changed page.
    /// </summary>
    public class UpgradeReportSeenRequest
    {
        /// <summary>
        /// The client the page was shown in.
        /// </summary>
        public CredentialClientEnum Client { get; set; } = CredentialClientEnum.Unknown;
    }
}
