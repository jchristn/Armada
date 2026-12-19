namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A request to an employee from outside its tree (AG-4.8, AG-4.18): a person or a peer over A2A, or a person's own tool
    /// session. It becomes a task like an assignment does.
    /// </summary>
    public class AgentTaskSubmission
    {
        #region Public-Members

        /// <summary>
        /// The id the task is to have (tsk_), when something already refers to it (files that came with the request), or null.
        /// </summary>
        public string? TaskId { get; set; } = null;

        /// <summary>
        /// The employee asked (emp_).
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Who asks: a person or a peer.
        /// </summary>
        public AgentTaskCallerKindEnum CallerKind { get; set; } = AgentTaskCallerKindEnum.Person;

        /// <summary>
        /// The context the request belongs to (A2A's contextId).
        /// </summary>
        public string? ContextId { get; set; } = null;

        /// <summary>
        /// A conversation of the employee that earlier requests in the same context used, or null to start one.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// What is asked.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// Short title, or null for the first line of the text.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// The vessel (vsl_) the caller asks the work to be done on, or null for a question that changes nothing.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Hand count the caller declared, or 0. The task's hop is one more, and never less than one.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// The lineage the task joins, or null for none (a peer's task is placed before it is submitted).
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The delegation depth of the task, at least 1.
        /// </summary>
        public int Depth { get; set; } = 1;

        #endregion
    }
}
