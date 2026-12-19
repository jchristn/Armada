namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Gives the planner a run to change a plan that a blocking finding says is wrong.
    /// </summary>
    public interface IPlanAmendments
    {
        /// <summary>
        /// Start the planner's run for a finding, or add the finding to a run that has not started.
        /// </summary>
        /// <param name="finding">A blocking finding about a plan, not answered yet.</param>
        /// <param name="beyondLimit">True when a manager or a person asked for one more than the plan gets on its own.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding, with its amendment run when one was given.</returns>
        Task<Finding> StartAsync(Finding finding, bool beyondLimit = false, CancellationToken token = default);
    }
}
