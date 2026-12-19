namespace Armada.Core.Services.Triggers
{
    using Armada.Core.Models;

    /// <summary>
    /// The objective an intake rule wrote.
    /// </summary>
    public sealed class TriggerIntakeResult
    {
        /// <summary>
        /// The objective.
        /// </summary>
        public Objective Objective { get; set; } = new Objective();

        /// <summary>
        /// True when it was created, false when the one with the same source id was updated.
        /// </summary>
        public bool Created { get; set; } = false;
    }
}
