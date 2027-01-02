namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Shared rules for applying a client-supplied replacement body to a stored record on update. The REST PUT routes
    /// and the WebSocket update_* commands both go through these methods so that server-owned fields (tenant and owner,
    /// operational state, timestamps) are preserved the same way on every surface and cannot be cleared or spoofed by
    /// omitting or sending them in the body.
    /// </summary>
    public static class EntityUpdateMerger
    {
        #region Public-Methods

        /// <summary>Clear server-derived metadata supplied by an external mission creator: concurrency, employee, revision, and the state and history of a run.</summary>
        public static void ResetMissionConcurrencyMetadata(Mission mission)
        {
            mission.RescueOfMissionId = null;
            mission.BaseBranchName = null;
            mission.ReadyUtc = null;
            mission.AssignedUtc = null;
            mission.Depth = 0;
            mission.OwnedPathsJson = null;
            mission.ReadsPathsJson = null;
            mission.EmployeeId = null;
            mission.RevisionId = null;
            mission.LineageId = null;
            mission.Hop = 0;
            mission.LineageDepth = 0;
            new DispatchTerms().ApplyTo(mission);

            // What a run writes while it works. A client that could send a process id here could have the Admiral stop
            // any process of its account by cancelling the mission.
            mission.Status = MissionStatusEnum.Pending;
            mission.ProcessId = null;
            mission.ProcessStartedPid = null;
            mission.ProcessStartedUtc = null;
            mission.LaunchIntentUtc = null;
            mission.LaunchJobId = null;
            mission.LastHeartbeatUtc = null;
            mission.AssignedHarborId = null;
            mission.DockId = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.TotalRuntimeMs = null;
            mission.FirstOutputUtc = null;
            mission.StageSegmentStartedUtc = null;
            mission.StageElapsedMs = 0;
            mission.StartCommit = null;
            mission.CommitHash = null;
            mission.DiffSnapshot = null;
            mission.AgentOutput = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.LastBlackBoxEntryId = null;
            mission.IsRescue = false;
            mission.TierUpCount = 0;
            mission.TieredUpFromCaptainId = null;
            mission.TieredUpFromLoginId = null;
            mission.TieredUpFromModel = null;
            mission.ArchitectSourceMissionId = null;
            mission.ArchitectPlanIndex = null;
            mission.FanOutCompletedUtc = null;
            mission.ReviewComment = null;
            mission.ReviewedByUserId = null;
            mission.ReviewRequestedUtc = null;
            mission.ReviewDeadlineUtc = null;
            mission.ReviewedUtc = null;
            mission.PlaybookSnapshots = new List<MissionPlaybookSnapshot>();
            mission.AssignmentBlocker = null;
            mission.Standing = null;
            mission.Activity = null;
            mission.Waits = null;
            mission.RestoredMissionIds = null;
        }

        /// <summary>
        /// Apply a fleet replacement body: the body supplies the editable fields; id, tenant, owner, and creation time
        /// come from the stored record.
        /// </summary>
        /// <param name="existing">Stored fleet.</param>
        /// <param name="incoming">Client-supplied replacement body.</param>
        /// <returns>The record to persist (the incoming instance with server-owned fields restored).</returns>
        public static Fleet MergeFleet(Fleet existing, Fleet incoming)
        {
            if (existing == null) throw new ArgumentNullException(nameof(existing));
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));

            incoming.Id = existing.Id;
            incoming.TenantId = existing.TenantId;
            incoming.UserId = existing.UserId;
            incoming.CreatedUtc = existing.CreatedUtc;
            incoming.LastUpdateUtc = DateTime.UtcNow;
            return incoming;
        }

        /// <summary>
        /// Apply a vessel replacement body: the body supplies the editable fields; id, tenant, and owner come from the
        /// stored record, and the GitHub token override is kept unless the body explicitly carries the field.
        /// </summary>
        /// <param name="existing">Stored vessel.</param>
        /// <param name="incoming">Client-supplied replacement body.</param>
        /// <returns>The record to persist (the incoming instance with server-owned fields restored).</returns>
        public static Vessel MergeVessel(Vessel existing, Vessel incoming)
        {
            if (existing == null) throw new ArgumentNullException(nameof(existing));
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));

            incoming.Id = existing.Id;
            incoming.TenantId = existing.TenantId;
            incoming.UserId = existing.UserId;
            if (incoming.GitHubTokenOverrideSpecified)
            {
                incoming.NormalizeGitHubTokenOverride();
            }
            else
            {
                incoming.GitHubTokenOverride = null;
                incoming.GitHubTokenSecretId = existing.GitHubTokenSecretId;
            }
            return incoming;
        }

        /// <summary>
        /// Apply a mission update body: only the metadata fields (title, description, priority, vessel, voyage, branch,
        /// pull request URL, parent mission) are copied onto the stored record. Status, captain, dock, process, commit,
        /// diff, tenant, owner, and timestamps are preserved. The employee and duty are checked first, by
        /// <see cref="MissionEmployeeFields"/> and the stage employee resolver.
        /// </summary>
        /// <param name="existing">Stored mission; it is modified in place.</param>
        /// <param name="incoming">Client-supplied update body.</param>
        /// <returns>The record to persist (the stored instance with the metadata fields applied).</returns>
        public static Mission MergeMission(Mission existing, Mission incoming)
        {
            if (existing == null) throw new ArgumentNullException(nameof(existing));
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));

            existing.Title = incoming.Title;
            existing.Description = incoming.Description;
            existing.Priority = incoming.Priority;
            existing.VesselId = incoming.VesselId;
            existing.VoyageId = incoming.VoyageId;
            existing.BranchName = incoming.BranchName;
            existing.PrUrl = incoming.PrUrl;
            existing.ParentMissionId = incoming.ParentMissionId;
            existing.LastUpdateUtc = DateTime.UtcNow;
            return existing;
        }

        /// <summary>
        /// Apply a captain replacement body: the body supplies the configuration fields (name, runtime, model, employee
        /// and runtime options); id, tenant, owner, operational state (state, active mission identities, exclusive session, process,
        /// recovery attempts, quarantine, heartbeats), and creation time come from the stored record. Runtime options
        /// are normalized for the runtime as on create.
        /// </summary>
        /// <param name="existing">Stored captain.</param>
        /// <param name="incoming">Client-supplied replacement body.</param>
        /// <returns>The record to persist (the incoming instance with server-owned fields restored).</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="existing"/> or <paramref name="incoming"/> is null.</exception>
        public static Captain MergeCaptain(Captain existing, Captain incoming)
        {
            return MergeCaptain(existing, incoming, CaptainUpdateFieldPresence.All());
        }

        /// <summary>
        /// Apply a partial captain update body: each configuration field (name, runtime, model, inference endpoint,
        /// system instructions, employees, reasoning effort, tier, runtime options) the body carries replaces the
        /// stored value, including an explicit null that clears it; each field the body omits keeps the stored value.
        /// Server-owned fields are preserved as in <see cref="MergeCaptain(Captain, Captain)"/>.
        /// </summary>
        /// <param name="existing">Stored captain.</param>
        /// <param name="incoming">Client-supplied update body.</param>
        /// <param name="presence">Which fields the body carried.</param>
        /// <returns>The record to persist (the incoming instance with omitted and server-owned fields restored).</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static Captain MergeCaptain(Captain existing, Captain incoming, CaptainUpdateFieldPresence presence)
        {
            if (existing == null) throw new ArgumentNullException(nameof(existing));
            if (incoming == null) throw new ArgumentNullException(nameof(incoming));
            if (presence == null) throw new ArgumentNullException(nameof(presence));

            if (!presence.Has(nameof(Captain.Name)) || String.IsNullOrEmpty(incoming.Name)) incoming.Name = existing.Name;
            if (!presence.Has(nameof(Captain.Active))) incoming.Active = existing.Active;
            if (!presence.Has(nameof(Captain.MaxConcurrency))) incoming.MaxConcurrency = existing.MaxConcurrency;
            incoming.ActiveMissionCount = existing.ActiveMissionCount;
            incoming.ActiveMissionIds = existing.ActiveMissionIds;
            incoming.CurrentSessionId = existing.CurrentSessionId;
            incoming.Login = existing.Login;
            if (!presence.Has(nameof(Captain.Runtime))) incoming.Runtime = existing.Runtime;
            if (!presence.Has(nameof(Captain.Model))) incoming.Model = existing.Model;
            if (!presence.Has(nameof(Captain.ModelEndpointId))) incoming.ModelEndpointId = existing.ModelEndpointId;
            if (!presence.Has(nameof(Captain.LoginId))) incoming.LoginId = existing.LoginId;
            if (!presence.Has(nameof(Captain.SystemInstructions))) incoming.SystemInstructions = existing.SystemInstructions;
            if (!presence.Has(nameof(Captain.AllowedDuties))) incoming.AllowedDuties = existing.AllowedDuties;
            if (!presence.Has(nameof(Captain.ReasoningEffort))) incoming.ReasoningEffort = existing.ReasoningEffort;
            if (!presence.Has(nameof(Captain.Tier))) incoming.Tier = existing.Tier;
            if (!presence.Has(nameof(Captain.RuntimeOptionsJson))) incoming.RuntimeOptionsJson = existing.RuntimeOptionsJson;
            // Usage capture configuration: an omitted field keeps the stored value, so an unrelated edit (for example a
            // rename) never disables capture or drops a Custom command. Mode is restored before the command because
            // leaving Custom clears the command; an omitted command in a body that switches into Custom keeps the
            // stored command only when one exists.
            if (!presence.Has(nameof(Captain.UsageCaptureEnabled))) incoming.UsageCaptureEnabled = existing.UsageCaptureEnabled;
            // R17-4.1: stage time settings change only when the body carries them; an explicit null clears one.
            if (!presence.Has(nameof(Captain.FirstResponseTimeoutMs))) incoming.FirstResponseTimeoutMs = existing.FirstResponseTimeoutMs;
            if (!presence.Has(nameof(Captain.StageBudgetMinutes))) incoming.StageBudgetMinutes = existing.StageBudgetMinutes;
            if (!presence.Has(nameof(Captain.OverrunAction))) incoming.OverrunAction = existing.OverrunAction;
            if (!presence.Has(nameof(Captain.UsageCaptureIntervalSeconds))) incoming.UsageCaptureIntervalSeconds = existing.UsageCaptureIntervalSeconds;
            if (!presence.Has(nameof(Captain.UsageCaptureMode))) incoming.UsageCaptureMode = existing.UsageCaptureMode;
            if (!presence.Has(nameof(Captain.UsageCaptureHarborId))) incoming.UsageCaptureHarborId = existing.UsageCaptureHarborId;
            if (!presence.Has(nameof(Captain.UsageCaptureCommand)))
            {
                string? storedCommand = existing.UsageCaptureCommand;
                if (storedCommand != null) incoming.UsageCaptureCommand = storedCommand;
            }

            incoming.Id = existing.Id;
            incoming.TenantId = existing.TenantId;
            incoming.UserId = existing.UserId;
            incoming.State = existing.State;
            incoming.ProcessId = existing.ProcessId;
            incoming.RecoveryAttempts = existing.RecoveryAttempts;
            incoming.QuarantineUntilUtc = existing.QuarantineUntilUtc;
            incoming.QuarantineReason = existing.QuarantineReason;
            // The CLI permission policy changes only through its own endpoint (PUT /api/v1/captains/{id}/cli-permission-policy).
            incoming.CliPermissionPolicy = existing.CliPermissionPolicy;
            // The model profile reference is set by Armada when it observes the captain's model, never by a client.
            incoming.ModelProfileId = existing.ModelProfileId;
            incoming.LastHeartbeatUtc = existing.LastHeartbeatUtc;
            incoming.LastProcessAliveUtc = existing.LastProcessAliveUtc;
            incoming.CreatedUtc = existing.CreatedUtc;
            incoming.LastUpdateUtc = DateTime.UtcNow;
            NormalizeCaptainRuntimeOptions(incoming, existing);
            return incoming;
        }

        /// <summary>
        /// Reset the server-owned operational state of a captain a client asked to create, so it starts idle: no
        /// state, execution slots, session, process, recovery count, quarantine, heartbeat or model profile carried over
        /// from the request, and server creation timestamps. Configuration fields (name, runtime, model, employees,
        /// tier, runtime options, CLI permission policy, concurrency, usage capture, Active) and the optional id are kept.
        /// </summary>
        /// <param name="captain">Captain to reset in place.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="captain"/> is null.</exception>
        public static void ResetCaptainOperationalState(Captain captain)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));

            DateTime now = DateTime.UtcNow;
            captain.State = CaptainStateEnum.Idle;
            captain.ActiveMissionCount = 0;
            captain.ActiveMissionIds.Clear();
            captain.CurrentSessionId = null;
            captain.Assignment = null;
            captain.Login = null;
            captain.ProcessId = null;
            captain.RecoveryAttempts = 0;
            captain.QuarantineUntilUtc = null;
            captain.QuarantineReason = null;
            captain.LastHeartbeatUtc = null;
            captain.LastProcessAliveUtc = null;
            captain.ModelProfileId = null;
            captain.CreatedUtc = now;
            captain.LastUpdateUtc = now;
        }

        /// <summary>
        /// Normalize a captain's runtime options for its runtime. Only Mux captains have options; they keep
        /// their stored options when the body omits them.
        /// </summary>
        /// <param name="captain">Captain to normalize in place.</param>
        /// <param name="existing">Stored captain on update, or null on create.</param>
        public static void NormalizeCaptainRuntimeOptions(Captain captain, Captain? existing = null)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));

            if (captain.Runtime != AgentRuntimeEnum.Mux)
            {
                captain.RuntimeOptionsJson = null;
                return;
            }

            if (String.IsNullOrWhiteSpace(captain.RuntimeOptionsJson) &&
                existing != null &&
                existing.Runtime == AgentRuntimeEnum.Mux &&
                !String.IsNullOrWhiteSpace(existing.RuntimeOptionsJson))
            {
                captain.RuntimeOptionsJson = existing.RuntimeOptionsJson;
                RemovedMuxConfigDirectory.DropWhenBound(captain);
                return;
            }

            if (String.IsNullOrWhiteSpace(captain.RuntimeOptionsJson))
            {
                captain.RuntimeOptionsJson = null;
            }

            RemovedMuxConfigDirectory.DropWhenBound(captain);
        }

        #endregion
    }
}
