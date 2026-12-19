namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One request to an employee: an assignment from its manager, and from Phase 4 an A2A request. Its states are A2A's.
    /// The attribution columns describe the employee that does the work (<see cref="AttributedRecord.EmployeeId"/>).
    /// </summary>
    public class AgentTask : AttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Task id (tsk_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AgentTaskIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What the task asks for.
        /// </summary>
        public AgentTaskKindEnum Kind { get; set; } = AgentTaskKindEnum.Question;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public AgentTaskStateEnum State { get; set; } = AgentTaskStateEnum.Submitted;

        /// <summary>
        /// Who asked.
        /// </summary>
        public AgentTaskCallerKindEnum CallerKind { get; set; } = AgentTaskCallerKindEnum.Employee;

        /// <summary>
        /// The employee that asked (emp_), for an assignment its manager.
        /// </summary>
        public string? CallerEmployeeId { get; set; } = null;

        /// <summary>
        /// The person the asking run worked for, or the person who asked.
        /// </summary>
        public string? CallerUserId { get; set; } = null;

        /// <summary>
        /// Conversation of the run that asked, where the completion notice goes. Null sends it to the asker's own turns.
        /// </summary>
        public string? CallerConversationId { get; set; } = null;

        /// <summary>
        /// A2A context: a conversation, or the objective the work belongs to.
        /// </summary>
        public string? ContextId { get; set; } = null;

        /// <summary>
        /// Short title.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// What is asked, in the asker's words.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Vessel the work is on, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Voyage the task stands for (vyg_), or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Mission the task stands for (msn_), or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The employee's conversation where its turns read the task, or null for work that is dispatched.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The item filed in the employee's inbox (eib_), or null.
        /// </summary>
        public string? InboxItemId { get; set; } = null;

        /// <summary>
        /// The last turn of the employee that read the task (trn_), or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The task the asker was working on when it asked (tsk_), or null for an assignment made outside any other.
        /// </summary>
        public string? ParentTaskId { get; set; } = null;

        /// <summary>
        /// Hand count from the lineage's root when the task was made.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Assignments nested to reach this one: one for an assignment made outside any other.
        /// </summary>
        public int Depth { get; set; } = 1;

        /// <summary>
        /// The answer or the outcome, once the task ended.
        /// </summary>
        public string? ResultText { get; set; } = null;

        /// <summary>
        /// Why it ended without a result, or null.
        /// </summary>
        public string? ErrorText { get; set; } = null;

        /// <summary>
        /// Key under which an outside caller's repeated request returns this task, or null.
        /// </summary>
        public string? RequestKey { get; set; } = null;

        /// <summary>
        /// When it was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it ended, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// The fan-out this task is one branch of (tfo_), or null for a single assignment. A branch sends no completion notice
        /// of its own: the fan-out sends one for all of them.
        /// </summary>
        public string? FanOutId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AgentTask()
        {
        }

        #endregion
    }
}
