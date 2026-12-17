namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to lifting the quarantine of a captain that is not in quarantine.
    /// </summary>
    public class CaptainNotQuarantined
    {
        /// <summary>
        /// Always not_quarantined.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The captain.
        /// </summary>
        public string CaptainId { get; set; } = "";
    }
}
