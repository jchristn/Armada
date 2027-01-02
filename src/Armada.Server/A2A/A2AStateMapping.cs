namespace Armada.Server.A2A
{
    using Armada.Core.Enums;
    using Voltaic.A2A;

    /// <summary>
    /// The state table of A2A (archive/AGENTS_PLAN.md, A2A) as code: a task record's state and the protocol's are the same eight,
    /// one for one. The suite Services.A2AStateMapping holds every row.
    /// </summary>
    public static class A2AStateMapping
    {
        /// <summary>
        /// The protocol state of a task record's state.
        /// </summary>
        /// <param name="state">Task state.</param>
        /// <returns>The A2A state.</returns>
        public static TaskState ToProtocol(AgentTaskStateEnum state)
        {
            switch (state)
            {
                case AgentTaskStateEnum.Submitted: return TaskState.Submitted;
                case AgentTaskStateEnum.Working: return TaskState.Working;
                case AgentTaskStateEnum.InputRequired: return TaskState.InputRequired;
                case AgentTaskStateEnum.AuthRequired: return TaskState.AuthRequired;
                case AgentTaskStateEnum.Completed: return TaskState.Completed;
                case AgentTaskStateEnum.Failed: return TaskState.Failed;
                case AgentTaskStateEnum.Canceled: return TaskState.Canceled;
                default: return TaskState.Rejected;
            }
        }

        /// <summary>
        /// The task record's state of a protocol state. Unspecified reads as Submitted.
        /// </summary>
        /// <param name="state">A2A state.</param>
        /// <returns>The task state.</returns>
        public static AgentTaskStateEnum FromProtocol(TaskState state)
        {
            switch (state)
            {
                case TaskState.Working: return AgentTaskStateEnum.Working;
                case TaskState.InputRequired: return AgentTaskStateEnum.InputRequired;
                case TaskState.AuthRequired: return AgentTaskStateEnum.AuthRequired;
                case TaskState.Completed: return AgentTaskStateEnum.Completed;
                case TaskState.Failed: return AgentTaskStateEnum.Failed;
                case TaskState.Canceled: return AgentTaskStateEnum.Canceled;
                case TaskState.Rejected: return AgentTaskStateEnum.Rejected;
                default: return AgentTaskStateEnum.Submitted;
            }
        }

        /// <summary>
        /// Whether a state stops a task's run until someone answers: input-required and auth-required.
        /// </summary>
        /// <param name="state">Task state.</param>
        /// <returns>True for InputRequired and AuthRequired.</returns>
        public static bool IsInterrupted(AgentTaskStateEnum state)
        {
            return state == AgentTaskStateEnum.InputRequired || state == AgentTaskStateEnum.AuthRequired;
        }
    }
}
