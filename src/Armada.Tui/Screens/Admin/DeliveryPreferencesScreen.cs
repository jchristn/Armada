namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What reaches the person, when, and when it stays quiet: one choice for each group of Needs You, quiet hours, and
    /// exceptions for single kinds. Not thread-safe; use on the UI thread.
    /// </summary>
    public class DeliveryPreferencesScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Header.
        /// </summary>
        public ScreenHeader Header { get; } = new ScreenHeader("What reaches you", "What Armada sends to your phone, and when it stays quiet. Needs You shows everything in any case.");

        /// <summary>
        /// The form, hidden until the choices are read.
        /// </summary>
        public FormView Form { get; private set; }

        /// <summary>
        /// The choice for each group of Needs You.
        /// </summary>
        public Dictionary<InboxTierEnum, SelectField<string>> Tiers { get; } = new Dictionary<InboxTierEnum, SelectField<string>>();

        /// <summary>
        /// The choice for each kind, empty for the one of its group.
        /// </summary>
        public Dictionary<string, SelectField<string>> Kinds { get; } = new Dictionary<string, SelectField<string>>(StringComparer.Ordinal);

        /// <summary>
        /// Quiet hours on or off.
        /// </summary>
        public ToggleField Quiet { get; private set; }

        /// <summary>
        /// Start of the quiet hours.
        /// </summary>
        public InputField Start { get; private set; }

        /// <summary>
        /// End of the quiet hours.
        /// </summary>
        public InputField End { get; private set; }

        /// <summary>
        /// Time zone of the quiet hours.
        /// </summary>
        public InputField Zone { get; private set; }

        /// <summary>
        /// Whether decisions break the quiet hours.
        /// </summary>
        public ToggleField Break { get; private set; }

        #endregion

        #region Private-Members

        private DeliveryPreferences? _Stored = null;
        private bool _Saving = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public DeliveryPreferencesScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Header.AddButton("Refresh", Load, "F5");
            AddFixed(Header, w => Header.HeightFor(w));
            FormFields fields = new FormFields(context);
            Form = fields.Form;
            Form.AddSection("Send it to your phone?");
            List<SelectOption<string>> modes = fields.Options<DeliveryModeEnum>(Mode);
            foreach (InboxTierEnum tier in Enum.GetValues<InboxTierEnum>()) Tiers[tier] = fields.Choose(Tier(tier), nameof(DeliveryModeEnum.PushNow), modes);
            Form.AddSection("Quiet hours");
            Quiet = fields.Toggle("Quiet hours", false, "Nothing is sent in these hours; it waits in Needs You");
            Start = fields.Line("From", "22:00");
            End = fields.Line("Until", "07:00");
            Zone = fields.Line("Time zone", "UTC", "A name such as Europe/Paris.");
            Break = fields.Toggle("Decisions come through", false, "What work waits on reaches you in quiet hours too");
            Form.AddSection("Exceptions");
            List<SelectOption<string>> own = new List<SelectOption<string>> { fields.Option("", "Like its group") };
            own.AddRange(modes);
            foreach (InboxKind kind in InboxKindCatalog.All) Kinds[kind.Name] = fields.Choose(Kind(kind.Name), "", own);
            Quiet.ValueChanged += (s, e) => Follow();
            Form.SaveButton.Label = "Save";
            Form.DiscardButton.Label = "Discard";
            Form.SaveRequested += (s, e) => Save();
            Form.DiscardRequested += (s, e) => { if (_Stored != null) Fill(_Stored); };
            Form.Visible = false;
            AddFill(Form);
            Banner = context.Loc.T("Loading...");
            BannerStyle = t => t.Muted;
            Load();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// How something reaches the person.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>English label.</returns>
        public static string Mode(DeliveryModeEnum mode)
        {
            return mode == DeliveryModeEnum.PushNow ? "At once" : mode == DeliveryModeEnum.HeldForBrief ? "Keep it for the brief" : "Only show it in Armada";
        }

        /// <summary>
        /// A group of Needs You.
        /// </summary>
        /// <param name="tier">Tier.</param>
        /// <returns>English label.</returns>
        public static string Tier(InboxTierEnum tier)
        {
            return tier == InboxTierEnum.Decision ? "Decisions work waits on" : tier == InboxTierEnum.Problem ? "Problems that stopped work" : "Good to know";
        }

        /// <summary>
        /// A kind of Needs You.
        /// </summary>
        /// <param name="kind">Kind name.</param>
        /// <returns>English label.</returns>
        public static string Kind(string kind)
        {
            switch (kind)
            {
                case InboxItemKinds.Review: return "Mission review";
                case InboxItemKinds.LandingFailed: return "Failed landing";
                case InboxItemKinds.Failed: return "Failed mission";
                case InboxItemKinds.StalledCaptain: return "Stalled captain";
                case InboxItemKinds.MergeFailed: return "Failed merge";
                case InboxItemKinds.DeploymentApproval: return "Deployment approval";
                case InboxItemKinds.DeploymentFailed: return "Failed deployment";
                case InboxItemKinds.Proposal: return "Proposal";
                case InboxItemKinds.CliPermission: return "CLI permission";
                case InboxItemKinds.ModelAlert: return "Model alert";
                case InboxItemKinds.BackgroundJobFailed: return "Failed job";
                case InboxItemKinds.SelectionBlocked: return "No captain free";
                case InboxItemKinds.TurnWaiting: return "Unanswered message";
                case InboxItemKinds.WakeAttention: return "Wake needs you";
                default: return kind;
            }
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return () => { if (_Stored == null || !Form.IsDirty) Load(); };
        }

        /// <summary>
        /// Check the choices and store them.
        /// </summary>
        public void Save()
        {
            if (_Stored == null || _Saving) return;
            string? problem = Problem();
            if (problem != null)
            {
                Say(Context.Loc.T(problem), true);
                return;
            }

            DeliveryPreferences wanted = new DeliveryPreferences { UserId = _Stored.UserId };
            foreach (KeyValuePair<InboxTierEnum, SelectField<string>> field in Tiers)
            {
                DeliveryModeEnum mode = Enum.Parse<DeliveryModeEnum>(field.Value.Value!);
                DeliveryTierPreference? before = _Stored.Tiers.Find(t => t.Tier == field.Key);
                // A choice nobody made stays Armada's own, so that a later change of it still applies.
                wanted.Tiers.Add(new DeliveryTierPreference { Tier = field.Key, Mode = mode, IsDefault = before?.IsDefault == true && before.Mode == mode });
            }

            foreach (KeyValuePair<string, SelectField<string>> field in Kinds.Where(k => !String.IsNullOrEmpty(k.Value.Value)))
                wanted.Kinds.Add(new DeliveryKindPreference { Kind = field.Key, Mode = Enum.Parse<DeliveryModeEnum>(field.Value.Value!) });
            if (Quiet.Value) wanted.QuietHours = new QuietHours { Start = Start.Value.Trim(), End = End.Value.Trim(), TimeZone = Zone.Value.Trim(), FirstTierBreaks = Break.Value };
            _Saving = true;
            ScreenOps.Run(Context, () => Context.Client.Inbox.SetPreferencesAsync(wanted), stored =>
            {
                _Saving = false;
                Fill(stored ?? wanted);
                ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Saved.");
            }, "The change could not be saved.", _ => _Saving = false);
        }

        #endregion

        #region Private-Methods

        private void Load()
        {
            ScreenOps.Run(Context, () => Context.Client.Inbox.GetPreferencesAsync(), stored => { if (_Stored == null || !Form.IsDirty) Fill(stored ?? new DeliveryPreferences()); }, "The details could not be loaded.", ex => Say(Context.Loc.T("The details could not be loaded.") + " " + ex.Message, true));
        }

        private void Fill(DeliveryPreferences stored)
        {
            bool first = _Stored == null;
            _Stored = stored;
            Say("", false);
            foreach (DeliveryTierPreference tier in stored.Tiers) Tiers[tier.Tier].SetValue(tier.Mode.ToString());
            foreach (KeyValuePair<string, SelectField<string>> field in Kinds) field.Value.SetValue(stored.Kinds.Find(k => k.Kind == field.Key)?.Mode.ToString() ?? "");
            QuietHours hours = stored.QuietHours ?? new QuietHours { TimeZone = LocalZone() };
            Quiet.SetValue(stored.QuietHours != null, false);
            Start.Value = hours.Start;
            End.Value = hours.End;
            Zone.Value = hours.TimeZone;
            Break.SetValue(hours.FirstTierBreaks, false);
            Follow();
            Form.Visible = true;
            Form.MarkClean();
            if (!first) return;
            Scope.Focus(Form);
            Form.Scope.FocusFirst();
        }

        private void Follow()
        {
            Start.Visible = Quiet.Value;
            End.Visible = Quiet.Value;
            Zone.Visible = Quiet.Value;
            Break.Visible = Quiet.Value;
        }

        private string? Problem()
        {
            if (!Quiet.Value) return null;
            if (!IsTime(Start.Value) || !IsTime(End.Value)) return "Enter the quiet hours as times such as 22:00 and 07:00.";
            if (Start.Value.Trim() == End.Value.Trim()) return "Quiet hours need a start and an end that differ.";
            return TimeZoneInfo.TryFindSystemTimeZoneById(Zone.Value.Trim(), out _) ? null : "This time zone is not known. Use a name such as Europe/Paris or UTC.";
        }

        private void Say(string text, bool wrong)
        {
            Banner = text;
            BannerStyle = wrong ? t => t.Error : t => t.Muted;
        }

        private static bool IsTime(string text)
        {
            return TimeSpan.TryParseExact(text.Trim(), "hh\\:mm", CultureInfo.InvariantCulture, out TimeSpan time) && time.TotalHours < 24;
        }

        private static string LocalZone()
        {
            string id = TimeZoneInfo.Local.Id;
            return TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out string? iana) ? iana : id;
        }

        #endregion
    }
}
