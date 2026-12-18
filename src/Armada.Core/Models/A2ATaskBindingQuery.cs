namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Which A2A tasks a list returns: one agent's, those of one principal, in one context, in one state, changed after a time.
    /// </summary>
    public class A2ATaskBindingQuery
    {
        #region Public-Members

        /// <summary>
        /// The agent: the tenant id and the employee's handle, joined by a slash.
        /// </summary>
        public string AgentId { get; set; } = String.Empty;

        /// <summary>
        /// Whether only the tasks of <see cref="Principal"/> are listed. A null principal then lists the tasks made without one.
        /// </summary>
        public bool ScopeToPrincipal { get; set; } = true;

        /// <summary>
        /// The principal whose tasks are listed.
        /// </summary>
        public string? Principal { get; set; } = null;

        /// <summary>
        /// Only this context, or null.
        /// </summary>
        public string? ContextId { get; set; } = null;

        /// <summary>
        /// Only this state, or null.
        /// </summary>
        public AgentTaskStateEnum? State { get; set; } = null;

        /// <summary>
        /// Only tasks changed after this time, or null.
        /// </summary>
        public DateTime? ChangedAfterUtc { get; set; } = null;

        /// <summary>
        /// Rows to skip.
        /// </summary>
        public int Offset { get; set; } = 0;

        /// <summary>
        /// Most rows to return.
        /// </summary>
        public int Limit { get; set; } = 50;

        #endregion
    }
}
