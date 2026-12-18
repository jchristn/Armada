namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// An employee's Agent Card with what it was made from: the overrides, the lint, the handle and the exposure (AG-3.10).
    /// </summary>
    public class AgentCardDetail
    {
        /// <summary>
        /// Employee ID.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The employee's handle, which the card's address uses.
        /// </summary>
        public string Handle { get; set; } = "";

        /// <summary>
        /// Who outside the Admiral may fetch the card. None until a person raises it.
        /// </summary>
        public EmployeeExposureEnum Exposure { get; set; } = EmployeeExposureEnum.None;

        /// <summary>
        /// Number of the revision the card was generated from, or null when the employee has none.
        /// </summary>
        public int? RevisionNumber { get; set; } = null;

        /// <summary>
        /// The card, with the overrides applied. Its JSON is a valid A2A 1.0 Agent Card.
        /// </summary>
        public AgentCard Card { get; set; } = new AgentCard();

        /// <summary>
        /// What a person or the manager wrote over the generated card.
        /// </summary>
        public AgentCardOverrides Overrides { get; set; } = new AgentCardOverrides();

        /// <summary>
        /// What the lint found.
        /// </summary>
        public AgentCardLint Lint { get; set; } = new AgentCardLint();
    }
}
