namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The part of a dispatch pass that admits turns. Runs before the missions of the same pass, because a person waits
    /// for a turn, and reads the same capacity model under the same lock, so a turn and a mission never share a last slot.
    /// </summary>
    internal sealed class TurnAdmissionPass
    {
        #region Private-Members

        private readonly string _Header = "[TurnAdmissionPass] ";
        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly TenantAdmission _Tenants;

        #endregion

        #region Constructors-and-Factories

        internal TurnAdmissionPass(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Logging = context.Logging;
            _Tenants = new TenantAdmission(context.Database);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Admit every waiting turn that fits, oldest first, and record a typed reason on the others.
        /// </summary>
        /// <param name="turns">The waiting turns.</param>
        /// <param name="memoryHold">Why the host has too little memory for another process, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task AdmitAsync(TurnDispatcher turns, string? memoryHold, CancellationToken token)
        {
            if (turns == null) throw new ArgumentNullException(nameof(turns));
            foreach (TurnWaiter waiter in turns.Waiting())
            {
                await turns.Admission.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    await AdmitOneAsync(turns, waiter, memoryHold, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    // One turn that throws is looked at again in the next pass; it must not hold up the others.
                    _Logging.Warn(_Header + "could not admit turn " + waiter.Turn.Id + ": " + ex.ToString());
                }
                finally
                {
                    turns.Admission.Release();
                }
            }
        }

        #endregion

        #region Private-Methods

        private async Task AdmitOneAsync(TurnDispatcher turns, TurnWaiter waiter, string? memoryHold, CancellationToken token)
        {
            Turn turn = waiter.Turn;
            List<Captain> candidates = await ExecutiveCaptainRouter.ReadCandidatesAsync(_Database, _Context.Settings, turn, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(turn.CaptainId))
            {
                if (candidates.Count == 0)
                {
                    waiter.Complete(TurnAdmission.Refuse("The conversation's captain no longer exists."));
                    return;
                }

                if (!CaptainThreadMcpPlanner.SupportsApprovalGating(candidates[0].Runtime))
                {
                    waiter.Complete(TurnAdmission.Refuse(ExecutiveCaptainReader.CannotHoldApprovalMessage(candidates[0])));
                    return;
                }

                if (!candidates[0].Active)
                {
                    waiter.Complete(TurnAdmission.Refuse("Captain " + candidates[0].Id + " is inactive. Enable Active before starting new work."));
                    return;
                }
            }

            MissionAssignmentBlocker? blocker = null;
            FreezeHold? hold = await turns.Freezes.FindHoldAsync(turn.TenantId, turn.EmployeeId, turn.LineageId, token).ConfigureAwait(false);
            if (hold != null) blocker = Wait(MissionAssignmentBlockerReasonEnum.Frozen, "Frozen: " + (String.IsNullOrWhiteSpace(hold.Reason) ? "a freeze holds this employee." : hold.Reason));
            else if (memoryHold != null) blocker = Wait(MissionAssignmentBlockerReasonEnum.AwaitingDispatch, "Waiting for memory on the Armada host: " + memoryHold);
            else if (candidates.Count == 0) blocker = Wait(MissionAssignmentBlockerReasonEnum.NoEligibleCaptain, "Nobody can answer: no captain may take this turn. An administrator can change that. A captain must be active, belong to the person who asked or to the employee's owner (or to nobody), and fit the employee's captain routing.");
            else if (!String.IsNullOrEmpty(turn.InboxItemId) && await _Database.Turns.IsOverWakeLimitAsync(turn.Id, _Context.Settings.Wakes.MaxConcurrent, token).ConfigureAwait(false))
                blocker = Wait(MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit, "Waiting for another wake to end: " + _Context.Settings.Wakes.MaxConcurrent + " may run at once (Wakes.MaxConcurrent).");
            if (blocker == null)
            {
                foreach (Captain candidate in candidates)
                {
                    MissionAssignmentBlocker? busy = await TryCaptainAsync(turns, turn, candidate, token).ConfigureAwait(false);
                    if (busy == null)
                    {
                        turn.CaptainId = candidate.Id;
                        turn.State = TurnStateEnum.Running;
                        turn.WaitReason = null;
                        turn.WaitDetail = null;
                        await LineageTrace.EnsureAsync(_Database, turn.LineageId, token).ConfigureAwait(false);
                        TurnTelemetry.Started(turn);
                        waiter.Complete(TurnAdmission.Admit());
                        return;
                    }

                    // The captain that is asked first is the one the turn is said to wait for.
                    blocker ??= busy;
                }
            }

            // Frozen, memory and limits of the tenant hold a turn whatever captains there are.
            if (blocker!.Reason != MissionAssignmentBlockerReasonEnum.Frozen && blocker.Reason != MissionAssignmentBlockerReasonEnum.AwaitingDispatch && blocker.Reason != MissionAssignmentBlockerReasonEnum.TenantConcurrencyLimit
                && await IsLimitedByServerSettingAsync(turn, token).ConfigureAwait(false))
                blocker.Summary += " The server setting \"" + ExecutiveCaptainRouter.ServerSettingName + "\" limits the choice to the captains it lists.";
            if (turn.WaitReason == blocker.Reason && String.Equals(turn.WaitDetail, blocker.Summary, StringComparison.Ordinal)) return;
            turn.WaitReason = blocker.Reason;
            turn.WaitDetail = blocker.Summary;
            await _Database.Turns.SetWaitAsync(turn.Id, blocker.Reason, blocker.Summary, token).ConfigureAwait(false);
            _Logging.Debug(_Header + "turn " + turn.Id + " waits: " + blocker.Reason + ": " + blocker.Summary);
        }

        private async Task<bool> IsLimitedByServerSettingAsync(Turn turn, CancellationToken token)
        {
            // Without a list no employee is read, as before there was a setting.
            if (!String.IsNullOrEmpty(turn.CaptainId) || !ExecutiveCaptainRouter.IsLimitedByServerSetting(null, _Context.Settings)) return false;
            Employee? employee = String.IsNullOrEmpty(turn.EmployeeId) ? null : await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false);
            return ExecutiveCaptainRouter.IsLimitedByServerSetting(employee, _Context.Settings);
        }

        // Null when the turn now runs on the captain, else why it does not.
        private async Task<MissionAssignmentBlocker?> TryCaptainAsync(TurnDispatcher turns, Turn turn, Captain captain, CancellationToken token)
        {
            string? hostWait = turns.Placement == null ? null : await turns.Placement.FindHostWaitAsync(turn, captain, token).ConfigureAwait(false);
            if (hostWait != null) return Wait(MissionAssignmentBlockerReasonEnum.PlacementWaiting, hostWait);
            await _Context.CapacityLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                _Context.MissionDispatchPass.PassRevalidateUnderLock();
                MissionAssignmentBlocker? blocker = await FindBlockerAsync(turn, captain.Id, token).ConfigureAwait(false);
                if (blocker != null) return blocker;
                bool admitted = await _Database.Turns.TryClaimAsync(turn.Id, captain.Id, _Context.Settings.Concurrency.MaxCaptainConcurrency, _Context.Settings.Wakes.MaxConcurrent, token).ConfigureAwait(false);
                _Context.MissionDispatchPass.NoteClaimAttempt();
                _Context.MissionDispatchPass.PassStateChanged();
                return admitted ? null : Wait(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit, "Waiting for " + captain.Name + ": its last slot was just taken.");
            }
            finally
            {
                _Context.CapacityLock.Release();
            }
        }

        // Every limit a mission on this captain is held to. Call with the capacity lock held.
        private async Task<MissionAssignmentBlocker?> FindBlockerAsync(Turn turn, string captainId, CancellationToken token)
        {
            List<Captain> captains = await _Context.MissionDispatchPass.PassCaptainsAsync(token).ConfigureAwait(false);
            Captain? captain = captains.Find(c => c.Id == captainId);
            if (captain == null) return Wait(MissionAssignmentBlockerReasonEnum.NoIdleCaptain, "Waiting for the conversation's captain.");
            if (!captain.Active) return Wait(MissionAssignmentBlockerReasonEnum.NoIdleCaptain, "Waiting for " + captain.Name + ", which was just turned off.");

            MissionAssignmentBlocker? tenant = await _Tenants.EvaluateAsync(turn.TenantId, captains, token).ConfigureAwait(false);
            if (tenant != null) return tenant;

            if (captain.QuarantineUntilUtc.HasValue && captain.QuarantineUntilUtc.Value > DateTime.UtcNow)
                return Wait(UsageQuotaHold.IsQuotaOwned(captain.QuarantineReason) ? MissionAssignmentBlockerReasonEnum.AllowanceExhausted : MissionAssignmentBlockerReasonEnum.NoIdleCaptain, "Waiting for " + captain.Name + ", which is quarantined" + (String.IsNullOrEmpty(captain.QuarantineReason) ? "." : ": " + captain.QuarantineReason));
            if (captain.CurrentSessionId != null)
                return Wait(MissionAssignmentBlockerReasonEnum.NoIdleCaptain, "Waiting for " + captain.Name + ", which is in a " + captain.State.ToString().ToLowerInvariant() + " session.");

            int limit = ConcurrencyClamp.CaptainLimit(captain.MaxConcurrency, _Context.Settings.Concurrency.MaxCaptainConcurrency);
            int busy = captain.ActiveMissionCount + captain.ActiveTurnCount;
            if (busy >= limit)
                return Wait(MissionAssignmentBlockerReasonEnum.CaptainConcurrencyLimit, "Waiting for " + captain.Name + ", which runs " + busy + " of " + limit + " at once.");

            if (!String.IsNullOrEmpty(captain.LoginId))
            {
                Dictionary<string, RuntimeLoginRoutingFact> facts = await _Context.RuntimeLoginFacts.ReadAsync(turn.TenantId, new[] { captain.LoginId! }, token).ConfigureAwait(false);
                if (facts.TryGetValue(captain.LoginId!, out RuntimeLoginRoutingFact? login))
                {
                    MissionAssignmentBlocker? held = LoginBlocker(login);
                    if (held != null) return held;
                }
            }

            return await _Context.MissionDispatchPass.CapacityBlockerUnderLockAsync(captain, token).ConfigureAwait(false);
        }

        private static MissionAssignmentBlocker? LoginBlocker(RuntimeLoginRoutingFact login)
        {
            string? reason = login.BlockingReason(DateTime.UtcNow);
            if (reason == null) return null;
            if (reason == UsageSelectionReasonCodes.LoginConcurrencyLimit) return MissionAdmissionPipeline.LoginConcurrencyBlocker(new List<RuntimeLoginRoutingFact> { login }, new List<string>());
            string summary = "Waiting: " + MissionCaptainRouter.LoginBlockSummary(reason, login) + ".";
            if (reason == UsageSelectionReasonCodes.LoginCooldown) return Wait(MissionAssignmentBlockerReasonEnum.AllowanceExhausted, summary);
            if (reason == UsageSelectionReasonCodes.LoginInactive) return Wait(MissionAssignmentBlockerReasonEnum.LoginInactive, summary);
            if (reason == UsageSelectionReasonCodes.HarborLacksRuntimeLogins) return Wait(MissionAssignmentBlockerReasonEnum.HarborLacksRuntimeLogins, summary);
            return Wait(MissionAssignmentBlockerReasonEnum.LoginSignedOut, summary);
        }

        private static MissionAssignmentBlocker Wait(MissionAssignmentBlockerReasonEnum reason, string summary)
        {
            return new MissionAssignmentBlocker { Reason = reason, Summary = summary };
        }

        #endregion
    }
}
