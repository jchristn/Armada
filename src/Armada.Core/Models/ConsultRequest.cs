namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What consult_employee takes.
    /// </summary>
    public class ConsultRequest
    {
        /// <summary>
        /// Who is asked: ID, name or handle.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The question.
        /// </summary>
        public string? Question { get; set; } = null;

        /// <summary>
        /// IDs and paths the question points to.
        /// </summary>
        [CollectionBound(ConsultService.MaxReferences, Reason = "ConsultService refuses more")]
        public List<string>? References { get; set; } = null;
    }
}
