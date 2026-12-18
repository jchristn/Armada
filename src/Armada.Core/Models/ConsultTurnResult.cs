namespace Armada.Core.Models
{
    /// <summary>
    /// How the turn that answers a consult ended.
    /// </summary>
    public class ConsultTurnResult
    {
        /// <summary>
        /// The answer, or null when there is none.
        /// </summary>
        public string? AnswerText { get; set; } = null;

        /// <summary>
        /// Why there is no answer.
        /// </summary>
        public string? ErrorText { get; set; } = null;

        /// <summary>
        /// The login that paid for the turn.
        /// </summary>
        public string? LoginId { get; set; } = null;
    }
}
