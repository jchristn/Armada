namespace Armada.Core.Services.Scaffolding
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Dispatches the mission that writes the first version of a new repository in a scratch workspace seeded from the
    /// scaffold's directory (AG-6.16 with AG-6.8). The mission writes files only and holds no credential; the Admiral pushes.
    /// </summary>
    public interface IScaffoldMissions
    {
        /// <summary>
        /// Dispatch the scaffolding mission.
        /// </summary>
        /// <param name="caller">Who asked: the employee's run or the person.</param>
        /// <param name="scaffold">The scaffold, with its directory, instructions and fleet.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The mission id.</returns>
        Task<string> DispatchAsync(AuthContext caller, VesselScaffold scaffold, CancellationToken token = default);

        /// <summary>
        /// The directory the finished mission left its files in, to be pushed: the scratch workspace it ran in.
        /// </summary>
        /// <param name="scaffold">The scaffold.</param>
        /// <param name="mission">The mission, finished.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The directory, or null to push the scaffold's own directory.</returns>
        Task<string?> ResultDirectoryAsync(VesselScaffold scaffold, Mission mission, CancellationToken token = default);
    }
}
