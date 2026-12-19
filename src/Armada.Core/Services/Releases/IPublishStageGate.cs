namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Holds a Publish stage to its release commands (AG-8.12): what its process is given when it starts, and which tool calls it may make.
    /// </summary>
    public interface IPublishStageGate
    {
        /// <summary>
        /// Whether a mission is the Publish stage of a release.
        /// </summary>
        /// <param name="mission">The mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it is, or was.</returns>
        Task<bool> GovernsAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// Check every condition, lay out the workspace and write down that a push may begin. The key is handed over after that.
        /// </summary>
        /// <param name="mission">A mission that <see cref="GovernsAsync"/> names.</param>
        /// <param name="captain">The captain that starts.</param>
        /// <param name="workspace">Its workspace.</param>
        /// <param name="harborId">The Harbor it starts on, or null for the Admiral's host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant that must deliver the key, or null when the captain gets none.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold. No push may begin then.</exception>
        Task<string?> PrepareAsync(Mission mission, Captain captain, string workspace, string? harborId, CancellationToken token = default);

        /// <summary>
        /// Take back that a push may begin, for a stage whose key could not be handed over. Its process never started.
        /// </summary>
        /// <param name="missionId">The mission.</param>
        /// <param name="problem">Why it got no key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The exception to throw.</returns>
        Task<ReleaseBlockedException> WithoutKeyAsync(string missionId, string problem, CancellationToken token = default);

        /// <summary>
        /// Decide a tool call of a Publish stage. Rules and people are not asked.
        /// </summary>
        /// <param name="missionId">The mission that calls.</param>
        /// <param name="workspace">Its workspace.</param>
        /// <param name="tool">The tool.</param>
        /// <param name="input">The tool's input as JSON.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision, or null when the mission is no Publish stage.</returns>
        Task<PublishToolDecision?> DecideToolAsync(string missionId, string? workspace, string tool, string input, CancellationToken token = default);
    }
}
