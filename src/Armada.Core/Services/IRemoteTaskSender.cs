namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Sends the questions and objectives given to a remote employee to its agent (AG-4.13). The assignment service asks
    /// it first whether the caller may send work outside, then starts the task.
    /// </summary>
    public interface IRemoteTaskSender
    {
        /// <summary>
        /// The refusal when the caller may not send work to this remote employee, or null.
        /// </summary>
        /// <param name="caller">Who sends it.</param>
        /// <param name="employee">The remote employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal or null.</returns>
        Task<AssignWorkResult?> RefuseAsync(AuthContext caller, Employee employee, CancellationToken token);

        /// <summary>
        /// Send a stored task to the agent, in the background, and settle the task when it ends.
        /// </summary>
        /// <param name="task">The task.</param>
        /// <param name="employee">The remote employee.</param>
        void Start(AgentTask task, Employee employee);

        /// <summary>
        /// Cancel a task: stop following it and cancel it at the agent, when it is with one. Returns at once; the agent is told in
        /// the background.
        /// </summary>
        /// <param name="taskId">Id of the task.</param>
        void Withdraw(string taskId);

        /// <summary>
        /// Whether this Admiral is sending or following a task now.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <returns>True while it is.</returns>
        bool IsSending(string taskId);
    }
}
