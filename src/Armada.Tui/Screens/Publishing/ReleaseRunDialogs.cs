namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Start a release after its plan was read, and what a person can do with one that runs: try again, go on, cancel, withdraw.
    /// </summary>
    public class ReleaseRunDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ReleaseRunDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Choose a vessel, then read its plan.
        /// </summary>
        public void Choose()
        {
            ScreenOps.Run(_Context, () => EntityLookups.VesselsAsync(_Context.Client), vessels =>
            {
                List<SelectOption<Vessel>> options = vessels.OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).Select(v => new SelectOption<Vessel>(v, v.Name, v.RepoUrl ?? "")).ToList();
                PickerModal<Vessel> picker = new PickerModal<Vessel>("Release which vessel?", options, _Context.Loc, _Context.Theme.Current);
                _Context.Modals.Show(picker, result => { if (result is SelectOption<Vessel> chosen) Plan(chosen.Value.Id, chosen.Value.Name); });
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// Read what a release of a vessel would do. The plan is shown first; starting is a step after it.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="vesselName">Its name.</param>
        public void Plan(string vesselId, string vesselName)
        {
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Reading what {{vessel}} would publish.", LocalizationArgs.Of("vessel", vesselName));
            ScreenOps.Run(_Context, () => _Context.Client.Releases.PreviewAsync(new ReleaseStartRequest { VesselId = vesselId, DryRun = true }), preview =>
            {
                if (preview != null) _Context.Modals.Show(new ReleasePlanModal(_Context, vesselName, preview, () => Start(vesselId, vesselName, preview)));
            }, "The plan could not be read.");
        }

        /// <summary>
        /// Start a release, or a dry run of it. A person still approves the version later.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="vesselName">Its name.</param>
        /// <param name="preview">The plan that was read.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="preview"/> is null.</exception>
        public FormModal Start(string vesselId, string vesselName, ReleasePreview preview)
        {
            ArgumentNullException.ThrowIfNull(preview);
            FormFields fields = new FormFields(_Context);
            SelectField<string> how = fields.Choose("What should happen?", preview.Ready ? "release" : "dry", new[]
            {
                fields.Option("release", "A release", "You approve the version before anything is published."),
                fields.Option("dry", "A dry run", "Builds and verifies. Publishes nothing and makes no tag.")
            });
            InputField title = fields.Line("Title (optional)", "");
            ReleaseRun? run = null;
            FormModal modal = fields.Dialog("Start a release", "Start", vesselName + (preview.Proposal == null ? "" : "  " + (preview.Proposal.CurrentVersion ?? "-") + " -> " + preview.Proposal.Version) + "\n"
                + _Context.Loc.T(preview.Ready ? "Everything it needs is there." : "Something is missing, so a release would stop before it publishes."));
            modal.SubmitAsync = async () =>
            {
                run = await _Context.Client.Releases.StartAsync(new ReleaseStartRequest { VesselId = vesselId, Title = EntityUi.Blank(title.Value), DryRun = how.Value == "dry" }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || run == null) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, run.DryRun ? "The dry run is on its way." : "The release is on its way. It asks you for the version.");
                _Context.Navigate("/releases/" + Uri.EscapeDataString(run.ReleaseId));
            });
            return modal;
        }

        /// <summary>
        /// Try the stage that stopped again, after a yes.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public ConfirmDialog Retry(ReleaseRun run, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(run);
            return _Context.Confirm("Try this stage again?", _Context.Loc.T(PublishingText.Stage(run.Stage)) + ": " + (run.Message ?? "-") + "\n\n" + _Context.Loc.T("Armada asks the registries first what they have, so nothing is published twice."),
                () => Send(() => _Context.Client.Releases.RetryAsync(run.ReleaseId, new ReleaseResumeRequest()), "The stage runs again.", done), "Try again");
        }

        /// <summary>
        /// Accept what stopped the release and go on. The person types the version, because a push may follow.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public ConfirmDialog Accept(ReleaseRun run, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(run);
            string message = _Context.Loc.T("The release stopped: {{message}}", LocalizationArgs.Of("message", run.Message ?? "-")) + "\n\n" + _Context.Loc.T("Going on means you looked at it and accept it. Armada may publish after this, and a published version cannot be called back.");
            ConfirmDialog confirm = _Context.Confirm("Accept it and go on?", message, () => Send(() => _Context.Client.Releases.RetryAsync(run.ReleaseId, new ReleaseResumeRequest { Accept = true }), "The release goes on.", done), "Accept", run.ApprovedVersion ?? run.ReleaseId);
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Cancel a release after a yes.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public ConfirmDialog Cancel(ReleaseRun run, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(run);
            ConfirmDialog confirm = _Context.Confirm("Stop this release?", _Context.Loc.T("It stops here. What a registry took already stays there."), () =>
                Send(() => _Context.Client.Releases.CancelAsync(run.ReleaseId), "The release is stopped.", done), "Stop it");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Ask for a withdrawal with a reason. A person approves it in a second step.
        /// </summary>
        /// <param name="run">Run.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="run"/> is null.</exception>
        public FormModal Withdraw(ReleaseRun run, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(run);
            FormFields fields = new FormFields(_Context);
            InputField reason = fields.Line("Why?", "");
            FormModal modal = fields.Dialog("Withdraw a release", "Ask", _Context.Loc.T("This opens a question in Needs You. Nothing changes until it is approved. Whoever has the version keeps it, and its number stays used."));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(reason.Value)) return "A reason is required.";
                await _Context.Client.Releases.WithdrawAsync(run.ReleaseId, new ReleaseWithdrawRequest { Reason = reason.Value.Trim() }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "The question is in Needs You.");
                _Context.Status.RefreshInbox();
                done?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Give up the reservation of a version, after a yes.
        /// </summary>
        /// <param name="intent">Reservation.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="intent"/> is null.</exception>
        public ConfirmDialog Abandon(PublishIntent intent, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(intent);
            return _Context.Confirm("Give this number up?", _Context.Loc.T("{{package}} {{version}} is reserved for this release. Another release can take the number afterwards.", LocalizationArgs.Of("package", intent.Package, "version", intent.Version)), () =>
                Send(() => _Context.Client.Registries.AbandonIntentAsync(intent.Id, new PublishIntentAbandonRequest()), "The number is free again.", done), "Give up");
        }

        /// <summary>
        /// Say that the dependents left for a person are done.
        /// </summary>
        /// <param name="propagationId">Dependent updates of a release.</param>
        /// <param name="done">Called afterwards, or null.</param>
        public void Settle(string propagationId, Action? done = null)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Releases.GetPropagationAsync(propagationId), propagation =>
            {
                if (propagation != null) Settle(propagation, done);
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// Say that the dependents left for a person are done, after a yes.
        /// </summary>
        /// <param name="propagation">Dependent updates of a release.</param>
        /// <param name="done">Called afterwards, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="propagation"/> is null.</exception>
        public ConfirmDialog Settle(Propagation propagation, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(propagation);
            string left = String.Join("\n", propagation.Targets.Where(t => t.State == PropagationTargetStateEnum.LeftForPerson).Select(t => "- " + t.VesselName + ": " + _Context.Loc.T(PublishingText.Dependent(t, out _))));
            return _Context.Confirm("Are these updated?", _Context.Loc.T("Armada did not update these to {{vessel}} {{version}}:", LocalizationArgs.Of("vessel", propagation.SourceVesselName, "version", propagation.Version ?? "")) + "\n" + left + "\n\n" + _Context.Loc.T("Say done when you updated them yourself, or when they can stay as they are. Armada changes nothing there."), () =>
                Send(() => _Context.Client.Releases.SettlePropagationAsync(propagation.Id), "Noted. Nothing is left to do there.", done), "Done");
        }

        /// <summary>
        /// Show who did what for a release: approval, build, verification, keys handed out, pushes and posts. It can be saved.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        public void Audit(string releaseId)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Releases.GetAuditAsync(releaseId), audit =>
            {
                if (audit == null) return;
                LinkDetailView view = new LinkDetailView();
                foreach (ReleaseAuditAct act in audit.Acts)
                {
                    string who = act.PersonName ?? act.EmployeeName ?? "Armada";
                    string proof = (act.SecretName == null ? "" : "  " + act.SecretName) + (act.Hash == null ? "" : "  " + PublishingText.Short(act.Hash)) + (act.Url == null ? "" : "  " + act.Url);
                    view.Row(EntityUi.Date(_Context, act.OccurredUtc), who + ": " + act.Summary + proof);
                }

                if (audit.Acts.Count == 0) view.Row("", _Context.Loc.T("Nothing is recorded yet."), t => t.Muted);
                foreach (string missing in audit.Missing) view.Row("Not recorded", missing, t => t.Warning);
                if (audit.Truncated) view.Row("", _Context.Loc.T("This is not all of it."), t => t.Warning);
                ScreenOps.ShowViewer(_Context, _Context.Loc.T("Who did what") + ": " + (audit.Version ?? audit.ReleaseId), view, ArmadaJson.Serialize(audit), "JSON");
            }, "The record could not be loaded.");
        }

        /// <summary>
        /// Show what was posted outside for a release, each with where it went and its text.
        /// </summary>
        /// <param name="releaseId">Release, or null for every post.</param>
        public void Posts(string? releaseId = null)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Releases.ListOutwardPostsAsync(releaseId), page =>
            {
                LinkDetailView view = new LinkDetailView();
                List<OutwardPost> posts = page?.Objects ?? new List<OutwardPost>();
                if (posts.Count == 0) view.Row("", _Context.Loc.T("Nothing was posted."), t => t.Muted);
                foreach (OutwardPost post in posts)
                {
                    view.Section(EntityUi.Date(_Context, post.CreatedUtc) + "  " + post.Channel + " " + post.Target);
                    view.Row("Who", post.EmployeeName ?? _Context.Names.Person(post.UserId) ?? "-");
                    view.Row("State", EnumWords.Say(_Context.Loc, post.State.ToString()), t => StatusBadge.Style(post.State == OutwardPostStateEnum.Posted ? StatusSeverityEnum.Success : post.State == OutwardPostStateEnum.Failed ? StatusSeverityEnum.Error : StatusSeverityEnum.Warning, t));
                    if (post.AfterUntrusted) view.Row("Careful", _Context.Loc.T("Text from outside was read before this was written."), t => t.Warning);
                    view.Row("Text", post.Text);
                    if (!String.IsNullOrEmpty(post.Url)) view.Link("Address", post.Url, () => _Context.External.OpenUrl(post.Url!));
                }

                if (page != null && page.TotalRecords > posts.Count) view.Row("", _Context.Loc.T("And {{count}} more.", LocalizationArgs.Of("count", page.TotalRecords - posts.Count)), t => t.Muted);
                ScreenOps.ShowViewer(_Context, _Context.Loc.T("Posted outside"), view, String.Join("\n\n", posts.Select(p => p.Text)), "Text");
            }, "The list could not be loaded.");
        }

        #endregion

        #region Private-Methods

        private void Send<T>(Func<System.Threading.Tasks.Task<T>> send, string said, Action? done)
        {
            ScreenOps.Run(_Context, send, _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, said);
                done?.Invoke();
            }, "That did not work.", _ => done?.Invoke());
        }

        #endregion
    }
}
