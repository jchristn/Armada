namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// The rules of a task's states, which are A2A's: which are final, and what the work a task stands for maps to.
    /// </summary>
    public static class AgentTaskStates
    {
        /// <summary>
        /// Whether a task in this state has ended and changes no more.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>True for Completed, Failed, Canceled and Rejected.</returns>
        public static bool IsFinal(AgentTaskStateEnum state)
        {
            return state == AgentTaskStateEnum.Completed || state == AgentTaskStateEnum.Failed || state == AgentTaskStateEnum.Canceled || state == AgentTaskStateEnum.Rejected;
        }

        /// <summary>
        /// The state of a task that stands for a voyage.
        /// </summary>
        /// <param name="status">Voyage status.</param>
        /// <returns>Submitted before it starts, Working while it runs, then Completed, Failed or Canceled.</returns>
        public static AgentTaskStateEnum ForVoyage(VoyageStatusEnum status)
        {
            switch (status)
            {
                case VoyageStatusEnum.Complete: return AgentTaskStateEnum.Completed;
                case VoyageStatusEnum.Failed: return AgentTaskStateEnum.Failed;
                case VoyageStatusEnum.Cancelled: return AgentTaskStateEnum.Canceled;
                case VoyageStatusEnum.InProgress: return AgentTaskStateEnum.Working;
                default: return AgentTaskStateEnum.Submitted;
            }
        }

        /// <summary>
        /// The state of a task that stands for an objective. An objective that is done for the team completes the task.
        /// </summary>
        /// <param name="status">Objective status.</param>
        /// <returns>Completed for Completed, Released and Deployed; Canceled for Cancelled; Working otherwise.</returns>
        public static AgentTaskStateEnum ForObjective(ObjectiveStatusEnum status)
        {
            switch (status)
            {
                case ObjectiveStatusEnum.Completed:
                case ObjectiveStatusEnum.Released:
                case ObjectiveStatusEnum.Deployed:
                    return AgentTaskStateEnum.Completed;
                case ObjectiveStatusEnum.Cancelled:
                    return AgentTaskStateEnum.Canceled;
                default:
                    return AgentTaskStateEnum.Working;
            }
        }

        /// <summary>
        /// The state of a task that stands for a consult.
        /// </summary>
        /// <param name="state">Consult state.</param>
        /// <returns>Submitted while queued, Working while it runs, Completed with an answer, Canceled when stopped, else Failed.</returns>
        public static AgentTaskStateEnum ForConsult(ConsultStateEnum state)
        {
            switch (state)
            {
                case ConsultStateEnum.Queued: return AgentTaskStateEnum.Submitted;
                case ConsultStateEnum.Running: return AgentTaskStateEnum.Working;
                case ConsultStateEnum.Answered: return AgentTaskStateEnum.Completed;
                case ConsultStateEnum.Cancelled: return AgentTaskStateEnum.Canceled;
                default: return AgentTaskStateEnum.Failed;
            }
        }
    }
}
