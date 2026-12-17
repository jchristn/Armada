namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Chooses and applies a tier-up to a stronger captain after a failed attempt.
    /// </summary>
    internal sealed class MissionTierUpService
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly IRepositoryInspector? _Git;
        private readonly string _Header;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;

        private static readonly BlackBoxRedactor _TierUpRedactor = new BlackBoxRedactor();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionTierUpService(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Git = context.Git;
            _Header = context.Header;
            _Logging = context.Logging;
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal async Task<TierUpChoice?> ChooseTierUpAsync(Mission mission, string? failedCaptainId, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            // Planning and review stages are not tiered up; only stages that do the work.
            if (DutyCatalog.For(DutyResolver.Of(mission)).ReviewsOrPlans)
                return null;
            if (mission.TierUpCount >= _Settings.MaxTierUps) return null;
            // A strict assignment fixes the captain on purpose (tests that control model identity), so it fails rather
            // than finishing on a different model. Strict missions therefore never count toward G12.
            if (await _Context.MissionCaptainRouter.HasStrictCaptainOverrideAsync(mission, token).ConfigureAwait(false)) return null;
            IReadOnlyList<Mission> voyageMissions = String.IsNullOrEmpty(mission.VoyageId)
                ? new List<Mission>()
                : await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false);
            return await CaptainTierUpSelector.ChooseAsync(_Database, mission, failedCaptainId, voyageMissions, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        internal async Task<bool> ApplyTierUpAsync(Mission mission, Captain failedCaptain, TierUpChoice choice, TierUpMemory memory, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (failedCaptain == null) throw new ArgumentNullException(nameof(failedCaptain));
            if (choice == null) throw new ArgumentNullException(nameof(choice));
            if (memory == null) throw new ArgumentNullException(nameof(memory));
            MissionStatusEnum observedStatus = mission.Status;
            DateTime tierUpVersion = mission.LastUpdateUtc;

            // RS-5.7: the tiered-up captain starts from what the previous attempt left, not only from the branch.
            await RecallPreviousAttemptAsync(mission, failedCaptain, memory, token).ConfigureAwait(false);
            MissionNotes.Set(mission, MissionNoteKindEnum.TierUp, TierUpMemoryRenderer.Render(memory, choice.Captain.Name));
            mission.TierUpCount++;
            mission.TieredUpFromCaptainId = failedCaptain.Id;
            mission.TieredUpFromModel = failedCaptain.Model;
            // ML-5.10: the previous login is recorded with the captain; tier-up pins its choice on top of any target.
            mission.TieredUpFromLoginId = failedCaptain.LoginId;
            mission.RequestedCaptainId = choice.Captain.Id;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.AgentOutput = null;
            mission.DiffSnapshot = null;
            MissionTransitionRequest transition = new MissionTransitionRequest { To = MissionStatusEnum.Pending, ExpectedLastUpdateUtc = tierUpVersion };
            transition.AllowedFrom.Add(observedStatus);
            if (!await _Service.Transitions.TryTransitionAsync(mission, transition, token).ConfigureAwait(false)) return false;
            _Logging.Warn(_Header + "mission " + mission.Id + ": " + failedCaptain.Name + " could not finish (" + memory.Reason + "); tiering up to "
                + choice.Captain.Name + " (" + choice.Describe() + ", hop " + mission.TierUpCount + " of " + _Settings.MaxTierUps + ")"
                + (memory.HintRuleId != null ? "; hint " + memory.HintRuleId : ""));
            return true;
        }

        #endregion

        #region Private-Methods

        private async Task RecallPreviousAttemptAsync(Mission mission, Captain failedCaptain, TierUpMemory memory, CancellationToken token)
        {
            memory.FromCaptainName = failedCaptain.Name;
            memory.FromModel = String.IsNullOrWhiteSpace(failedCaptain.Model) ? null : failedCaptain.Model;
            if (!memory.FailureKind.HasValue && memory.RuntimeFailureKind.HasValue)
                memory.FailureKind = FailureKindMapper.FromRuntimeExit(memory.RuntimeFailureKind.Value, memory.ExitCode);

            string? output = String.IsNullOrEmpty(mission.AgentOutput) ? _Service.OnPeekMissionOutput?.Invoke(mission.Id) : mission.AgentOutput;
            if (!String.IsNullOrWhiteSpace(output))
                memory.OutputTail = _TierUpRedactor.Redact(BlackBoxLimits.Tail(output!.TrimEnd(), TierUpMemoryRenderer.MaxOutputTailChars));

            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            if (dock != null) memory.ChangedFiles = await TryReadChangedFilesAsync(dock, _Context.MissionScopeGuard.TryReadDockStartCommit(dock, mission), token).ConfigureAwait(false);

            TierUpMemoryRenderer.ApplyHint(memory);
        }

        // The non-scratch files changed in the dock since startCommit, or null when Git could not answer.
        private async Task<List<string>?> TryReadChangedFilesAsync(Dock dock, string? startCommit, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(dock.WorktreePath) || String.IsNullOrWhiteSpace(startCommit)) return null;
            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IRepositoryInspector? git = harborHost != null ? harborHost.Git : _Git;
            if (git == null) return null;
            try
            {
                IReadOnlyList<string> changed = await git.GetChangedFilesSinceAsync(dock.WorktreePath!, startCommit!, token).ConfigureAwait(false);
                return changed.Where(path => !ScratchFileMatcher.IsScratchFile(path)).Take(TierUpMemory.MaxChangedFiles).ToList();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not read the files changed in dock " + dock.Id + " before tiering up: " + ex.Message);
                return null;
            }
        }

        #endregion
    }
}
