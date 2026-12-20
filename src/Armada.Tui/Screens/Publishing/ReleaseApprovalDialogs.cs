namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The question whether a version is published, or withdrawn. It says what cannot be undone, and it takes the typed version number to answer yes,
    /// so no single key publishes anything.
    /// </summary>
    public class ReleaseApprovalDialogs
    {
        #region Private-Members

        private const string _Other = "";
        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ReleaseApprovalDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the question, then ask the person to approve it.
        /// </summary>
        /// <param name="approvalId">Approval.</param>
        /// <param name="answered">Called after an answer, or null.</param>
        public void Ask(string approvalId, Action? answered = null)
        {
            Read(approvalId, (card, dryRun) => Approve(card, answered, dryRun), answered);
        }

        /// <summary>
        /// Read the question and show all of it.
        /// </summary>
        /// <param name="approvalId">Approval.</param>
        public void Open(string approvalId)
        {
            ScreenOps.Run(_Context, () => _Context.Client.ReleaseApprovals.GetAsync(approvalId), card =>
            {
                if (card != null) Show(card);
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// Read the question, then ask for the reason of a no.
        /// </summary>
        /// <param name="approvalId">Approval.</param>
        /// <param name="answered">Called after an answer, or null.</param>
        public void AskReject(string approvalId, Action? answered = null)
        {
            Read(approvalId, (card, dryRun) => Reject(card, answered), answered);
        }

        /// <summary>
        /// Approve: choose the number, then type it to confirm.
        /// </summary>
        /// <param name="card">Question.</param>
        /// <param name="answered">Called after an answer, or null.</param>
        /// <param name="dryRun">Whether the release is a dry run, which publishes nothing.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="card"/> is null.</exception>
        public FormModal Approve(ReleaseApproval card, Action? answered = null, bool dryRun = false)
        {
            ArgumentNullException.ThrowIfNull(card);
            if (card.Kind == ReleaseApprovalKindEnum.LostPush) return DeclareLost(card, answered);
            bool withdraw = card.Kind == ReleaseApprovalKindEnum.Withdrawal;
            string current = card.CurrentVersion ?? "";
            string proposed = (withdraw ? card.CurrentVersion : card.ProposedVersion) ?? "";
            FormFields fields = new FormFields(_Context);
            SelectField<string>? version = null;
            InputField? other = null;
            if (!withdraw)
            {
                List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>(proposed, proposed + "  " + _Context.Loc.T("Proposed") + (card.ProposedBump.HasValue && !card.FirstRelease ? ", " + _Context.Loc.T(PublishingText.Bump(card.ProposedBump)) : ""), card.Reason ?? "") };
                options.AddRange(card.Lines.Where(l => l.Kind == ReleaseApprovalLineKindEnum.Alternative && l.Label != proposed).Select(l => new SelectOption<string>(l.Label, l.Label + (Enum.TryParse(l.Reference, out VersionBumpEnum bump) && !card.FirstRelease ? "  " + _Context.Loc.T(PublishingText.Bump(bump)) : ""), l.Detail ?? "")));
                options.Add(new SelectOption<string>(_Other, _Context.Loc.T("Another number")));
                version = fields.Choose("Version", proposed, options);
                other = fields.Line("Other number", "");
                other.Visible = false;
                version.ValueChanged += (s, e) => other.Visible = version.Value == _Other;
            }

            InputField comment = fields.Line("Comment (optional)", "");
            InputField typed = fields.Line("Type the version", "", withdraw ? "Nothing is withdrawn until the number stands here." : dryRun ? "The dry run waits until the number stands here." : "Nothing is published until the number stands here.");
            string Chosen()
            {
                return version == null ? proposed : version.Value == _Other ? other!.Value.Trim() : version.Value ?? "";
            }

            FormModal modal = fields.Dialog(withdraw ? "Withdraw this release?" : dryRun ? "Go on with this number?" : "Publish this version?", withdraw ? "Withdraw" : dryRun ? "Go on" : "Approve and publish", Intro(card, withdraw, dryRun, current, proposed));
            bool moved = false;
            modal.SubmitAsync = async () =>
            {
                string chosen = Chosen();
                if (chosen.Length == 0) return "Enter the version.";
                if (!String.Equals(typed.Value.Trim(), chosen, StringComparison.Ordinal)) return _Context.Loc.T("Type {{version}} in the last field to confirm.", LocalizationArgs.Of("version", chosen));
                try
                {
                    await _Context.Client.ReleaseApprovals.ApproveAsync(card.Id, new ReleaseAnswerRequest { Approve = true, Version = withdraw ? null : chosen, Comment = EntityUi.Blank(comment.Value) }).ConfigureAwait(false);
                    return null;
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 409)
                {
                    moved = true;
                    return ex.Message;
                }
            };
            _Context.Modals.Show(modal, result =>
            {
                bool yes = result is bool ok && ok;
                if (yes) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, withdraw ? "Armada withdraws {{version}} now." : dryRun ? "The dry run goes on with {{version}}." : "{{version}} is approved. Armada goes on with the release.", LocalizationArgs.Of("version", Chosen()));
                // A question that went stale was asked again: the list shows the new one.
                if (yes || moved) answered?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Declare a push lost that nobody can confirm: a reason, and the release ends.
        /// </summary>
        /// <param name="card">Question.</param>
        /// <param name="answered">Called after an answer, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="card"/> is null.</exception>
        public FormModal DeclareLost(ReleaseApproval card, Action? answered = null)
        {
            ArgumentNullException.ThrowIfNull(card);
            FormFields fields = new FormFields(_Context);
            InputField why = fields.Line("Why the push is lost", "");
            ReleaseApproval? closed = null;
            bool moved = false;
            FormModal modal = fields.Dialog("Declare the push lost", "Declare the push lost", _Context.Loc.T(ReleaseApprovalService.LostPushNote));
            modal.SubmitAsync = async () =>
            {
                string? reason = EntityUi.Blank(why.Value);
                if (reason == null) return "Say why the push is lost.";
                try
                {
                    closed = await _Context.Client.ReleaseApprovals.ApproveAsync(card.Id, new ReleaseAnswerRequest { Approve = true, Comment = reason }).ConfigureAwait(false);
                    return null;
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 409)
                {
                    moved = true;
                    return ex.Message;
                }
            };
            _Context.Modals.Show(modal, result =>
            {
                bool yes = result is bool ok && ok;
                if (yes) ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, closed?.State == ReleaseApprovalStateEnum.Closed ? "The registry holds the version, so the release goes on." : "The push was declared lost. The release ended.");
                if (yes || moved) answered?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Reject: an optional reason, and nothing is published or withdrawn.
        /// </summary>
        /// <param name="card">Question.</param>
        /// <param name="answered">Called after an answer, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="card"/> is null.</exception>
        public FormModal Reject(ReleaseApproval card, Action? answered = null)
        {
            ArgumentNullException.ThrowIfNull(card);
            bool withdraw = card.Kind == ReleaseApprovalKindEnum.Withdrawal;
            FormFields fields = new FormFields(_Context);
            InputField comment = fields.Line("Reason (optional)", "");
            FormModal modal = fields.Dialog(withdraw ? "Leave it published?" : "Do not release this?", withdraw ? "Leave it published" : "Do not release", _Context.Loc.T(withdraw ? "The version stays at its registries." : "Nothing is published. The release stops here."));
            modal.SubmitOnEnter = true;
            modal.SubmitAsync = async () =>
            {
                await _Context.Client.ReleaseApprovals.RejectAsync(card.Id, new ReleaseAnswerRequest { Approve = false, Comment = EntityUi.Blank(comment.Value) }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, withdraw ? "The release stays." : "Nothing is published.");
                answered?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Show all of a question: the numbers, what cannot be undone, where it goes, and every change.
        /// </summary>
        /// <param name="card">Question.</param>
        /// <returns>The viewer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="card"/> is null.</exception>
        public ViewerModal Show(ReleaseApproval card)
        {
            ArgumentNullException.ThrowIfNull(card);
            LinkDetailView view = new LinkDetailView();
            bool withdraw = card.Kind == ReleaseApprovalKindEnum.Withdrawal;
            bool lost = card.Kind == ReleaseApprovalKindEnum.LostPush;
            view.Row("Version", withdraw || lost ? EntityUi.Dash(card.CurrentVersion) : (card.CurrentVersion ?? _Context.Loc.T("No release yet")) + " -> " + card.ProposedVersion);
            view.Row(lost ? "What happens" : "What cannot be undone", Forever(card, withdraw || lost), t => t.Warning);
            view.Row(withdraw || lost ? "Why" : "Why this number", EntityUi.Dash(card.Reason));
            view.Row("Asked by", _Context.Names.Employee(card.RequestedByEmployeeId) ?? _Context.Names.Person(card.RequestedByUserId) ?? "-");
            view.Row("State", _Context.Loc.T(State(card.State)));
            if (!String.IsNullOrEmpty(card.CommitHash)) view.Row("Commit", PublishingText.Short(card.CommitHash), t => t.Code);
            foreach (ReleaseApprovalLineKindEnum kind in new[] { ReleaseApprovalLineKindEnum.Package, ReleaseApprovalLineKindEnum.Breaking, ReleaseApprovalLineKindEnum.Feature, ReleaseApprovalLineKindEnum.Fix, ReleaseApprovalLineKindEnum.Other, ReleaseApprovalLineKindEnum.Alternative, ReleaseApprovalLineKindEnum.File, ReleaseApprovalLineKindEnum.Note })
            {
                List<ReleaseApprovalLine> lines = card.Lines.Where(l => l.Kind == kind).OrderBy(l => l.Ordinal).ToList();
                if (lines.Count == 0) continue;
                view.Section(_Context.Loc.T(PublishingText.Lines(kind)) + " (" + _Context.Loc.FormatNumber(lines.Count) + ")");
                bool changes = kind == ReleaseApprovalLineKindEnum.Breaking || kind == ReleaseApprovalLineKindEnum.Feature || kind == ReleaseApprovalLineKindEnum.Fix || kind == ReleaseApprovalLineKindEnum.Other;
                foreach (ReleaseApprovalLine line in lines)
                {
                    if (changes) view.Row(PublishingText.Short(line.Reference), line.Label + (String.IsNullOrEmpty(line.Detail) ? "" : ": " + line.Detail), kind == ReleaseApprovalLineKindEnum.Breaking ? t => t.Warning : null);
                    else if (kind == ReleaseApprovalLineKindEnum.Note) view.Row("", line.Label + (String.IsNullOrEmpty(line.Detail) ? "" : ": " + line.Detail));
                    else view.Row("", line.Label + (String.IsNullOrEmpty(line.Detail) ? "" : "  " + line.Detail));
                }
            }

            view.Section("Details");
            view.Row("ID", card.Id, t => t.Code);
            return ScreenOps.ShowViewer(_Context, _Context.Loc.T(lost ? "Lost push to decide" : withdraw ? "Withdraw a release" : "Release approval") + ": " + (withdraw || lost ? card.CurrentVersion : card.ProposedVersion), view, card.Id, "ID");
        }

        #endregion

        #region Private-Methods

        private static string State(ReleaseApprovalStateEnum state)
        {
            switch (state)
            {
                case ReleaseApprovalStateEnum.Approved: return "Approved";
                case ReleaseApprovalStateEnum.Rejected: return "Rejected";
                case ReleaseApprovalStateEnum.Stale: return "Out of date";
                case ReleaseApprovalStateEnum.Closed: return "Closed";
                default: return "Waits for you";
            }
        }

        private async Task<bool> DryRunAsync(string releaseId)
        {
            try
            {
                return (await _Context.Client.Releases.GetRunAsync(releaseId).ConfigureAwait(false))?.DryRun ?? false;
            }
            catch (ArmadaApiException)
            {
                // Not known: the question warns as for a real release.
                return false;
            }
        }

        private void Read(string approvalId, Action<ReleaseApproval, bool> ask, Action? answered)
        {
            bool dryRun = false;
            ScreenOps.Run(_Context, async () =>
            {
                ReleaseApproval? asked = await _Context.Client.ReleaseApprovals.GetAsync(approvalId).ConfigureAwait(false);
                if (asked != null && asked.Kind == ReleaseApprovalKindEnum.Version) dryRun = await DryRunAsync(asked.ReleaseId).ConfigureAwait(false);
                return asked;
            }, card =>
            {
                if (card == null) return;
                if (card.State == ReleaseApprovalStateEnum.Open)
                {
                    ask(card, dryRun);
                    return;
                }

                ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "This question is answered already.");
                answered?.Invoke();
            }, "The details could not be loaded.");
        }

        private string Forever(ReleaseApproval card, bool withdraw)
        {
            string note = PublishingText.Permanence(_Context.Loc, card.PermanenceNote);
            if (withdraw) return note;
            return _Context.Loc.T("A published version cannot be called back.") + (note.Length > 0 ? "\n" + note : "");
        }

        private string Intro(ReleaseApproval card, bool withdraw, bool dryRun, string current, string proposed)
        {
            List<ReleaseApprovalLine> packages = card.Lines.Where(l => l.Kind == ReleaseApprovalLineKindEnum.Package).ToList();
            List<string> lines = new List<string>();
            if (withdraw) lines.Add(_Context.Loc.T("Withdraw {{version}}.", LocalizationArgs.Of("version", current)) + " " + (card.Reason ?? ""));
            else
            {
                int breaking = card.Lines.Count(l => l.Kind == ReleaseApprovalLineKindEnum.Breaking);
                lines.Add((current.Length == 0 ? _Context.Loc.T("First release") : current) + " -> " + proposed + (breaking > 0 ? "   " + _Context.Loc.T("Breaking changes") + ": " + _Context.Loc.FormatNumber(breaking) : ""));
            }

            // A long list would push the fields off a small screen; the whole of it is on the card.
            int shown = packages.Count > 2 ? 1 : packages.Count;
            foreach (ReleaseApprovalLine package in packages.Take(shown)) lines.Add("- " + package.Label + ": " + package.Detail);
            if (packages.Count > shown) lines.Add(_Context.Loc.T("And {{count}} more.", LocalizationArgs.Of("count", packages.Count - shown)));
            lines.Add(dryRun ? _Context.Loc.T("This is a dry run. It builds and checks, publishes nothing and makes no tag.") : "! " + Forever(card, withdraw));
            return String.Join("\n", lines);
        }

        #endregion
    }
}
