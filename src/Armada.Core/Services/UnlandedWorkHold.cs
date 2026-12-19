namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Keeps finished work that a person stopped from landing (a cancelled merge, a pull request closed without merging).
    /// The mission becomes LandingFailed with kind OperatorAction: its branch stays, nothing lands it again by itself, and
    /// Retry landing or a cancelled mission is the answer.
    /// Thread safety: safe to call from any thread.
    /// </summary>
    public sealed class UnlandedWorkHold
    {
        private const string _Header = "[UnlandedWorkHold] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public UnlandedWorkHold(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// The reason of a mission whose merge was cancelled.
        /// </summary>
        /// <param name="entry">The cancelled entry.</param>
        /// <returns>The reason.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        public static string MergeCancelled(MergeEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);
            return "The merge was cancelled (entry " + entry.Id + "). The work waits on branch " + entry.BranchName + ": retry the landing, or cancel the mission.";
        }

        /// <summary>
        /// The reason of a mission whose pull request was closed.
        /// </summary>
        /// <param name="url">Address of the pull request.</param>
        /// <returns>The reason.</returns>
        public static string PullRequestClosed(string? url)
        {
            return "Pull request " + url + " was closed without merging. Reopen it and retry the landing, retry the landing to open a new one, or cancel the mission.";
        }

        /// <summary>
        /// Hold the work of a mission for a person.
        /// </summary>
        /// <param name="transitions">Checked transitions.</param>
        /// <param name="mission">The mission; written when it is held.</param>
        /// <param name="from">Status it has to be in.</param>
        /// <param name="reason">Why it waits and what to do.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the mission moved on.</returns>
        /// <exception cref="ArgumentNullException">transitions or mission is null.</exception>
        public async Task<bool> HoldAsync(MissionTransitions transitions, Mission mission, MissionStatusEnum from, string reason, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(transitions);
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.Status != from) return false;
            MissionTransitionRequest request = new MissionTransitionRequest { To = MissionStatusEnum.LandingFailed, ExpectedLastUpdateUtc = mission.LastUpdateUtc };
            request.AllowedFrom.Add(from);
            mission.FailureKind = MissionFailureKindEnum.OperatorAction;
            mission.FailureReason = reason;
            if (!await transitions.TryTransitionAsync(mission, request, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "mission " + mission.Id + " holds its work: " + reason);
            await _Database.Events.CreateAsync(new ArmadaEvent("mission.landing_failed", "Landing stopped: " + mission.Title + " (" + reason + ")")
            {
                TenantId = mission.TenantId, UserId = mission.UserId, EntityType = "mission", EntityId = mission.Id, CaptainId = mission.CaptainId,
                MissionId = mission.Id, VesselId = mission.VesselId, VoyageId = mission.VoyageId
            }, token).ConfigureAwait(false);
            return true;
        }
    }
}
