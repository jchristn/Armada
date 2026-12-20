namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Screens.Plans;
    using Armada.Tui.Services;

    /// <summary>
    /// What a mission page says about work of 2.0.0: the files the mission handed in, what reviewers found in it, the directory it works in when it has no
    /// repository, and why its employee and captain have it. Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class MissionWork
    {
        #region Public-Members

        /// <summary>
        /// Most files named on the mission page.
        /// </summary>
        public const int MaxListed = 5;

        /// <summary>
        /// The newest artifacts of the mission.
        /// </summary>
        public List<Artifact> Artifacts { get; private set; } = new List<Artifact>();

        /// <summary>
        /// How many artifacts the mission has.
        /// </summary>
        public long ArtifactCount { get; private set; } = 0;

        /// <summary>
        /// The newest findings against the mission.
        /// </summary>
        public List<Finding> Findings { get; private set; } = new List<Finding>();

        /// <summary>
        /// How many findings the mission has.
        /// </summary>
        public long FindingCount { get; private set; } = 0;

        /// <summary>
        /// The scratch workspace of the mission, or null.
        /// </summary>
        public ScratchWorkspace? Workspace { get; private set; } = null;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly string _MissionId;
        private readonly Action _Changed;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="missionId">Mission id.</param>
        /// <param name="changed">Called when something was read.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public MissionWork(TuiContext context, string missionId, Action changed)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _MissionId = missionId ?? throw new ArgumentNullException(nameof(missionId));
            _Changed = changed ?? throw new ArgumentNullException(nameof(changed));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a mission works in a repository.
        /// </summary>
        /// <param name="mission">Mission, or null.</param>
        /// <returns>True for a mission with a dock.</returns>
        public static bool HasRepository(Mission? mission)
        {
            return mission != null && mission.WorkspaceKind == WorkspaceKindEnum.Dock;
        }

        /// <summary>
        /// Read what the mission handed in, and where it works.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="mission"/> is null.</exception>
        public void Load(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            _Context.Names.ReadEmployees();
            ScreenOps.Quiet(_Context, () => _Context.Client.Artifacts.EnumerateAsync(new EnumerationQuery { MissionId = _MissionId, MaxResults = MaxListed }), page =>
            {
                Artifacts = page?.Objects ?? new List<Artifact>();
                ArtifactCount = page?.TotalRecords ?? 0;
                _Changed();
            });
            ScreenOps.Quiet(_Context, () => FindingsAsync(mission), page =>
            {
                Findings = page?.Objects ?? new List<Finding>();
                FindingCount = page?.TotalRecords ?? 0;
                _Changed();
            });
            if (mission.WorkspaceKind != WorkspaceKindEnum.Scratch) return;
            ScreenOps.Quiet(_Context, () => _Context.Client.ScratchWorkspaces.EnumerateAsync(new EnumerationQuery { MissionId = _MissionId, MaxResults = 1 }), page =>
            {
                Workspace = page?.Objects.FirstOrDefault();
                _Changed();
            });
        }

        /// <summary>
        /// Add the files, the directory and the findings to the mission page.
        /// </summary>
        /// <param name="doc">Document.</param>
        /// <param name="mission">Mission.</param>
        /// <returns>The document.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OpsDocument Build(OpsDocument doc, Mission mission)
        {
            ArgumentNullException.ThrowIfNull(doc);
            ArgumentNullException.ThrowIfNull(mission);
            if (Artifacts.Count > 0)
            {
                doc.Section("Artifacts");
                foreach (Artifact artifact in Artifacts) doc.Text("  " + ArtifactWords.Printable(artifact.Name) + "  " + ArtifactWords.Line(_Context, artifact));
                doc.Note(ArtifactCount > Artifacts.Count
                    ? doc.Loc.T("Press a to open all {{count}}.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(ArtifactCount)))
                    : doc.Loc.T(Artifacts.Count == 1 ? "Press a to open it." : "Press a to open them."));
            }
            else if (!HasRepository(mission))
            {
                doc.Section("Artifacts");
                doc.Note(Finished(mission.Status) ? "This mission handed in no file." : "The answer appears here when it is handed in.");
            }

            if (Findings.Count > 0)
            {
                doc.Section("What reviewers found");
                foreach (Finding finding in Findings) doc.Text("  " + FeedbackText.FindingSign + " " + LongText.Start(finding.Scenario, 120) + "  " + doc.Loc.T(FeedbackText.Outcome(finding)));
                doc.Note(FindingCount > Findings.Count
                    ? doc.Loc.T("Press F to open all {{count}}.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(FindingCount)))
                    : doc.Loc.T(Findings.Count == 1 ? "Press F to open it." : "Press F to open them."));
            }

            return doc;
        }

        /// <summary>
        /// Where a mission without a repository works, in words.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="mission"/> is null.</exception>
        public string Place(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.WorkspaceKind == WorkspaceKindEnum.None) return _Context.Loc.T("No files and no repository");
            string place = _Context.Loc.T("A scratch directory, no repository");
            return Workspace == null ? place : place + " (" + _Context.Loc.T(ScratchText.Status(Workspace.Status)) + ", " + ScratchText.Used(_Context, Workspace) + ")";
        }

        /// <summary>
        /// Open the artifacts: the only one, or the list.
        /// </summary>
        public void OpenArtifacts()
        {
            _Context.Navigate(ArtifactCount == 1 && Artifacts.Count == 1 ? TabLinks.Artifact(Artifacts[0].Id) : TabLinks.MissionArtifacts(_MissionId));
        }

        /// <summary>
        /// Open the findings: the only one, or the list of the mission's lineage.
        /// </summary>
        /// <param name="mission">Mission, or null.</param>
        public void OpenFindings(Mission? mission)
        {
            _Context.Navigate(FindingCount == 1 && Findings.Count == 1 ? FeedbackLinks.Finding(Findings[0].Id) : FeedbackLinks.Feedback("findings", mission?.LineageId));
        }

        /// <summary>
        /// Open the directory the mission works in.
        /// </summary>
        public void OpenWorkspace()
        {
            if (Workspace != null) _Context.Navigate(TabLinks.ScratchWorkspace(Workspace.Id));
        }

        /// <summary>
        /// Say why the employee and the captain have the mission.
        /// </summary>
        public void Explain()
        {
            ScreenOps.Run(_Context, () => _Context.Client.Missions.ExplainAssignmentAsync(_MissionId), answer =>
            {
                if (answer == null) return;
                OpsDocumentView view = new OpsDocumentView { Builder = doc => Explanation(doc, answer) };
                ScreenOps.ShowViewer(_Context, "Who does this and why", view, answer.Summary, "Reason");
            }, "The reason could not be read.");
        }

        #endregion

        #region Private-Methods

        // A second review that stopped because of a dispute found nothing itself: what it waits for hangs on the first review.
        private async Task<EnumerationResult<Finding>?> FindingsAsync(Mission mission)
        {
            EnumerationResult<Finding>? own = await _Context.Client.Findings.EnumerateAsync(new FindingEnumerateRequest { MissionId = _MissionId, MaxResults = MaxListed }).ConfigureAwait(false);
            if (own?.TotalRecords > 0 || mission.Status != MissionStatusEnum.Failed || String.IsNullOrEmpty(mission.VoyageId)) return own;
            return await _Context.Client.Findings.EnumerateAsync(new FindingEnumerateRequest { VoyageId = mission.VoyageId, UnsettledOnly = true, MaxResults = MaxListed }).ConfigureAwait(false);
        }

        private static bool Finished(MissionStatusEnum status)
        {
            return status == MissionStatusEnum.Complete || status == MissionStatusEnum.Failed || status == MissionStatusEnum.Cancelled;
        }

        private OpsDocument Explanation(OpsDocument doc, MissionAssignmentExplanation answer)
        {
            doc.Section("Employee");
            doc.Text((answer.EmployeeName ?? answer.EmployeeId ?? doc.Loc.T("Nobody")) + " (" + DutyText.Name(answer.Duty, doc.Loc.T) + ")");
            doc.Text(answer.EmployeeReason, doc.Theme.Muted);
            doc.Section("Captain");
            string detail = String.Join(", ", new[] { answer.Model, answer.Tier.HasValue ? doc.Loc.T(answer.Tier.Value.ToString()) : null }.Where(t => !String.IsNullOrEmpty(t)));
            doc.Text(String.IsNullOrEmpty(answer.CaptainId) ? doc.Loc.T("No captain is assigned yet") : (answer.CaptainName ?? answer.CaptainId) + (detail.Length > 0 ? " (" + detail + ")" : ""));
            doc.Note(PlanSliceText.Chooser(answer.Chooser));
            doc.Text(answer.Summary, doc.Theme.Muted);
            if (answer.FitResult != null && Enum.TryParse(answer.FitResult, out SliceFitResultEnum fit))
            {
                doc.Section("Size");
                doc.Text(doc.Loc.T(PlanSliceText.Fit(fit)), Armada.Tui.Widgets.StatusBadge.Style(PlanSliceText.Severity(fit), doc.Theme));
            }

            FirstPassRate? record = answer.TrackRecord.Where(r => r.Verified > 0).OrderByDescending(r => r.Verified).FirstOrDefault();
            if (record != null)
            {
                doc.Section("Track record");
                doc.Text(doc.Loc.T("Its work passed the first time in {{passed}} of {{count}} missions like this one.", LocalizationArgs.Of("passed", _Context.Loc.FormatNumber(record.FirstPass), "count", _Context.Loc.FormatNumber(record.Verified))));
            }

            if (answer.PassedOver.Count == 0) return doc;
            doc.Section("Captains that were not chosen");
            foreach (AssignmentCandidate other in answer.PassedOver) doc.Text("  " + (other.CaptainName ?? other.CaptainId) + ": " + other.Reason, doc.Theme.Muted);
            return doc;
        }

        #endregion
    }
}
