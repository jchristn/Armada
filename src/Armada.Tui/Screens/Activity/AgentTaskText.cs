namespace Armada.Tui.Screens.Activity
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Agent tasks in words. Thread-safe (stateless).
    /// </summary>
    public static class AgentTaskText
    {
        #region Public-Methods

        /// <summary>
        /// Where a task stands, in English.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Label.</returns>
        public static string State(AgentTaskStateEnum state)
        {
            switch (state)
            {
                case AgentTaskStateEnum.Submitted: return "Waits to start";
                case AgentTaskStateEnum.InputRequired: return "Waits for an answer";
                case AgentTaskStateEnum.AuthRequired: return "Waits for approval";
                case AgentTaskStateEnum.Canceled: return "Cancelled";
                case AgentTaskStateEnum.Rejected: return "Refused";
                default: return state.ToString();
            }
        }

        /// <summary>
        /// How much attention a state asks for.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(AgentTaskStateEnum state)
        {
            switch (state)
            {
                case AgentTaskStateEnum.Working: return StatusSeverityEnum.Running;
                case AgentTaskStateEnum.Completed: return StatusSeverityEnum.Success;
                case AgentTaskStateEnum.Failed: return StatusSeverityEnum.Error;
                case AgentTaskStateEnum.Submitted: return StatusSeverityEnum.Info;
                default: return StatusSeverityEnum.Warning;
            }
        }

        /// <summary>
        /// Who asked: the employee or the person by name, or a peer.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="task">Task.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Caller(TuiContext context, AgentTask task)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(task);
            if (task.CallerKind == AgentTaskCallerKindEnum.Peer) return context.Loc.T("A peer");
            return context.Names.Employee(task.CallerEmployeeId) ?? context.Names.Person(task.CallerUserId) ?? EnumWords.Say(context.Loc, task.CallerKind.ToString());
        }

        #endregion
    }
}
