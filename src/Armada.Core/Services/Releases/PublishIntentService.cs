namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Publishes a version once (AG-8.13). A release claims a version before anything is pushed, a push is written down before it
    /// begins, and whatever a stopped push left behind is settled by asking the registry. Thread safe: every change names the
    /// state it expects, so of two callers one wins.
    /// </summary>
    public sealed class PublishIntentService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly ReleaseEvents _Events;
        private readonly TimeProvider _Time;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="events">Events.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        public PublishIntentService(DatabaseDriver database, ArmadaSettings settings, ReleaseEvents events, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Events = events ?? throw new ArgumentNullException(nameof(events));
            _Time = time ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Claim a version of a package for a release. A release that holds it already gets its own intent back, however often it asks.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="package">The package.</param>
        /// <param name="expectedDigest">Digest of what was built, or null for a kind with several files.</param>
        /// <param name="parts">The files or platforms in push order, with their digests.</param>
        /// <param name="employeeId">The employee that claims.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether the release holds the version, and the intent that does.</returns>
        public async Task<PublishClaim> ClaimAsync(ReleaseRun run, PackageRegistry registry, string package, string? expectedDigest, List<PublishIntentPart>? parts, string? employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registry);
            if (String.IsNullOrWhiteSpace(run.ApprovedVersion)) throw new InvalidOperationException("A version is claimed after a person approved it.");
            PublishIntent wanted = new PublishIntent
            {
                TenantId = run.TenantId, RegistryId = registry.Id, VesselId = run.VesselId, Package = RegistryKindRules.NormalizePackage(registry.Kind, package),
                Version = RegistryKindRules.NormalizeVersion(registry.Kind, run.ApprovedVersion), ClaimKey = RegistryKindRules.ClaimKey(registry, package, run.ApprovedVersion),
                ReleaseId = run.ReleaseId, LineageId = run.LineageId, EmployeeId = employeeId, ExpectedDigest = expectedDigest, Parts = parts ?? new List<PublishIntentPart>(), CreatedUtc = Now(), LastUpdateUtc = Now()
            };
            PublishIntent? held = await _Database.PublishIntents.TryClaimAsync(wanted, token).ConfigureAwait(false);
            string what = wanted.Package + " " + wanted.Version + " at " + registry.Name;
            if (held == null)
            {
                PublishTelemetry.Reached(registry.Kind, PublishIntentStateEnum.Intent);
                await _Events.IntentAsync(wanted, "Claimed " + what + ".").ConfigureAwait(false);
                return new PublishClaim { Held = true, Created = true, Intent = wanted, Message = "Claimed " + what + "." };
            }

            if (held.ReleaseId != run.ReleaseId)
            {
                string why = held.State == PublishIntentStateEnum.Intent ? "Release " + held.ReleaseId + " holds " + what + ". Cancel that release, or release another version."
                    : "Release " + held.ReleaseId + (held.IsDeclaredLost ? " may have published " : " already published ") + what + " (" + held.State + "). Release another version.";
                return new PublishClaim { Held = false, Intent = held, Message = why };
            }

            if (SameContent(held, wanted)) return new PublishClaim { Held = true, Intent = held, Message = "This release already holds " + what + " (" + held.State + ")." };
            if (held.MayHavePushed) return new PublishClaim { Held = false, Intent = held, Message = "A push of " + what + " began with other content. The content of a claim cannot change after that." };
            held.ExpectedDigest = wanted.ExpectedDigest;
            if (!await _Database.PublishIntents.TryMoveAsync(held, PublishIntentStateEnum.Intent, token).ConfigureAwait(false)) return new PublishClaim { Held = false, Intent = held, Message = "The claim on " + what + " moved meanwhile. Try again." };
            await _Database.PublishIntents.SavePartsAsync(held.Id, wanted.Parts, token).ConfigureAwait(false);
            held.Parts = wanted.Parts;
            return new PublishClaim { Held = true, Intent = held, Message = "This release already holds " + what + "; its content is now what was built last." };
        }

        /// <summary>
        /// Write down that a push may begin, before the key is handed over or the push starts. A crash right after this is seen as
        /// a push that may have happened.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="missionId">The mission that gets the key, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when nothing may be pushed under this intent now. The caller must not push.</returns>
        public async Task<bool> TryStartPushAsync(PublishIntent intent, string? missionId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            if (!await _Database.PublishIntents.TryStartPushAsync(intent.Id, missionId, token).ConfigureAwait(false)) return false;
            PublishIntent? fresh = await _Database.PublishIntents.ReadAsync(intent.Id, token).ConfigureAwait(false);
            if (fresh == null) return false;
            intent.PushStartedUtc = fresh.PushStartedUtc;
            intent.Attempts = fresh.Attempts;
            intent.MissionId = missionId;
            await _Events.IntentAsync(intent, "A push of " + intent.Package + " " + intent.Version + " may begin (attempt " + intent.Attempts + ").").ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Record that a push was reported to have worked. Confirm still asks the registry.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the intent is Pushed now.</returns>
        public async Task<bool> MarkPushedAsync(PublishIntent intent, PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            if (intent.State == PublishIntentStateEnum.Confirmed || intent.State == PublishIntentStateEnum.Pushed && !intent.IsDeclaredLost) return true;
            if (intent.State != PublishIntentStateEnum.Intent && intent.State != PublishIntentStateEnum.Partial && !intent.IsDeclaredLost) return false;
            intent.PushedUtc ??= Now();
            return await MoveAsync(intent, registry, PublishIntentStateEnum.Pushed, "Pushed " + intent.Package + " " + intent.Version + " to " + registry.Name + ".", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether the answer of a registry would let an intent be pushed again. Nothing is written.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="probe">The answer.</param>
        /// <param name="consent">Whether a person said to go on.</param>
        /// <returns>True when it would.</returns>
        public bool WouldPublish(PublishIntent intent, PackageRegistry registry, RegistryProbeResult probe, bool consent = false)
        {
            ArgumentNullException.ThrowIfNull(registry);
            return PublishIntentRules.Decide(registry.Kind, intent, probe, Now(), TimeSpan.FromMinutes(_Settings.Publishing.SettleMinutes), consent).Settlement == PublishSettlementEnum.Publish;
        }

        /// <summary>
        /// Whether a registry holds what was built for an intent. Nothing is written.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="probe">The answer.</param>
        /// <returns>True when it does.</returns>
        public bool IsThere(PublishIntent intent, PackageRegistry registry, RegistryProbeResult probe)
        {
            ArgumentNullException.ThrowIfNull(registry);
            return PublishIntentRules.Decide(registry.Kind, intent, probe, Now(), TimeSpan.FromMinutes(_Settings.Publishing.SettleMinutes)).Settlement == PublishSettlementEnum.AlreadyPublished;
        }

        /// <summary>
        /// Write down that nobody knows whether a push arrived. The version counts as possibly published: its claim stays, and it
        /// is never pushed again.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="reason">Why a person declared it lost.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the intent moved meanwhile.</returns>
        public Task<bool> DeclareLostAsync(PublishIntent intent, PackageRegistry registry, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            if (intent.State != PublishIntentStateEnum.Intent && intent.State != PublishIntentStateEnum.Partial) return Task.FromResult(false);
            intent.PushedUtc = null;
            intent.Reason = "It may be published: a person declared its push lost. " + reason;
            return MoveAsync(intent, registry, PublishIntentStateEnum.Pushed, "The push of " + intent.Package + " " + intent.Version + " to " + registry.Name + " was declared lost: " + reason, token);
        }

        /// <summary>
        /// Free a version whose push was declared lost, when its Harbor and its registry say that it never arrived.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="reason">What they said.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the intent moved meanwhile.</returns>
        public async Task<bool> TryFreeLostAsync(PublishIntent intent, PackageRegistry registry, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            if (!await _Database.PublishIntents.TryFreeLostAsync(intent.Id, intent.Attempts, reason, token).ConfigureAwait(false)) return false;
            intent.State = PublishIntentStateEnum.Abandoned;
            intent.ClaimKey = null;
            intent.PushStartedUtc = null;
            intent.Reason = reason;
            PublishTelemetry.Reached(registry.Kind, PublishIntentStateEnum.Abandoned);
            await _Events.IntentAsync(intent, reason).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Take back that a push may begin, when it is certain that it never did.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task NeverBeganAsync(PublishIntent intent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            if (await _Database.PublishIntents.TryClearPushAsync(intent.Id, intent.Attempts, token).ConfigureAwait(false)) intent.PushStartedUtc = null;
        }

        /// <summary>
        /// Settle an intent with the answer of its registry, and write down what that answer means.
        /// </summary>
        /// <param name="intent">The intent. Updated with what was written.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="probe">The answer.</param>
        /// <param name="consent">Whether a person said to go on although the digests cannot be shown to be equal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to do now.</returns>
        public async Task<PublishDecision> SettleAsync(PublishIntent intent, PackageRegistry registry, RegistryProbeResult probe, bool consent = false, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(probe);
            PublishDecision decision = PublishIntentRules.Decide(registry.Kind, intent, probe, Now(), TimeSpan.FromMinutes(_Settings.Publishing.SettleMinutes), consent);
            PublishTelemetry.Settled(decision.Settlement);
            intent.RegistryDigest = probe.Digest ?? intent.RegistryDigest;
            switch (decision.Settlement)
            {
                case PublishSettlementEnum.AlreadyPublished:
                    if (intent.State == PublishIntentStateEnum.Pushed || intent.State == PublishIntentStateEnum.Confirmed) return decision;
                    intent.AlreadyPublished = true;
                    intent.PushedUtc ??= Now();
                    if (!await MoveAsync(intent, registry, PublishIntentStateEnum.Pushed, registry.Name + " already holds " + intent.Package + " " + intent.Version + " with the digest that was built (already_published).", token).ConfigureAwait(false)) return Moved();
                    return decision;

                case PublishSettlementEnum.Burned:
                    if (intent.State == PublishIntentStateEnum.Burned) return decision;
                    intent.Reason = decision.Reason;
                    if (!await MoveAsync(intent, registry, PublishIntentStateEnum.Burned, decision.Reason, token).ConfigureAwait(false)) return Moved();
                    PublishTelemetry.Attempted(registry.Kind, PublishAttemptOutcomeEnum.VerificationFailed, SinceStart(intent));
                    return decision;

                case PublishSettlementEnum.Publish:
                    return await ClearAsync(intent, registry, probe, decision, token).ConfigureAwait(false);

                default:
                    return decision;
            }
        }

        /// <summary>
        /// Record that a registry serves the version with the digest that was built.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the intent is Confirmed now.</returns>
        public async Task<bool> ConfirmAsync(PublishIntent intent, PackageRegistry registry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            if (intent.State == PublishIntentStateEnum.Confirmed) return true;
            if (intent.State != PublishIntentStateEnum.Pushed) return false;
            intent.ConfirmedUtc = Now();
            PublishTelemetry.Confirmed(registry.Kind, Math.Max(0, (intent.ConfirmedUtc.Value - (intent.PushedUtc ?? intent.ConfirmedUtc.Value)).TotalSeconds));
            if (!await MoveAsync(intent, registry, PublishIntentStateEnum.Confirmed, registry.Name + " serves " + intent.Package + " " + intent.Version + " with the digest that was built.", token).ConfigureAwait(false)) return false;
            PublishTelemetry.Attempted(registry.Kind, intent.AlreadyPublished ? PublishAttemptOutcomeEnum.AlreadyPublished : PublishAttemptOutcomeEnum.Published, SinceStart(intent));
            return true;
        }

        /// <summary>
        /// Give up an intent that pushed nothing, which frees its version.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a push may have begun.</returns>
        public async Task<bool> TryAbandonAsync(PublishIntent intent, PackageRegistry registry, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            ArgumentNullException.ThrowIfNull(registry);
            if (!await _Database.PublishIntents.TryAbandonAsync(intent.Id, reason, token).ConfigureAwait(false)) return false;
            intent.State = PublishIntentStateEnum.Abandoned;
            intent.ClaimKey = null;
            intent.Reason = reason;
            PublishTelemetry.Reached(registry.Kind, PublishIntentStateEnum.Abandoned);
            await _Events.IntentAsync(intent, "Gave up " + intent.Package + " " + intent.Version + " at " + registry.Name + ": " + reason).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Record a part that was pushed.
        /// </summary>
        /// <param name="intent">The intent.</param>
        /// <param name="name">The part.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task PartPushedAsync(PublishIntent intent, string name, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(intent);
            PublishIntentPart? part = intent.Parts.FirstOrDefault(p => p.Name == name);
            if (part == null || part.State == PublishIntentPartStateEnum.Pushed) return;
            part.State = PublishIntentPartStateEnum.Pushed;
            part.PushedUtc = Now();
            await _Database.PublishIntents.SavePartsAsync(intent.Id, intent.Parts, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private double? SinceStart(PublishIntent intent)
        {
            DateTime? started = intent.PushStartedUtc ?? intent.PushedUtc;
            return started.HasValue ? (Now() - started.Value).TotalSeconds : null;
        }

        private static PublishDecision Moved()
        {
            return new PublishDecision(PublishSettlementEnum.Unanswered, "The publish intent moved while the registry was asked. It is looked at again.");
        }

        private static bool SameContent(PublishIntent held, PublishIntent wanted)
        {
            return held.ExpectedDigest == wanted.ExpectedDigest
                && String.Join("|", held.Parts.Select(p => p.Name + "=" + p.Digest)) == String.Join("|", wanted.Parts.Select(p => p.Name + "=" + p.Digest));
        }

        // The registry does not hold all of it. What it does hold is written down, and the push that stopped is closed so another can start.
        private async Task<PublishDecision> ClearAsync(PublishIntent intent, PackageRegistry registry, RegistryProbeResult probe, PublishDecision decision, CancellationToken token)
        {
            List<string> there = PublishIntentRules.PartsThere(intent, probe);
            // The images of a container are there before its index is, and the tag does not show them.
            if (RegistryKindRules.For(registry.Kind).IndexLast) there.AddRange(intent.Parts.Where(p => p.State == PublishIntentPartStateEnum.Pushed).Select(p => p.Name));
            foreach (PublishIntentPart part in intent.Parts)
            {
                bool held = there.Contains(part.Name);
                part.State = held ? PublishIntentPartStateEnum.Pushed : PublishIntentPartStateEnum.Waiting;
                part.PushedUtc = held ? part.PushedUtc ?? Now() : null;
            }

            if (intent.Parts.Count > 0) await _Database.PublishIntents.SavePartsAsync(intent.Id, intent.Parts, token).ConfigureAwait(false);
            PublishIntentStateEnum next = there.Count > 0 ? PublishIntentStateEnum.Partial : PublishIntentStateEnum.Intent;
            if (intent.State != next && !await MoveAsync(intent, registry, next, decision.Reason, token).ConfigureAwait(false)) return Moved();

            if (intent.PushStartedUtc.HasValue)
            {
                if (!await _Database.PublishIntents.TryClearPushAsync(intent.Id, intent.Attempts, token).ConfigureAwait(false)) return Moved();
                intent.PushStartedUtc = null;
            }

            return decision;
        }

        private async Task<bool> MoveAsync(PublishIntent intent, PackageRegistry registry, PublishIntentStateEnum to, string message, CancellationToken token)
        {
            PublishIntentStateEnum from = intent.State;
            intent.State = to;
            if (!await _Database.PublishIntents.TryMoveAsync(intent, from, token).ConfigureAwait(false))
            {
                intent.State = from;
                return false;
            }

            PublishTelemetry.Reached(registry.Kind, to);
            await _Events.IntentAsync(intent, message).ConfigureAwait(false);
            return true;
        }

        #endregion
    }
}
