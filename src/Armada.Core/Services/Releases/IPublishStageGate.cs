namespace Armada.Core.Services.Releases
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;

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
        /// Check every condition, lay out the workspace, write down that a push may begin, and hand over the key.
        /// </summary>
        /// <param name="mission">A mission that <see cref="GovernsAsync"/> names.</param>
        /// <param name="captain">The captain that starts.</param>
        /// <param name="workspace">Its workspace.</param>
        /// <param name="onHarbor">Whether it starts on a Harbor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the process is handed, or null when it gets no key.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold. Nothing was handed over.</exception>
        Task<SecretRunMaterial?> PrepareAsync(Mission mission, Captain captain, string workspace, bool onHarbor, CancellationToken token = default);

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
