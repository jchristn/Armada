namespace Armada.Core.Models
{
    /// <summary>
    /// Request body for POST /api/v1/credentials/{id}/reveal.
    /// </summary>
    public class RevealRequest
    {
        /// <summary>
        /// Longest reason.
        /// </summary>
        public const int MaxReasonLength = 1000;

        /// <summary>
        /// Why the value is needed. Recorded, and shown to the owner of the token.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
