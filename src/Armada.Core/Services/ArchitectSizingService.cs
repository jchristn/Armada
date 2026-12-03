namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Sizes an Architect's plan (R17-5.1 to R17-5.4): runs the size probe once per Architect mission before it plans,
    /// resolves the slice cap from the voyage (its pipeline's MaxArchitectSlices) or the probe's size class, and measures
    /// the plan against the cap: the first over-cap plan goes back once through output repair, a second is accepted with
    /// a <c>voyage.plan_over_cap</c> warning event. No model call.
    /// </summary>
    internal sealed class ArchitectSizingService
    {
        #region Internal-Members

        internal const string PlanOverCapEvent = "voyage.plan_over_cap";

        internal const int RecentMissionWindow = 25;

        #endregion

        #region Private-Members

        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly string _Header;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        internal ArchitectSizingService(MissionServiceContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Header = context.Header;
            _Logging = context.Logging;
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The Architect's size probe: the stored one, or a new one measured in its dock and stored. Null when the probe
        /// could not run; the Architect then plans without a cap, as in 1.6.0.
        /// </summary>
        internal async Task<SizeProbeResult?> EnsureProbeAsync(Mission architect, DockHost? host, string worktreePath, CancellationToken token)
        {
            if (architect == null) throw new ArgumentNullException(nameof(architect));
            if (!PersonaCatalog.Matches(architect.Persona, PersonaCatalog.Architect)) return null;
            SizeProbeResult? stored = await _Database.Missions.ReadSizeProbeAsync(architect.Id, token).ConfigureAwait(false);
            if (stored != null) return stored;

            SizeProbeResult probe;
            try
            {
                probe = await new SizeProbe(host != null ? host.Commands : _Context.LocalCommands).MeasureAsync(worktreePath, architect.Description, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "size probe for architect mission " + architect.Id + " did not run: " + ex.Message);
                return null;
            }

            await AddRecentDiffsAsync(architect, probe, token).ConfigureAwait(false);
            probe.MissionId = architect.Id;
            probe.SizeClass = SizeProbeClassifier.Classify(probe.NamedFiles, probe.NewFiles, probe.CoveredLines, probe.RecentDiffLines, probe.RecentDiffSamples);
            probe.RecommendedCap = SizeProbeClassifier.RecommendedCap(probe.SizeClass, _Settings);
            int? pipelineCap = null;
            if (!String.IsNullOrEmpty(architect.VoyageId))
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(architect.VoyageId!, token).ConfigureAwait(false);
                pipelineCap = voyage?.MaxArchitectSlices;
            }
            probe.SliceCap = SizeProbeClassifier.ResolveCap(pipelineCap, probe.RecommendedCap, out SliceCapSourceEnum source);
            probe.CapSource = source;
            probe.CreatedUtc = DateTime.UtcNow;
            await _Database.Missions.WriteSizeProbeAsync(probe, token).ConfigureAwait(false);
            _Logging.Info(_Header + "size probe for architect mission " + architect.Id + ": " + probe.SizeClass + ", cap "
                + (probe.SliceCap.HasValue ? probe.SliceCap.Value.ToString() : "unlimited") + " (" + probe.CapSource + "), "
                + probe.NamedFiles + " named file(s), " + probe.NewFiles + " new, " + probe.CoveredLines + " lines, "
                + probe.RepositoryFiles + " tracked, " + probe.ProbeMs + " ms");
            return probe;
        }

        /// <summary>
        /// Measure a plan against the Architect's cap. A first over-cap plan is marked as bounced (stored) and returned as
        /// <see cref="SliceCapDecisionEnum.Bounce"/>; a later one is <see cref="SliceCapDecisionEnum.AcceptOverCap"/>.
        /// </summary>
        internal async Task<SliceCapVerdict> CheckPlanAsync(Mission architect, int sliceCount, CancellationToken token)
        {
            if (architect == null) throw new ArgumentNullException(nameof(architect));
            SliceCapVerdict verdict = new SliceCapVerdict { SliceCount = sliceCount };
            SizeProbeResult? probe = await _Database.Missions.ReadSizeProbeAsync(architect.Id, token).ConfigureAwait(false);
            verdict.Probe = probe;
            if (probe == null || !probe.SliceCap.HasValue || sliceCount <= probe.SliceCap.Value) return verdict;

            verdict.Reason = OverCapReason(sliceCount, probe);
            if (probe.CapBounces == 0)
            {
                probe.CapBounces = 1;
                await _Database.Missions.WriteSizeProbeAsync(probe, token).ConfigureAwait(false);
                verdict.Decision = SliceCapDecisionEnum.Bounce;
            }
            else
            {
                verdict.Decision = SliceCapDecisionEnum.AcceptOverCap;
            }
            return verdict;
        }

        /// <summary>
        /// Record that an over-cap plan was accepted: a <c>voyage.plan_over_cap</c> warning event on the voyage.
        /// </summary>
        internal async Task RecordOverCapAcceptedAsync(Mission architect, SliceCapVerdict verdict, CancellationToken token)
        {
            if (architect == null) throw new ArgumentNullException(nameof(architect));
            if (verdict?.Probe == null || !verdict.Probe.SliceCap.HasValue) return;
            PlanOverCapEventPayload payload = new PlanOverCapEventPayload
            {
                SliceCount = verdict.SliceCount,
                SliceCap = verdict.Probe.SliceCap.Value,
                CapSource = verdict.Probe.CapSource,
                SizeClass = verdict.Probe.SizeClass,
                Bounces = verdict.Probe.CapBounces
            };
            _Logging.Warn(_Header + "architect mission " + architect.Id + " planned " + verdict.SliceCount + " slices over its cap of "
                + verdict.Probe.SliceCap.Value + "; accepted with a warning");
            try
            {
                ArmadaEvent evt = new ArmadaEvent(PlanOverCapEvent, "Plan accepted over its slice cap (" + verdict.SliceCount + " of " + verdict.Probe.SliceCap.Value + "): " + architect.Title);
                evt.TenantId = architect.TenantId;
                evt.UserId = architect.UserId;
                evt.EntityType = "voyage";
                evt.EntityId = architect.VoyageId;
                evt.CaptainId = architect.CaptainId;
                evt.MissionId = architect.Id;
                evt.VesselId = architect.VesselId;
                evt.VoyageId = architect.VoyageId;
                evt.Payload = JsonSerializer.Serialize(payload);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record " + PlanOverCapEvent + " for mission " + architect.Id + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Why a plan is over its cap, in the words the repair note and the event use.
        /// </summary>
        internal static string OverCapReason(int sliceCount, SizeProbeResult probe)
        {
            if (probe == null) throw new ArgumentNullException(nameof(probe));
            int cap = probe.SliceCap ?? sliceCount;
            StringBuilder text = new StringBuilder();
            text.Append("the plan has ").Append(sliceCount).Append(" slices but its slice cap is ").Append(cap)
                .Append(probe.CapSource == SliceCapSourceEnum.Pipeline ? " (set by the pipeline)" : " (the size probe classed the request " + probe.SizeClass + ")")
                .Append(". Plan at most ").Append(cap).Append(cap == 1 ? " slice" : " slices")
                .Append(": merge slices that change the same module or that one Worker can make and test together; the integration slice counts toward the cap");
            return text.ToString();
        }

        #endregion

        #region Private-Methods

        private async Task AddRecentDiffsAsync(Mission architect, SizeProbeResult probe, CancellationToken token)
        {
            if (String.IsNullOrEmpty(architect.VesselId)) return;
            try
            {
                EnumerationQuery query = new EnumerationQuery
                {
                    VesselId = architect.VesselId,
                    Status = MissionStatusEnum.Complete.ToString(),
                    PageSize = RecentMissionWindow
                };
                EnumerationResult<Mission> recent = await _Database.Missions.EnumerateAsync(query, token).ConfigureAwait(false);
                List<int> sizes = recent.Objects
                    .Where(m => PersonaCatalog.Matches(m.Persona, PersonaCatalog.Worker) && !String.IsNullOrEmpty(m.DiffSnapshot))
                    .Select(m => SizeProbe.CountChangedLines(m.DiffSnapshot))
                    .Where(n => n > 0)
                    .OrderBy(n => n)
                    .ToList();
                probe.RecentDiffSamples = sizes.Count;
                probe.RecentDiffLines = sizes.Count == 0 ? null : sizes[sizes.Count / 2];
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "size probe could not read recent missions on vessel " + architect.VesselId + ": " + ex.Message);
            }
        }

        #endregion
    }
}
