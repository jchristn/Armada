namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One thing the Agent Card lint found.
    /// </summary>
    public class AgentCardLintFinding
    {
        /// <summary>
        /// What it is.
        /// </summary>
        public AgentCardLintCodeEnum Code { get; set; } = AgentCardLintCodeEnum.MissingDescription;

        /// <summary>
        /// The card field or the skill Id it concerns, or null for the whole card.
        /// </summary>
        public string? Field { get; set; } = null;

        /// <summary>
        /// What to do about it, in a sentence.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
