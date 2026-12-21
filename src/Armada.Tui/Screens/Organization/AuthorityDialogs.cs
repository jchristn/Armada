namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.ChatSetup;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Giving an employee a permission and taking it back. Giving one asks what, where and until when, reads what it means from
    /// the server, and then asks for a confirmation. Use on the UI loop thread.
    /// </summary>
    public class AuthorityDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public AuthorityDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open the form.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="name">Its name.</param>
        /// <param name="kind">Permission filled in.</param>
        /// <param name="everywhere">Fill in every vessel.</param>
        /// <param name="granted">Called on the UI loop after the grant, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        public FormModal Grant(string employeeId, string name, AuthorityKindEnum kind = AuthorityKindEnum.Dispatch, bool everywhere = false, Action? granted = null)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            FormView form = new FormView();
            SelectField<string> what = form.AddField("Permission", new SelectField<string>());
            what.ModalHost = _Context.Modals;
            what.PickerTitle = "What may it do without asking?";
            what.Options = PermissionText.Grantable.Select(k => new SelectOption<string>(k.ToString(), _Context.Loc.T(PermissionText.Name(k)), _Context.Loc.T(PermissionText.Detail(k)))).ToList();
            what.SetValue(kind.ToString());
            SelectField<string> place = form.AddField("Where may it work?", new SelectField<string>());
            place.ModalHost = _Context.Modals;
            place.PickerTitle = "Where may it work?";
            place.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("chosen", _Context.Loc.T("Only where I choose")),
                new SelectOption<string>("any", _Context.Loc.T("Everywhere, repositories added later included"))
            };
            place.SetValue(everywhere ? "any" : "chosen");
            MultiSelectField<string> vessels = form.AddField("Vessels (repositories)", new MultiSelectField<string>());
            vessels.ModalHost = _Context.Modals;
            vessels.PickerTitle = "Vessels (repositories)";
            vessels.Placeholder = "None";
            MultiSelectField<string> fleets = form.AddField("Fleets (groups of repositories)", new MultiSelectField<string>());
            fleets.ModalHost = _Context.Modals;
            fleets.PickerTitle = "Fleets (groups of repositories)";
            fleets.Placeholder = "None";
            MultiSelectField<string> channels = form.AddField("In which channels?", new MultiSelectField<string>());
            channels.ModalHost = _Context.Modals;
            channels.PickerTitle = "In which channels?";
            channels.Placeholder = "None";
            InputField rate = form.AddField("Posts an hour", new InputField(), "The most in each channel. Empty: as often as the limits of a channel allow.");
            InputField headcount = form.AddField("How many employees may it have?", new InputField { Value = "5" });
            UntilField until = form.AddField("Until", new UntilField(_Context));
            ToggleField delegable = form.AddField("Pass it on", new ToggleField(false, "It may give this to employees below it"));
            InputField reason = form.AddField("Reason (optional)", new InputField());

            void Arrange()
            {
                AuthorityKindEnum chosen = Enum.Parse<AuthorityKindEnum>(what.Value!);
                place.Visible = ExecutiveDraft.HasPlace(chosen);
                vessels.Visible = place.Visible && place.Value != "any";
                fleets.Visible = vessels.Visible;
                channels.Visible = chosen == AuthorityKindEnum.UseChat;
                rate.Visible = channels.Visible;
                headcount.Visible = chosen == AuthorityKindEnum.Hire;
            }

            what.ValueChanged += (s, e) => Arrange();
            place.ValueChanged += (s, e) => Arrange();
            Arrange();
            ScreenOps.Quiet(_Context, () => EntityLookups.VesselsAsync(_Context.Client), rows => vessels.Options = rows.Select(v => new SelectOption<string>(v.Id, v.Name)).ToList());
            ScreenOps.Quiet(_Context, () => EntityLookups.FleetsAsync(_Context.Client), rows => fleets.Options = rows.Select(f => new SelectOption<string>(f.Id, f.Name)).ToList());
            ScreenOps.Quiet(_Context, () => ChatDialogs.SpeakableAsync(_Context), options => channels.Options = options);
            form.MarkClean();
            form.Scope.FocusFirst();

            AuthorityGrantRequest request = new AuthorityGrantRequest();
            AuthorityPreview? preview = null;
            FormModal modal = new FormModal("Give a permission", form, _Context, "Continue") { Intro = name };
            modal.SubmitAsync = async () =>
            {
                AuthorityKindEnum chosen = Enum.Parse<AuthorityKindEnum>(what.Value!);
                bool any = place.Value == "any";
                if (ExecutiveDraft.HasPlace(chosen) && !any && vessels.Values.Count + fleets.Values.Count == 0) return "Choose where it may work: a fleet, a vessel, or all of them.";
                int count = Int32.TryParse(headcount.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int typed) ? typed : 0;
                if (chosen == AuthorityKindEnum.Hire && count < 1) return "Enter how many employees it may have, as a number of 1 or more.";
                if (channels.Visible && channels.Options.Count == 0) return "No channel is linked where only your own people read. Link one first, under Settings > Integrations > Chat.";
                if (channels.Visible && channels.Values.Count == 0) return "Choose a channel.";
                int posts = Int32.TryParse(rate.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int often) ? often : 0;
                if (channels.Visible && rate.Value.Trim().Length > 0 && posts < 1) return "Enter how many posts an hour it may make, as a number of 1 or more.";
                request = ExecutiveDraft.Grant(chosen, count);
                if (channels.Visible)
                {
                    request.Scopes = channels.Values.Select(v => new AuthorityScope(AuthorityScopeKindEnum.Channel, v)).ToList();
                    request.RatePerHour = posts > 0 ? posts : null;
                }

                if (ExecutiveDraft.HasPlace(chosen)) request.Scopes = ExecutiveDraft.Places(any, fleets.Values, vessels.Values);
                request.Delegable = delegable.Value;
                request.ExpiresUtc = until.ExpiresUtc();
                request.Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim();
                preview = await _Context.Client.Authority.PreviewAsync(employeeId, new AuthorityPreviewRequest { Drafts = new List<AuthorityGrantRequest> { request } }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                Confirm(employeeId, name, request, preview, until.Describe(), granted);
            });
            return modal;
        }

        /// <summary>
        /// Take a permission back, after a confirmation.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="itemId">Permission.</param>
        /// <param name="what">What it allows, translated.</param>
        /// <param name="revoked">Called on the UI loop afterwards, or null.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null or empty.</exception>
        public ConfirmDialog Revoke(string employeeId, string itemId, string what, Action? revoked = null)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrEmpty(itemId)) throw new ArgumentNullException(nameof(itemId));
            return _Context.Confirm("Take back this permission?", what + "\n" + _Context.Loc.T("It asks before it does this again."), () =>
                ScreenOps.Run(_Context, () => _Context.Client.Authority.RevokeAsync(employeeId, itemId), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The permission was taken back.");
                    revoked?.Invoke();
                }, "The permission could not be taken back."), "Take back");
        }

        #endregion

        #region Private-Methods

        private void Confirm(string employeeId, string name, AuthorityGrantRequest request, AuthorityPreview? preview, string until, Action? granted)
        {
            AuthorityPreviewLine? line = preview?.Lines.FirstOrDefault(l => l.Kind == request.Kind);
            string limits = line != null ? AuthorityPreviewText.Limits(_Context.Loc, line) : "";
            string message = name + ": " + _Context.Loc.T(PermissionText.Name(request.Kind!.Value)) + ".\n"
                + (limits.Length > 0 ? limits + "\n" : "") + _Context.Loc.T("Until") + ": " + until + "\n"
                + _Context.Loc.T("It does this without asking you from now on.") + Containment(preview?.Containment);
            _Context.Confirm("Give this permission?", message, () => ScreenOps.Run(_Context, () => _Context.Client.Authority.GrantAsync(employeeId, request), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The permission was given.");
                granted?.Invoke();
            }, "The permission could not be given."), "Give");
        }

        // What the level in use protects, and the advice when the grant should wait for a separate account (AG-2.10).
        private string Containment(ContainmentStatement? containment)
        {
            if (containment == null) return "";
            string text = "\n\n" + _Context.Loc.T("What protects your computer") + ": " + ServerWords.Say(_Context.Loc, containment.ProtectsKey, null, containment.Protects);
            if (!String.IsNullOrEmpty(containment.Recommendation)) text += "\n" + ServerWords.Say(_Context.Loc, containment.RecommendationKey, null, containment.Recommendation);
            return text;
        }

        #endregion
    }
}
