namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What can be done with a stored token: see it again for a short time after a reason, see who did so, and lend it the
    /// approvals its agent may give. Use on the UI loop thread.
    /// </summary>
    public class TokenDialogs
    {
        #region Public-Members

        /// <summary>
        /// How long a shown token stays on the screen.
        /// </summary>
        public TimeSpan ShownFor { get; set; } = TimeSpan.FromSeconds(30);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public TokenDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// What a kind of approval lets the agent do, in English.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Label.</returns>
        public static string ApprovalLabel(LendableApprovalEnum kind)
        {
            switch (kind)
            {
                case LendableApprovalEnum.Deployment: return "Approve deployments";
                case LendableApprovalEnum.MissionReview: return "Approve mission reviews";
                case LendableApprovalEnum.CommandRequest: return "Allow single commands";
                default: return "Approve proposals";
            }
        }

        /// <summary>
        /// Ask why a token is shown again, then show it until it closes by itself. The value is kept nowhere else.
        /// </summary>
        /// <param name="credential">Credential.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="credential"/> is null.</exception>
        public FormModal Reveal(Credential credential)
        {
            ArgumentNullException.ThrowIfNull(credential);
            FormView form = new FormView();
            InputField reason = form.AddField("Reason", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            string value = "";
            FormModal modal = new FormModal("Show token", form, _Context, "Show token")
            {
                SubmitOnEnter = true,
                Intro = NameOf(credential) + "\n" + _Context.Loc.T("The Admiral records who looked, when and why. Administrators see the list of reveals.")
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(reason.Value)) return "A reason is required.";
                value = (await _Context.Client.Credentials.RevealAsync(credential.Id, reason.Value.Trim()).ConfigureAwait(false))?.BearerToken ?? "";
                return value.Length > 0 ? null : "The token could not be shown.";
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) ShowValue(value);
                value = "";
            });
            return modal;
        }

        /// <summary>
        /// List who saw which token again, newest first.
        /// </summary>
        /// <param name="userName">Name of a user by id.</param>
        /// <param name="tokenName">Name of a token by id.</param>
        /// <returns>The list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ViewerModal Reveals(Func<string, string> userName, Func<string, string> tokenName)
        {
            ArgumentNullException.ThrowIfNull(userName);
            ArgumentNullException.ThrowIfNull(tokenName);
            ArmadaGrid<Reveal> grid = new ArmadaGrid<Reveal>(r => r.Id) { MultiSelect = false, Dispatcher = _Context.Dispatcher, ModalHost = _Context.Modals };
            grid.EmptyText = "No token was shown again yet.";
            grid.AddColumn(new GridColumn<Reveal>("createdUtc", "Time", r => ScreenOps.Relative(_Context, r.CreatedUtc)) { Width = 10 });
            grid.AddColumn(new GridColumn<Reveal>("by", "Shown to", r => userName(r.RevealedByUserId)) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("token", "Token", r => tokenName(r.SubjectId)) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("owner", "Owner", r => String.IsNullOrEmpty(r.OwnerUserId) ? "-" : userName(r.OwnerUserId)) { Weight = 2, MinWidth = 12 });
            grid.AddColumn(new GridColumn<Reveal>("reason", "Reason", r => r.Reason) { Weight = 3, MinWidth = 14, Primary = true });
            grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<Reveal>? page = await _Context.Client.Credentials.EnumerateRevealsAsync(paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<Reveal>() : new GridPage<Reveal>(page.Objects, page.TotalRecords);
            };
            ViewerModal modal = new ViewerModal("Reveals", grid, _Context.Loc, _Context.Theme.Current);
            _Context.Modals.Show(modal);
            grid.Reload();
            return modal;
        }

        /// <summary>
        /// The approvals lent to the agent that uses a token: choose one to take back, or lend another.
        /// </summary>
        /// <param name="credential">Credential of an agent.</param>
        /// <param name="vessels">Vessels.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Lent(Credential credential, IReadOnlyList<Vessel> vessels)
        {
            ArgumentNullException.ThrowIfNull(credential);
            ArgumentNullException.ThrowIfNull(vessels);
            ScreenOps.Run(_Context, () => _Context.Client.Credentials.GetApprovalsAsync(credential.Id), lent =>
            {
                List<LentApproval> approvals = lent?.Approvals ?? new List<LentApproval>();
                List<ActionMenuItem> items = new List<ActionMenuItem>();
                foreach (LentApproval approval in approvals)
                {
                    LentApproval chosen = approval;
                    string used = chosen.LastUsedUtc.HasValue ? ScreenOps.Relative(_Context, chosen.LastUsedUtc) : _Context.Loc.T("Never");
                    items.Add(new ActionMenuItem(_Context.Loc.T("Take back") + ": " + Describe(chosen, vessels) + " (" + _Context.Loc.T("Last used") + ": " + used + ")", () => Save(credential, approvals.Where(a => !ReferenceEquals(a, chosen)).ToList())));
                }

                items.Add(new ActionMenuItem("Lend approvals", () => Lend(credential, approvals, vessels)));
                ActionMenu.Show(_Context.Modals, _Context.Loc.T("Approvals lent to {{name}}", LocalizationArgs.Of("name", NameOf(credential))), items, _Context.Loc, _Context.Theme.Current);
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// Lend one more approval.
        /// </summary>
        /// <param name="credential">Credential of an agent.</param>
        /// <param name="approvals">What it was lent already.</param>
        /// <param name="vessels">Vessels.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FormModal Lend(Credential credential, IReadOnlyList<LentApproval> approvals, IReadOnlyList<Vessel> vessels)
        {
            ArgumentNullException.ThrowIfNull(credential);
            ArgumentNullException.ThrowIfNull(approvals);
            ArgumentNullException.ThrowIfNull(vessels);
            FormView form = new FormView();
            SelectField<string> kind = form.AddField("Approval", new SelectField<string>());
            kind.ModalHost = _Context.Modals;
            kind.PickerTitle = "Approval";
            kind.Options = Enum.GetValues<LendableApprovalEnum>().Select(k => new SelectOption<string>(k.ToString(), _Context.Loc.T(ApprovalLabel(k)))).ToList();
            kind.SetValue(LendableApprovalEnum.Proposal.ToString());
            SelectField<string> vessel = form.AddField("Vessel", new SelectField<string>());
            vessel.ModalHost = _Context.Modals;
            vessel.PickerTitle = "Vessel";
            vessel.Options = new List<SelectOption<string>> { new SelectOption<string>("", _Context.Loc.T("Every vessel")) };
            vessel.Options.AddRange(vessels.Select(v => new SelectOption<string>(v.Id, v.Name)));
            vessel.SetValue("");
            UntilField until = form.AddField("Until", new UntilField(_Context));
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal(_Context.Loc.T("Approvals lent to {{name}}", LocalizationArgs.Of("name", NameOf(credential))), form, _Context, "Lend")
            {
                Intro = _Context.Loc.T("The agent that uses this token can give these approvals in your name."),
                Submit = () => null
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                LentApproval added = new LentApproval { Kind = Enum.Parse<LendableApprovalEnum>(kind.Value!), VesselId = String.IsNullOrEmpty(vessel.Value) ? null : vessel.Value, ExpiresUtc = until.ExpiresUtc() };
                Dictionary<string, object?> args = LocalizationArgs.Of("name", NameOf(credential), "approval", _Context.Loc.T(ApprovalLabel(added.Kind)));
                args["vessel"] = PlaceOf(added.VesselId, vessels);
                args["until"] = until.Describe();
                _Context.Confirm("Lend this approval?", _Context.Loc.T("The agent that uses {{name}} will do this without asking you. {{approval}}. Where: {{vessel}}. Until: {{until}}.", args), () =>
                    Save(credential, approvals.Where(a => a.Kind != added.Kind || a.VesselId != added.VesselId).Append(added).ToList()), "Lend");
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private static string NameOf(Credential credential)
        {
            return String.IsNullOrEmpty(credential.Name) ? credential.Id : credential.Name;
        }

        private string PlaceOf(string? vesselId, IReadOnlyList<Vessel> vessels)
        {
            return String.IsNullOrEmpty(vesselId) ? _Context.Loc.T("Every vessel") : vessels.FirstOrDefault(v => v.Id == vesselId)?.Name ?? vesselId;
        }

        private string Describe(LentApproval approval, IReadOnlyList<Vessel> vessels)
        {
            string until = approval.ExpiresUtc.HasValue ? _Context.Loc.FormatDateTime(approval.ExpiresUtc.Value) : _Context.Loc.T("Until you take it back");
            return _Context.Loc.T(ApprovalLabel(approval.Kind)) + ", " + PlaceOf(approval.VesselId, vessels) + ", " + until;
        }

        private void Save(Credential credential, List<LentApproval> approvals)
        {
            LentApprovals body = new LentApprovals { CredentialId = credential.Id, Approvals = approvals };
            ScreenOps.Run(_Context, () => _Context.Client.Credentials.UpdateApprovalsAsync(credential.Id, body),
                _ => ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved."), "The change could not be saved.");
        }

        private void ShowValue(string value)
        {
            string text = _Context.Loc.T("Whoever has this value can act as its owner. Share it only over a safe channel.") + "\n\n" + value + "\n\n"
                + _Context.Loc.T("This closes by itself after {{seconds}} seconds.", LocalizationArgs.Of("seconds", (int)ShownFor.TotalSeconds));
            ViewerModal viewer = ScreenOps.ShowViewer(_Context, "Token", new JsonOrTextViewer(text), value, "Token");
            _ = Task.Run(async () =>
            {
                await Task.Delay(ShownFor).ConfigureAwait(false);
                _Context.Dispatcher.Post(() => {
                    viewer.RequestClose(null);
                    _Context.App.Modals.RemoveClosed();
                });
            });
        }

        #endregion
    }
}
