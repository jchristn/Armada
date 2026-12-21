namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Writes lessons when a lineage closes (AG-5.2): for each employee whose missions in it were sent back for rework, failed
    /// for a cause it can act on, or needed a stronger captain, one note in its own memory under a stable key, which replaces
    /// the lesson it learned the last time the same thing happened. Lessons come from the records of the missions (status,
    /// failure kind, rework round, tier-ups), never from conversation text or mission text, so nothing private or untrusted
    /// reaches them (AG-2.12). The lessons of settled findings (AG-7.13) are written here too. The Recorder employee is named as their writer.
    /// </summary>
    public sealed class LessonRecorder : ILineageCloseHandler, IFindingLessons
    {
        #region Private-Members

        private const int _MaxMissions = 200;
        private const string _Header = "[LessonRecorder] ";
        private readonly DatabaseDriver _Database;
        private readonly MemorySettings _Settings;
        private readonly EmployeeMemoryService _Memory;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Memory settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LessonRecorder(DatabaseDriver database, MemorySettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Memory = new EmployeeMemoryService(database, settings, logging);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">Thrown when lineage is null.</exception>
        public async Task LineageClosedAsync(Lineage lineage, CancellationToken token = default)
        {
            await RecordAsync(lineage, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">Thrown when lineage or lesson is null.</exception>
        public async Task WriteAsync(Lineage lineage, FindingLesson lesson, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            ArgumentNullException.ThrowIfNull(lesson);
            if (!_Settings.LessonsAtLineageClose) return;
            Employee? owner = await _Database.Employees.ReadAsync(lesson.EmployeeId, token).ConfigureAwait(false);
            if (owner == null || owner.Status == EmployeeStatusEnum.Retired) return;
            Employee? recorder = await EmployeeScopeLookup.ReadBuiltInAsync(_Database, lineage.TenantId, DutyEnum.Record, token).ConfigureAwait(false);
            await _Memory.WriteLessonAsync(owner, lesson.Key, lesson.Summary, lesson.Content, lineage.Id, recorder?.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Write the lessons of a closed lineage. Nothing when <see cref="MemorySettings.LessonsAtLineageClose"/> is off.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lessons written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when lineage is null.</exception>
        public async Task<List<Memory>> RecordAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            List<Memory> written = new List<Memory>();
            if (!_Settings.LessonsAtLineageClose) return written;

            List<LineageMission> rows = await _Database.Lineages.EnumerateMissionsAsync(lineage.Id, _MaxMissions, token).ConfigureAwait(false);
            List<Mission> missions = new List<Mission>();
            foreach (LineageMission row in rows.Where(r => !String.IsNullOrEmpty(r.EmployeeId)))
            {
                Mission? mission = await _Database.Missions.ReadAsync(row.Id, token).ConfigureAwait(false);
                if (mission != null) missions.Add(mission);
            }

            Dictionary<string, string> vesselNames = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string vesselId in missions.Where(m => !String.IsNullOrEmpty(m.VesselId)).Select(m => m.VesselId!).Distinct())
            {
                Vessel? vessel = await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
                vesselNames[vesselId] = vessel?.Name ?? vesselId;
            }

            Dictionary<string, string> reviewerNames = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string reviewerId in missions.Where(m => m.ReworkRound > 0).Select(m => ReviewOf(m, missions)?.EmployeeId).OfType<string>().Distinct())
            {
                Employee? reviewer = await _Database.Employees.ReadAsync(reviewerId, token).ConfigureAwait(false);
                if (reviewer != null) reviewerNames[reviewerId] = reviewer.Name;
            }

            List<LessonDraft> drafts = Derive(lineage.Id, missions, vesselNames, reviewerNames);
            if (drafts.Count == 0) return written;
            Employee? recorder = await EmployeeScopeLookup.ReadBuiltInAsync(_Database, lineage.TenantId, DutyEnum.Record, token).ConfigureAwait(false);
            foreach (LessonDraft draft in drafts)
            {
                Employee? owner = await _Database.Employees.ReadAsync(draft.EmployeeId, token).ConfigureAwait(false);
                if (owner == null || owner.Status == EmployeeStatusEnum.Retired) continue;
                try
                {
                    written.Add(await _Memory.WriteLessonAsync(owner, draft.Key, draft.Summary, draft.Content, lineage.Id, recorder?.Id, token).ConfigureAwait(false));
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "lesson " + draft.Key + " of " + owner.Id + " not written: " + ex.Message);
                }
            }

            return written;
        }

        /// <summary>
        /// The lessons the finished missions of a lineage teach, at most one per employee and key. Missions of the Recorder,
        /// unfinished missions and failures no employee can act on (an Admiral restart, an operator's act, a failed parent)
        /// teach nothing.
        /// </summary>
        /// <param name="lineageId">The lineage.</param>
        /// <param name="missions">Its missions.</param>
        /// <param name="vesselNames">Vessel names by id.</param>
        /// <param name="reviewerNames">Current names by id of the employees that sent work back.</param>
        /// <returns>The lessons.</returns>
        /// <exception cref="ArgumentNullException">Thrown when missions, vesselNames or reviewerNames is null.</exception>
        public static List<LessonDraft> Derive(string lineageId, IReadOnlyList<Mission> missions, IReadOnlyDictionary<string, string> vesselNames,
            IReadOnlyDictionary<string, string> reviewerNames)
        {
            ArgumentNullException.ThrowIfNull(missions);
            ArgumentNullException.ThrowIfNull(vesselNames);
            ArgumentNullException.ThrowIfNull(reviewerNames);
            Dictionary<string, LessonDraft> byKey = new Dictionary<string, LessonDraft>(StringComparer.Ordinal);
            IEnumerable<Mission> taught = missions.Where(m => !String.IsNullOrEmpty(m.EmployeeId) && m.Duty != DutyEnum.Record
                && (m.Status == MissionStatusEnum.Complete || m.Status == MissionStatusEnum.Failed));
            foreach (IGrouping<string, Mission> group in taught.GroupBy(m => m.EmployeeId + "|" + (m.Duty ?? DutyEnum.General) + "|" + (m.VesselId ?? "")).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                Mission first = group.First();
                string duty = (first.Duty ?? DutyEnum.General).ToString();
                string vessel = first.VesselId == null ? "this work" : (vesselNames.TryGetValue(first.VesselId, out string? name) ? name : first.VesselId);
                string keyRoot = "lesson/" + duty.ToLowerInvariant() + "/" + (first.VesselId ?? "none");
                List<Mission> ordered = group.OrderBy(m => m.CreatedUtc).ThenBy(m => m.Id, StringComparer.Ordinal).ToList();

                int rounds = ordered.Max(m => m.ReworkRound);
                if (rounds > 0)
                {
                    string reviewer = ReviewerOf(ordered, missions, reviewerNames);
                    bool passed = ordered.Last().Status == MissionStatusEnum.Complete;
                    Add(byKey, first.EmployeeId!, keyRoot + "/rework",
                        "Work on " + vessel + " went back for rework",
                        "In lineage " + lineageId + " " + reviewer + " sent your " + duty + " work on " + vessel + " back " + Times(rounds) + " before it "
                        + (passed ? "passed" : "was given up") + " (" + Ids(ordered.Where(m => m.ReworkRound > 0)) + "). Before you submit work on "
                        + vessel + ", check it against the points raised there and run the vessel's tests.");
                }

                foreach (IGrouping<MissionFailureKindEnum, Mission> failed in ordered.Where(m => m.Status == MissionStatusEnum.Failed && m.FailureKind.HasValue)
                    .GroupBy(m => m.FailureKind!.Value).OrderBy(g => g.Key))
                {
                    string? advice = AdviceFor(failed.Key);
                    if (advice == null) continue;
                    Add(byKey, first.EmployeeId!, keyRoot + "/failure/" + failed.Key.ToString().ToLowerInvariant(),
                        duty + " work on " + vessel + " failed: " + failed.Key,
                        "In lineage " + lineageId + " your " + duty + " work on " + vessel + " failed " + Times(failed.Count()) + " with " + failed.Key
                        + " (" + Ids(failed) + "). " + advice);
                }

                int tierUps = ordered.Sum(m => m.TierUpCount) + ordered.Count(m => m.ReworkTieredUp);
                if (tierUps > 0)
                {
                    Add(byKey, first.EmployeeId!, keyRoot + "/tier-up",
                        duty + " work on " + vessel + " needed a stronger captain",
                        "In lineage " + lineageId + " your " + duty + " work on " + vessel + " went to a stronger captain " + Times(tierUps) + " ("
                        + Ids(ordered.Where(m => m.TierUpCount > 0 || m.ReworkTieredUp)) + "). Split such work into smaller missions, or ask for a plan first.");
                }
            }

            return byKey.Values.ToList();
        }

        #endregion

        #region Private-Methods

        private static void Add(Dictionary<string, LessonDraft> byKey, string employeeId, string key, string summary, string content)
        {
            byKey[employeeId + "|" + key] = new LessonDraft { EmployeeId = employeeId, Key = key, Summary = summary, Content = content };
        }

        // The review that sent a rework back: a rework depends on it. A landing conflict sends work back with no review by anybody else.
        private static Mission? ReviewOf(Mission rework, IReadOnlyList<Mission> missions)
        {
            return String.IsNullOrEmpty(rework.DependsOnMissionId) ? null : missions.FirstOrDefault(m => m.Id == rework.DependsOnMissionId && m.EmployeeId != rework.EmployeeId);
        }

        private static string ReviewerOf(IEnumerable<Mission> work, IReadOnlyList<Mission> missions, IReadOnlyDictionary<string, string> reviewerNames)
        {
            List<string> names = new List<string>();
            foreach (Mission rework in work.Where(m => m.ReworkRound > 0))
            {
                string? id = ReviewOf(rework, missions)?.EmployeeId;
                if (id != null && reviewerNames.TryGetValue(id, out string? name) && !names.Contains(name)) names.Add(name);
            }

            return names.Count == 0 ? "the reviewer" : String.Join(" and ", names);
        }

        private static string? AdviceFor(MissionFailureKindEnum kind)
        {
            switch (kind)
            {
                case MissionFailureKindEnum.Compile: return "Build the change before you submit it.";
                case MissionFailureKindEnum.TestFail: return "Run the vessel's tests before you submit, and fix what fails.";
                case MissionFailureKindEnum.Boundary:
                case MissionFailureKindEnum.ScopeViolation: return "Change only the paths the mission owns.";
                case MissionFailureKindEnum.JudgeRejected: return "Check the change against what the mission asks for before you submit it.";
                case MissionFailureKindEnum.InvalidOutput: return "Report through the submit tool, with every field the stage asks for.";
                case MissionFailureKindEnum.NoOp: return "Make the change in the dock and commit it: a run that changes nothing fails.";
                case MissionFailureKindEnum.Timeout:
                case MissionFailureKindEnum.MaxRuntimeExceeded: return "Work in smaller steps and submit before the stage's time runs out.";
                default: return null;
            }
        }

        private static string Times(int count)
        {
            return count == 1 ? "once" : count.ToString(CultureInfo.InvariantCulture) + " times";
        }

        private static string Ids(IEnumerable<Mission> missions)
        {
            List<string> ids = missions.Select(m => m.Id).Take(5).ToList();
            return String.Join(", ", ids);
        }

        #endregion
    }
}
