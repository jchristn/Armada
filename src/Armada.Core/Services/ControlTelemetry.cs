namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Gauges of what is open now, on the Armada meter (AG-2.43): <c>armada.attention.open</c>,
    /// <c>armada.guards.frozen_lineages</c>, <c>armada.freezes.active</c>, <c>armada.lineages.open</c> and
    /// <c>armada.lineages.frozen_longest</c>, the age of the oldest freeze on a lineage, which the alert rule reads. The health check
    /// refreshes them at most once per <see cref="OrganizationTelemetry.RefreshInterval"/>, and a scrape never reads the
    /// database. Every label value is reported, zeros included, so nothing keeps an old value. Thread safe.
    /// </summary>
    public sealed class ControlTelemetry
    {
        #region Private-Members

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static volatile ControlCensus? _Census;
        private static readonly ObservableGauge<long> _Attention = _Meter.CreateObservableGauge<long>("armada.attention.open", ObserveAttention, null, "Items that wait for a person, by kind");
        private static readonly ObservableGauge<long> _Frozen = _Meter.CreateObservableGauge<long>("armada.guards.frozen_lineages", ObserveFrozen, null, "Lineages a guard froze and nobody released");
        private static readonly ObservableGauge<long> _Freezes = _Meter.CreateObservableGauge<long>("armada.freezes.active", ObserveFreezes, null, "Freezes in force, by scope and origin");
        private static readonly ObservableGauge<long> _A2ATasks = _Meter.CreateObservableGauge<long>("armada.a2a.tasks.active", ObserveTasks, null, "Tasks of peers and of remote employees that have not ended, by direction and state");
        private static readonly ObservableGauge<long> _Lineages = _Meter.CreateObservableGauge<long>("armada.lineages.open", ObserveLineages, null, "Lineages that are not closed, by root");
        private static readonly ObservableGauge<double> _FrozenLongest = _Meter.CreateObservableGauge<double>("armada.lineages.frozen_longest", ObserveFrozenLongest, "s", "How long the oldest freeze on a lineage has held, or 0 when none does");

        private readonly DatabaseDriver _Database;
        private readonly SemaphoreSlim _Gate = new SemaphoreSlim(1, 1);
        private DateTime? _RefreshedUtc = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public ControlTelemetry(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count what is open and publish it, unless the last count is younger than the interval.
        /// </summary>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the database was read.</returns>
        public async Task<bool> RefreshAsync(DateTime nowUtc, CancellationToken token = default)
        {
            HeldSpans.CloseOlderThan(nowUtc);
            await _Gate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_RefreshedUtc.HasValue && nowUtc >= _RefreshedUtc.Value && nowUtc - _RefreshedUtc.Value < OrganizationTelemetry.RefreshInterval) return false;
                _Census = await ReadAsync(nowUtc, token).ConfigureAwait(false);
                _RefreshedUtc = nowUtc;
                return true;
            }
            finally
            {
                _Gate.Release();
            }
        }

        #endregion

        #region Private-Methods

        private async Task<ControlCensus> ReadAsync(DateTime nowUtc, CancellationToken token)
        {
            ControlCensus census = new ControlCensus { Freezes = await _Database.Freezes.EnumerateActiveAsync(null, token).ConfigureAwait(false) };
            census.Waiting[AttentionItemKindEnum.Proposal] = (await _Database.Proposals.EnumeratePendingBeforeAsync(nowUtc, token).ConfigureAwait(false)).Count;
            census.Waiting[AttentionItemKindEnum.CliPermission] = (await _Database.CliPermissionRequests.EnumeratePageAsync(new CliPermissionRequestQuery { Status = CliPermissionRequestStatusEnum.Pending, MaxResults = 1 }, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.MissionReview] = (await _Database.Missions.CountByStatusAsync(token).ConfigureAwait(false)).GetValueOrDefault(MissionStatusEnum.Review);
            census.Waiting[AttentionItemKindEnum.Deployment] = (await _Database.Deployments.EnumerateAsync(new DeploymentQuery { Status = DeploymentStatusEnum.PendingApproval, MaxResults = 1 }, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.ModelAlert] = (await _Database.ModelAlerts.EnumerateOpenAsync(null, token).ConfigureAwait(false)).Count;
            census.Waiting[AttentionItemKindEnum.StandingOrder] = (await _Database.StandingOrders.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, new ScopedEnumerationFilter(), new StandingOrderCriteria { HeldOnly = true }, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.Escalation] = (await _Database.Escalations.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, new ScopedEnumerationFilter(), new EscalationCriteria { State = EscalationStateEnum.Open, Level = EscalationLevelEnum.Person }, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.Dispute] = (await _Database.Disputes.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, new ScopedEnumerationFilter(), new DisputeCriteria { State = DisputeStateEnum.Open, Level = EscalationLevelEnum.Person }, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.ReleaseApproval] = (await _Database.ReleaseApprovals.EnumerateAsync(new EnumerationQuery { MaxResults = 1 }, null, ReleaseApprovalStateEnum.Open, null, token).ConfigureAwait(false)).TotalRecords;
            census.Waiting[AttentionItemKindEnum.OrgAlert] = (await _Database.OrgAlerts.EnumerateOpenAsync(null, token).ConfigureAwait(false)).Count;
            foreach (AgentTask task in await _Database.AgentTasks.EnumerateUnfinishedAsync(5000, token).ConfigureAwait(false))
            {
                if (task.CallerKind == AgentTaskCallerKindEnum.Peer) census.InboundTasks[task.State] = census.InboundTasks.GetValueOrDefault(task.State) + 1;
                if (task.EmployeeId != null && await _Database.RemoteAgents.ReadAsync(task.EmployeeId, token).ConfigureAwait(false) != null) census.OutboundTasks[task.State] = census.OutboundTasks.GetValueOrDefault(task.State) + 1;
            }

            foreach (LineageRootKindEnum root in Enum.GetValues<LineageRootKindEnum>())
            {
                long open = 0;
                foreach (LineageStateEnum state in new[] { LineageStateEnum.Open, LineageStateEnum.Frozen })
                    open += (await _Database.Lineages.EnumeratePageAsync(new EnumerationQuery { MaxResults = 1 }, new ScopedEnumerationFilter(), new LineageCriteria { State = state, RootKind = root }, token).ConfigureAwait(false)).TotalRecords;
                census.Lineages[root] = open;
            }

            return census;
        }

        private static IEnumerable<Measurement<long>> ObserveAttention()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            foreach (KeyValuePair<AttentionItemKindEnum, long> waiting in census.Waiting)
                yield return new Measurement<long>(waiting.Value, new KeyValuePair<string, object?>("kind", DecisionTelemetry.KindOf(waiting.Key)));
        }

        private static IEnumerable<Measurement<long>> ObserveFrozen()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            yield return new Measurement<long>(census.Freezes.Where(f => f.PlacedBy == FreezePlacerEnum.Guard && f.Scope == FreezeScopeEnum.Lineage).Select(f => f.ScopeId).Distinct(StringComparer.Ordinal).Count());
        }

        // Measured at the scrape from the freezes last read, so the age grows between reads of the database.
        private static IEnumerable<Measurement<double>> ObserveFrozenLongest()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            DateTime? oldest = census.Freezes.Where(f => f.Scope == FreezeScopeEnum.Lineage).Select(f => (DateTime?)f.CreatedUtc).Min();
            yield return new Measurement<double>(oldest.HasValue ? Math.Max(0, (DateTime.UtcNow - oldest.Value).TotalSeconds) : 0);
        }

        private static IEnumerable<Measurement<long>> ObserveFreezes()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            foreach (FreezeScopeEnum scope in Enum.GetValues<FreezeScopeEnum>())
                foreach (FreezePlacerEnum origin in Enum.GetValues<FreezePlacerEnum>())
                    yield return new Measurement<long>(census.Freezes.Count(f => f.Scope == scope && f.PlacedBy == origin),
                        new KeyValuePair<string, object?>("scope", TelemetryLabel.Of<FreezeScopeEnum>(scope)),
                        new KeyValuePair<string, object?>("origin", TelemetryLabel.Of<FreezePlacerEnum>(origin)));
        }

        private static IEnumerable<Measurement<long>> ObserveTasks()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            foreach (AgentTaskStateEnum state in Enum.GetValues<AgentTaskStateEnum>().Where(s => !AgentTaskStates.IsFinal(s)))
            {
                KeyValuePair<string, object?> label = new KeyValuePair<string, object?>("state", TelemetryLabel.Of<AgentTaskStateEnum>(state));
                yield return new Measurement<long>(census.InboundTasks.GetValueOrDefault(state), new KeyValuePair<string, object?>("direction", Peers.PeerTelemetry.Inbound), label);
                yield return new Measurement<long>(census.OutboundTasks.GetValueOrDefault(state), new KeyValuePair<string, object?>("direction", Peers.PeerTelemetry.Outbound), label);
            }
        }

        private static IEnumerable<Measurement<long>> ObserveLineages()
        {
            ControlCensus? census = _Census;
            if (census == null) yield break;
            foreach (KeyValuePair<LineageRootKindEnum, long> lineages in census.Lineages)
                yield return new Measurement<long>(lineages.Value, new KeyValuePair<string, object?>("root", TelemetryLabel.Of<LineageRootKindEnum>(lineages.Key)));
        }

        #endregion
    }
}
