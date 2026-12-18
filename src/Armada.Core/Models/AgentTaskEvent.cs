namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One step in the history of a task: a change of state, with what was said. An A2A stream replays these.
    /// </summary>
    public class AgentTaskEvent
    {
        #region Public-Members

        /// <summary>
        /// Event id (tke_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AgentTaskEventIdPrefix, 24);

        /// <summary>
        /// Task id (tsk_).
        /// </summary>
        public string TaskId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Order within the task, from one.
        /// </summary>
        public int Sequence { get; set; } = 0;

        /// <summary>
        /// State after the step.
        /// </summary>
        public AgentTaskStateEnum State { get; set; } = AgentTaskStateEnum.Submitted;

        /// <summary>
        /// What happened, in words.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// Turn that made the step (trn_), or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// What the step holds: a change of state (the default), or an A2A message or artifact in <see cref="Payload"/>.
        /// </summary>
        public AgentTaskEventKindEnum Kind { get; set; } = AgentTaskEventKindEnum.State;

        /// <summary>
        /// The A2A message or artifact as JSON, for a step that holds one; null for a change of state.
        /// </summary>
        public string? Payload { get; set; } = null;

        /// <summary>
        /// When it happened.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AgentTaskEvent()
        {
        }

        #endregion
    }
}
