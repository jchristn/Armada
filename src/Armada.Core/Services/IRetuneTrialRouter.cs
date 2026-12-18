namespace Armada.Core.Services
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Decides which revision of its employee a mission runs under while a trial or a shadow run is on. The dispatch pass
    /// asks it for every mission it records a revision for.
    /// </summary>
    public interface IRetuneTrialRouter
    {
        /// <summary>
        /// The employee a mission runs as: the one given, or a copy with the definition and revision id of the revision
        /// under trial when the mission falls in the trial's share or belongs to a shadow run.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="employee">Employee with its active revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee to run as.</returns>
        Task<Employee> ApplyAsync(Mission mission, Employee employee, CancellationToken token = default);
    }
}
