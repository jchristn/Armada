namespace Armada.Core.Services
{
    using System.Collections.Concurrent;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Black box capture of mission failures and provisioning failures.
    /// </summary>
    internal sealed class MissionFailureCapture
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly IDockService _Docks;

        private readonly ConcurrentDictionary<string, string> _ProvisionFailureCaptures = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, int> _ProvisionFailureStreaks = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionFailureCapture(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            if (context == null) throw new ArgumentNullException(nameof(context));
            _Docks = context.Docks;
        }

        #endregion

        #region Internal-Methods

        // A provisioned dock ends the failure streak, so the next provision failure is captured again.
        internal void ForgetProvisionFailureCapture(string missionId)
        {
            _ProvisionFailureCaptures.TryRemove(missionId, out string? _);
            _ProvisionFailureStreaks.TryRemove(missionId, out int _);
        }

        internal Task<string?> RecordFailureAsync(
            Mission mission,
            MissionStatusEnum? statusBefore,
            BlackBoxStepEnum step,
            Dock? dock = null,
            Action<BlackBoxCaptureContext>? configure = null,
            CancellationToken token = default,
            [CallerMemberName] string callerMember = "",
            [CallerFilePath] string callerFile = "",
            [CallerLineNumber] int callerLine = 0)
        {
            return _Service.BlackBox.RecordMissionFailureAsync(mission, statusBefore, step, context =>
            {
                if (dock != null && context.Dock == null) context.Dock = dock;
                configure?.Invoke(context);
            }, token, callerMember, callerFile, callerLine);
        }

        // Count a provisioning failure: how many consecutive failures of this mission had this same cause, this one
        // included. Called before the rollback; the black box capture follows it (CaptureProvisionFailureAsync).
        internal ProvisionFailureRecord TrackProvisionFailure(Mission mission, string? harborId, Exception? exception, DockProvisionFailure? taken = null)
        {
            DockProvisionFailure? failure = taken ?? _Docks.TakeProvisionFailure(mission.Id);
            Exception? cause = exception ?? failure?.Exception;
            BlackBoxStepEnum step = failure?.Step ?? BlackBoxStepEnum.DockProvision;
            string signature = step + "|" + (harborId ?? "") + "|" + (cause?.GetType().Name ?? "") + "|" + (cause?.Message ?? "");
            string reason = "Dock provisioning failed" + (harborId != null ? " on Harbor " + harborId : "") + " at " + step
                + (cause != null ? ": " + cause.Message : ".");
            if (_ProvisionFailureCaptures.TryGetValue(mission.Id, out string? previous) && String.Equals(previous, signature, StringComparison.Ordinal))
            {
                int repeated = _ProvisionFailureStreaks.AddOrUpdate(mission.Id, 2, (key, count) => count + 1);
                return new ProvisionFailureRecord(repeated, reason, step, cause, failure);
            }

            _ProvisionFailureCaptures[mission.Id] = signature;
            _ProvisionFailureStreaks[mission.Id] = 1;
            if (_ProvisionFailureCaptures.Count > 10000)
            {
                _ProvisionFailureCaptures.Clear();
                _ProvisionFailureStreaks.Clear();
            }

            return new ProvisionFailureRecord(1, reason, step, cause, failure);
        }

        // Provisioning failures send the mission back to Pending and are retried: record one black box entry per mission
        // and distinct cause (the first of a streak), not one per retry. Called after the rollback to Pending.
        internal async Task CaptureProvisionFailureAsync(Mission mission, Captain captain, ProvisionFailureRecord record, CancellationToken token,
            [CallerMemberName] string callerMember = "",
            [CallerFilePath] string callerFile = "",
            [CallerLineNumber] int callerLine = 0)
        {
            if (record.ConsecutiveIdentical != 1) return;
            DockProvisionFailure? failure = record.Failure;
            await _Service.BlackBox.RecordMissionFailureAsync(mission, MissionStatusEnum.Assigned, record.Step, context =>
            {
                context.Captain = captain;
                BlackBoxSiteFacts.ApplyException(context, record.Cause);
                if (failure != null)
                {
                    context.GitFacts ??= new BlackBoxGitFacts();
                    context.GitFacts.CheckoutPath ??= failure.WorktreePath;
                    context.GitFacts.WorktreeExisted ??= failure.WorktreeExisted;
                }
                context.Reason = record.Reason;
                context.Note = "Non-terminal: the mission went back to Pending and is retried on the next dispatch cycle.";
            }, token, callerMember, callerFile, callerLine).ConfigureAwait(false);
        }

        #endregion
    }
}
