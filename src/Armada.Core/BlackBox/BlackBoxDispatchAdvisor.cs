namespace Armada.Core.BlackBox
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The black box dispatch advisor (prevention): before a mission is created it compares the mission's likely files
    /// with the vessel's active missions, hotspots and reservations (<see cref="MissionOverlapAnalyzer"/>) and lints its
    /// brief (<see cref="MissionBriefLinter"/>). When the vessel has SerializeOverlappingMissions and the mission has no
    /// dependency, the mission is chained after the strongest overlapping active mission. Thread-safe.
    /// </summary>
    public class BlackBoxDispatchAdvisor : IMissionDispatchAdvisor
    {
        #region Public-Members

        /// <summary>
        /// The overlap analyzer.
        /// </summary>
        public MissionOverlapAnalyzer Analyzer => _Analyzer;

        #endregion

        #region Private-Members

        private readonly string _Header = "[BlackBoxDispatchAdvisor] ";
        private readonly MissionOverlapAnalyzer _Analyzer;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="analyzer">Overlap analyzer.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BlackBoxDispatchAdvisor(MissionOverlapAnalyzer analyzer, LoggingModule logging)
        {
            _Analyzer = analyzer ?? throw new ArgumentNullException(nameof(analyzer));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, CancellationToken token = default)
        {
            return AdviseAsync(mission, vessel, Array.Empty<Mission>(), token);
        }

        /// <inheritdoc />
        public Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, IReadOnlyList<Mission> planned, CancellationToken token = default)
        {
            return AdviseAsync(mission, vessel, planned, new MissionDispatchBatch(), token);
        }

        /// <inheritdoc />
        public async Task<MissionDispatchAdvice?> AdviseAsync(Mission mission, Vessel vessel, IReadOnlyList<Mission> planned, MissionDispatchBatch batch, CancellationToken token = default)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (planned == null) throw new ArgumentNullException(nameof(planned));
            if (batch == null) throw new ArgumentNullException(nameof(batch));
            // One vessel read per voyage creation; each planned mission joins the context once (RS-10.4).
            if (!batch.Contexts.TryGetValue(vessel.Id, out VesselOverlapContext? context))
            {
                context = await _Analyzer.LoadAsync(vessel, null, token).ConfigureAwait(false);
                batch.Contexts[vessel.Id] = context;
            }
            foreach (Mission earlier in planned)
            {
                if (batch.AddedMissionIds.Add(vessel.Id + "\n" + earlier.Id)) MissionOverlapAnalyzer.AddPlannedMission(context, earlier);
            }
            MissionFileSet likely = MissionOverlapAnalyzer.LikelyFiles(mission, context.Tracked);
            MissionOverlapPreview preview = MissionOverlapAnalyzer.Compare(context, likely, mission.DependsOnMissionId, null);
            // A parent and a chosen starting branch are dependencies that the dispatch has set.
            BriefLintResult lint = MissionBriefLinter.Lint(mission.Title, mission.Description, mission.DependsOnMissionId ?? mission.ParentMissionId ?? mission.BaseBranchName, context.Tracked, mission.Mode);

            MissionDispatchAdvice advice = new MissionDispatchAdvice();
            advice.OverlapWarnings = preview.Warnings;
            advice.BriefLintWarnings = lint.Findings;
            // Evaluation work (the battery) isolates its tasks itself: one task per pack at a time on a fixture reset for
            // it. Chaining a task after the previous task's stage deadlocked it, because a fixture vessel never lands, so
            // that stage stays WorkProduced and the dependency never completes.
            // A dependency replaces the wait for the parent mission, so a mission with a parent is not chained: it would start
            // before its parent. It keeps the warning.
            if (vessel.SerializeOverlappingMissions && !mission.IsEvaluation && String.IsNullOrEmpty(mission.ParentMissionId) && String.IsNullOrWhiteSpace(mission.DependsOnMissionId) && preview.SuggestedDependsOnMissionId != null)
            {
                mission.DependsOnMissionId = preview.SuggestedDependsOnMissionId;
                advice.SerializedAfterMissionId = preview.SuggestedDependsOnMissionId;
                foreach (MissionOverlapWarning w in advice.OverlapWarnings.Where(w => w.OverlappingMissionId == preview.SuggestedDependsOnMissionId)) w.Serialized = true;
                _Logging.Info(_Header + "chained mission \"" + mission.Title + "\" on vessel " + vessel.Id + " after overlapping active mission " + preview.SuggestedDependsOnMissionId);
            }
            if (advice.OverlapWarnings.Count == 0 && advice.BriefLintWarnings.Count == 0 && advice.SerializedAfterMissionId == null) return null;
            return advice;
        }

        /// <inheritdoc />
        public async Task<string?> SuggestEarlierAsync(Mission mission, Vessel vessel, IReadOnlyCollection<string> excludedIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(excludedIds);
            if (!vessel.SerializeOverlappingMissions || mission.IsEvaluation || !String.IsNullOrEmpty(mission.ParentMissionId)) return null;
            VesselOverlapContext context = await _Analyzer.LoadAsync(vessel, mission.Id, token).ConfigureAwait(false);
            context.ActiveMissions.RemoveAll(a => excludedIds.Contains(a.Mission.Id) || a.Mission.CreatedUtc > mission.CreatedUtc
                || (a.Mission.CreatedUtc == mission.CreatedUtc && String.CompareOrdinal(a.Mission.Id, mission.Id) >= 0));
            return MissionOverlapAnalyzer.Compare(context, MissionOverlapAnalyzer.LikelyFiles(mission, context.Tracked), null, null).SuggestedDependsOnMissionId;
        }

        #endregion
    }
}
