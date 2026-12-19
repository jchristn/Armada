namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Publish intents (AG-8.13). Every change names what it expects to find, so two writers cannot both win.
    /// </summary>
    public interface IPublishIntentMethods
    {
        /// <summary>
        /// Claim a version of a package at a registry. One claim stands at a time, whoever asks and however often.
        /// </summary>
        /// <param name="intent">The intent, with its claim key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null when the claim was made; otherwise the intent that holds the version.</returns>
        Task<PublishIntent?> TryClaimAsync(PublishIntent intent, CancellationToken token = default);

        /// <summary>
        /// Read an intent with its parts.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intent, or null.</returns>
        Task<PublishIntent?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The intent that holds a version.
        /// </summary>
        /// <param name="claimKey">See <see cref="PublishIntent.KeyOf"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intent, or null when the version is free.</returns>
        Task<PublishIntent?> ReadStandingAsync(string claimKey, CancellationToken token = default);

        /// <summary>
        /// Every intent of a release, abandoned ones included.
        /// </summary>
        /// <param name="releaseId">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intents, oldest first.</returns>
        Task<List<PublishIntent>> EnumerateByReleaseAsync(string releaseId, CancellationToken token = default);

        /// <summary>
        /// The intents whose push a mission began.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intents, oldest first.</returns>
        Task<List<PublishIntent>> EnumerateByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// Record that a push may begin now: the key is about to be handed over, or Armada is about to push. Written before the act, so a crash in between is seen.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="missionId">The mission that gets the key, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the intent no longer waits for a push, so the caller must not push.</returns>
        Task<bool> TryStartPushAsync(string id, string? missionId, CancellationToken token = default);

        /// <summary>
        /// Record that the registry was asked after the push stopped and does not hold the version, so the intent has pushed nothing.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="attempts">The attempt that was settled. Another one that began meanwhile wins.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the intent moved meanwhile.</returns>
        Task<bool> TryClearPushAsync(string id, int attempts, CancellationToken token = default);

        /// <summary>
        /// Write the state, digests, times and reason of an intent that is still in the state the caller read.
        /// </summary>
        /// <param name="intent">The intent with its new state.</param>
        /// <param name="from">The state it must still be in.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it moved meanwhile.</returns>
        Task<bool> TryMoveAsync(PublishIntent intent, PublishIntentStateEnum from, CancellationToken token = default);

        /// <summary>
        /// Give up an intent that pushed nothing and free its version.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a push may have begun, or the intent ended already.</returns>
        Task<bool> TryAbandonAsync(string id, string reason, CancellationToken token = default);

        /// <summary>
        /// Give up an intent whose push was declared lost, once it is certain that nothing arrived, and free its version.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="attempts">The attempt that was settled.</param>
        /// <param name="reason">Why it is certain.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the intent moved meanwhile.</returns>
        Task<bool> TryFreeLostAsync(string id, int attempts, string reason, CancellationToken token = default);

        /// <summary>
        /// The intents whose push was declared lost and whose release ran on one of some Harbors, oldest change first.
        /// </summary>
        /// <param name="harborIds">The Harbors. None gives no intents.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intents with their parts.</returns>
        Task<List<PublishIntent>> EnumerateLostAsync(IReadOnlyCollection<string> harborIds, int limit, CancellationToken token = default);

        /// <summary>
        /// Replace the parts of an intent.
        /// </summary>
        /// <param name="id">The intent.</param>
        /// <param name="parts">The parts, in push order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task SavePartsAsync(string id, List<PublishIntentPart> parts, CancellationToken token = default);

        /// <summary>
        /// A page of intents with their parts.
        /// </summary>
        /// <param name="query">Page and created range.</param>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="state">Only this state.</param>
        /// <param name="releaseId">Only this release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<PublishIntent>> EnumerateAsync(EnumerationQuery query, string? tenantId, PublishIntentStateEnum? state, string? releaseId, CancellationToken token = default);
    }
}
