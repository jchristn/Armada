namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The Publishing tab of a release: its stages as they pass, the version, the files with their hashes, what each registry took, and the dependents.
    /// It reads itself again when the release moves and leaves the rest of the page alone, so a form being written is not lost.
    /// </summary>
    public class ReleasePipelinePanel
    {
        #region Public-Members

        /// <summary>
        /// Key of the tab.
        /// </summary>
        public const string PanelKey = "publishing";

        /// <summary>
        /// The panel. Never null.
        /// </summary>
        public LinkDetailView View { get; } = new LinkDetailView();

        /// <summary>
        /// The run, or null when Armada does not publish this release.
        /// </summary>
        public ReleaseRun? Run
        {
            get { return _Load.Run; }
        }

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly ReleaseRunDialogs _Dialogs;
        private readonly ReleaseApprovalDialogs _Approvals;
        private readonly List<IDisposable> _Subscriptions = new List<IDisposable>();
        private ReleasePipelineLoad _Load = new ReleasePipelineLoad();
        private string _ReleaseId = "";
        private int _Generation = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ReleasePipelinePanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Dialogs = new ReleaseRunDialogs(context);
            _Approvals = new ReleaseApprovalDialogs(context);
            View.CopyRequested += (s, v) => context.Clipboard.Copy(v, "Value");
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add what a person can do with a running release to a page.
        /// </summary>
        /// <param name="add">Adds an action: id, label, handler, when it is offered, key.</param>
        /// <param name="active">Whether the tab is open.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void AddActions(Action<string, string, Action, Func<bool>?, string?> add, Func<bool> active)
        {
            ArgumentNullException.ThrowIfNull(add);
            ArgumentNullException.ThrowIfNull(active);
            add("answer", "Approve the Version", () => _Approvals.Ask(Run!.ApprovalId!, Refresh), () => active() && Waits(), "a");
            add("lost-push", "Declare the Push Lost", () => _Approvals.Ask(_Load.LostPushId!, Refresh), () => active() && _Load.LostPushId != null, "l");
            add("answer-no", "Reject", () => _Approvals.AskReject(Run!.ApprovalId!, Refresh), () => active() && Waits(), "d");
            add("card", "Read All of It", () => _Approvals.Open(Run!.ApprovalId!), () => active() && Run?.ApprovalId != null, "x");
            add("retry", "Try Again", () => _Dialogs.Retry(Run!, Refresh), () => active() && Stopped(), "t");
            add("accept", "Accept and Go On", () => _Dialogs.Accept(Run!, Refresh), () => active() && Stopped() && (Run!.Stage == ReleaseStageEnum.Publish || Run.Stage == ReleaseStageEnum.Confirm), null);
            add("withdraw", "Withdraw", () => _Dialogs.Withdraw(Run!, Refresh), () => active() && Run != null && !Run.DryRun && Run.Stage >= ReleaseStageEnum.Confirm, null);
            add("cancel-run", "Stop the Release", () => _Dialogs.Cancel(Run!, Refresh), () => active() && Run != null && (Run.State == ReleaseRunStateEnum.Running || Run.State == ReleaseRunStateEnum.WaitingForPerson || Run.State == ReleaseRunStateEnum.Failed), "X");
            add("audit", "Who Did What", () => _Dialogs.Audit(_ReleaseId), active, "w");
            add("posts", "Posted Outside", () => _Dialogs.Posts(_ReleaseId), active, "p");
        }

        /// <summary>
        /// Read everything about a release.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task LoadAsync(string releaseId, CancellationToken token)
        {
            _ReleaseId = releaseId ?? "";
            _Load = await ReadAsync(_ReleaseId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read again by itself when the release moves, until <see cref="Stop"/>.
        /// </summary>
        public void Start()
        {
            Stop();
            foreach (string type in new[] { ReleaseEvents.Progress, ReleaseEvents.Approval, ReleaseEvents.Intent }) _Subscriptions.Add(_Context.Events.SubscribeCoalesced(type, Refresh));
        }

        /// <summary>
        /// Stop following the release.
        /// </summary>
        public void Stop()
        {
            foreach (IDisposable subscription in _Subscriptions) subscription.Dispose();
            _Subscriptions.Clear();
        }

        /// <summary>
        /// Read it again. The cursor stays where it is.
        /// </summary>
        public void Refresh()
        {
            if (_ReleaseId.Length == 0) return;
            int generation = ++_Generation;
            string id = _ReleaseId;
            ScreenOps.Quiet(_Context, () => ReadAsync(id, CancellationToken.None), load =>
            {
                if (generation != _Generation || load.Error != null && _Load.Run != null) return;
                _Load = load;
                Show();
            });
        }

        /// <summary>
        /// Draw what was read.
        /// </summary>
        public void Show()
        {
            View.Reset();
            ReleaseRun? run = Run;
            if (_Load.Error != null) View.Row("", _Load.Error, t => t.Error);
            if (run == null)
            {
                if (_Load.Error == null) View.Row("", _Context.Loc.T("Armada does not publish this release; it only keeps the record. To let it publish one, press P on the list of releases."), t => t.Muted);
                ShowWorkflow();
                return;
            }

            StatusSeverityEnum severity = PublishingText.Severity(run.State);
            View.Row("State", StatusBadge.Marker(severity) + " " + T(PublishingText.RunState(run.State)) + (run.DryRun ? " (" + T("Dry run") + ")" : ""), PublishingText.Style(severity));
            View.Row("Version", (run.PreviousVersion ?? T("No release yet")) + " -> " + (run.ApprovedVersion ?? run.ProposedVersion ?? "?") + (run.ApprovedVersion == null ? " (" + T("Not approved yet") + ")" : ""));
            if (!String.IsNullOrEmpty(run.Message)) View.Row(run.BlockedCondition.HasValue ? PublishingText.Condition(run.BlockedCondition.Value) : "Now", run.Message, t => severity == StatusSeverityEnum.Error ? t.Error : t.Text);
            View.Section("Stages");
            foreach (ReleaseStageEnum stage in PublishingText.Stages) ShowStage(run, stage);
            ShowRegistries(run);
            ShowDependents();
            ShowWorkflow();
            View.Section("Details");
            if (run.ApprovedByUserId != null) View.Row("Approved by", _Context.Names.Person(run.ApprovedByUserId) ?? "-");
            Link("Published by", _Load.Names.Employee(run.EmployeeId), run.EmployeeId == null ? null : "/employees/" + run.EmployeeId);
            Link("Verified by", _Load.Names.Employee(run.VerifierEmployeeId), run.VerifierEmployeeId == null ? null : "/employees/" + run.VerifierEmployeeId);
            if (!String.IsNullOrEmpty(run.ReleaseCommit)) View.Row("Commit", run.ReleaseCommit, t => t.Code);
            View.Row("Started", EntityUi.Date(_Context, run.CreatedUtc));
            if (run.CompletedUtc.HasValue) View.Row("Finished", EntityUi.Date(_Context, run.CompletedUtc));
        }

        #endregion

        #region Private-Methods

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        private bool Waits()
        {
            return Run != null && Run.Stage == ReleaseStageEnum.ApproveVersion && Run.State == ReleaseRunStateEnum.WaitingForPerson && Run.ApprovalId != null;
        }

        private bool Stopped()
        {
            return Run != null && (Run.State == ReleaseRunStateEnum.Failed || Run.State == ReleaseRunStateEnum.WaitingForPerson && Run.Stage != ReleaseStageEnum.ApproveVersion);
        }

        private void Link(string label, string? value, string? address)
        {
            if (value != null && address != null) View.Link(label, value, () => _Context.Navigate(address));
        }

        private void ShowStage(ReleaseRun run, ReleaseStageEnum stage)
        {
            string state = T(PublishingText.StageState(run, stage, out StatusSeverityEnum severity));
            string? mission = stage == ReleaseStageEnum.Prepare ? run.PrepareMissionId : stage == ReleaseStageEnum.Verify ? run.VerifyMissionId : stage == ReleaseStageEnum.Publish ? run.PublishMissionId : null;
            string text = StatusBadge.Marker(severity) + " " + state + (run.Stage == stage && run.State == ReleaseRunStateEnum.Running && run.StageEnteredUtc.HasValue ? ", " + ScreenOps.Relative(_Context, run.StageEnteredUtc) : "");
            if (mission == null) View.Row(PublishingText.Stage(stage), text, severity == StatusSeverityEnum.Info ? t => t.Muted : PublishingText.Style(severity));
            else View.Link(PublishingText.Stage(stage), text, () => _Context.Navigate("/missions/" + Uri.EscapeDataString(mission)));
        }

        private void ShowRegistries(ReleaseRun run)
        {
            List<PublishIntent> reserved = _Load.Intents.Where(i => i.State == PublishIntentStateEnum.Intent && !i.PushStartedUtc.HasValue && (run.State == ReleaseRunStateEnum.Failed || run.State == ReleaseRunStateEnum.Cancelled)).ToList();
            if (run.Packages.Count == 0 && reserved.Count == 0) return;
            View.Section("Packages");
            foreach (ReleasePackage package in run.Packages)
            {
                string registry = package.RegistryId;
                string name = _Load.Names.Registries.TryGetValue(registry, out string? known) ? known : registry;
                PublishIntent? intent = _Load.Intents.FirstOrDefault(i => i.RegistryId == registry && i.Package == package.Package);
                StatusSeverityEnum severity = intent == null ? StatusSeverityEnum.Info : PublishingText.Severity(intent.State);
                View.Link(package.Package, name + ": " + StatusBadge.Marker(severity) + " " + T(intent == null ? "Not published yet" : PublishingText.Intent(intent.State)) + (intent?.Reason == null ? "" : ". " + intent.Reason), () => _Context.Navigate(Routing.TabLinks.Registry(registry)));
                if (!String.IsNullOrEmpty(package.FileName)) View.Row("", package.FileName + "  " + EntityUi.Bytes(package.SizeBytes) + "  SHA-256 " + (package.Sha256 ?? "-") + (package.Verified ? "  " + T("Verified") : ""), t => t.Muted);
            }

            foreach (PublishIntent left in reserved)
            {
                PublishIntent intent = left;
                View.Link("Number still reserved", intent.Package + " " + intent.Version + "  (Enter: " + T("give it up") + ")", () => _Dialogs.Abandon(intent, Refresh));
            }
        }

        private void ShowDependents()
        {
            foreach (Propagation propagation in _Load.Dependents)
            {
                Propagation all = propagation;
                View.Section("Repositories that use it");
                if (!String.IsNullOrEmpty(all.Message)) View.Row("", all.Message, t => t.Muted);
                foreach (PropagationTarget target in all.Targets.OrderBy(t => t.Position))
                {
                    string state = T(PublishingText.Dependent(target, out StatusSeverityEnum severity));
                    string text = StatusBadge.Marker(severity) + " " + state + (String.IsNullOrEmpty(target.Message) || target.State == PropagationTargetStateEnum.LeftForPerson ? "" : ". " + target.Message);
                    string? address = target.VoyageId != null ? "/voyages/" + target.VoyageId : "/vessels/" + target.VesselId;
                    View.Link(target.VesselName, text, () => _Context.Navigate(address));
                }

                if (all.State == PropagationStateEnum.Open && all.Targets.Any(t => t.State == PropagationTargetStateEnum.LeftForPerson)) View.Link("", T("Say that these are done"), () => _Dialogs.Settle(all, Refresh));
            }
        }

        private void ShowWorkflow()
        {
            ReleaseWorkflow? workflow = _Load.Workflow;
            if (workflow == null) return;
            View.Section("GitHub workflow");
            View.Row("State", EnumWords.Say(_Context.Loc, workflow.State.ToString()) + (String.IsNullOrEmpty(workflow.Message) ? "" : ". " + workflow.Message));
            View.Row("Workflow", workflow.Workflow ?? workflow.TagName);
            if (!String.IsNullOrEmpty(workflow.RunUrl)) View.Link("Address", workflow.RunUrl, () => _Context.External.OpenUrl(workflow.RunUrl!));
        }

        private async Task<ReleasePipelineLoad> ReadAsync(string id, CancellationToken token)
        {
            ArmadaClient client = _Context.Client;
            ReleasePipelineLoad load = new ReleasePipelineLoad();
            try
            {
                load.Run = await client.Releases.GetRunAsync(id, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                // Most releases are only records: no run is the usual answer, not an error.
                if (ex.StatusCode != 404) load.Error = ex.Message;
            }

            load.Workflow = await OptionalAsync(() => client.Releases.GetWorkflowAsync(id, token)).ConfigureAwait(false);
            if (load.Run == null) return load;
            load.Intents = (await OptionalAsync(() => client.Registries.ListIntentsAsync(id, null, token)).ConfigureAwait(false))?.Objects ?? load.Intents;
            if (load.Run.Stage == ReleaseStageEnum.Publish && load.Run.State != ReleaseRunStateEnum.Completed && load.Run.State != ReleaseRunStateEnum.Cancelled)
                load.LostPushId = (await OptionalAsync(() => client.ReleaseApprovals.EnumerateAsync(new EnumerationQuery { Status = ReleaseApprovalStateEnum.Open.ToString(), MaxResults = 1000 }, token)).ConfigureAwait(false))?.Objects.FirstOrDefault(a => a.ReleaseId == id && a.Kind == ReleaseApprovalKindEnum.LostPush)?.Id;
            load.Dependents = (await OptionalAsync(() => client.Releases.ListPropagationsAsync(id, null, token)).ConfigureAwait(false))?.Objects ?? load.Dependents;
            await load.Names.ReadAsync(client, token).ConfigureAwait(false);
            return load;
        }

        private static async Task<T?> OptionalAsync<T>(Func<Task<T?>> read) where T : class
        {
            try
            {
                return await read().ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // The section is left out.
                return null;
            }
        }

        #endregion
    }
}
