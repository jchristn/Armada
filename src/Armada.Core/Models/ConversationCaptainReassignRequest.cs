namespace Armada.Core.Models
{
    /// <summary>
    /// Body of POST /api/v1/conversations/{id}/captain-reassign.
    /// </summary>
    public class ConversationCaptainReassignRequest
    {
        /// <summary>
        /// Captain (cpt_ prefix) that takes the waiting reply; null or empty for any free captain. The field has to be present.
        /// </summary>
        public string? CaptainId { get; set; } = null;
    }
}
