namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Triggers;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Dialogs that set up, try, turn off and delete a trigger. Nothing is saved before the person read what will start,
    /// for whom and with which permissions. Not thread-safe; use on the UI thread.
    /// </summary>
    public class TriggerDialogs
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
        public TriggerDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the choices, then ask for a new trigger or for changes to one.
        /// </summary>
        /// <param name="trigger">Trigger to change, or null for a new one.</param>
        /// <param name="saved">Called with the trigger once it is stored.</param>
        public void Open(Trigger? trigger = null, Action<Trigger>? saved = null)
        {
            ScreenOps.Run(_Context, () => StandingOrderLookups.ChoicesAsync(_Context.Client), choices => Open(trigger, choices, saved), "The list could not be loaded.");
        }

        /// <summary>
        /// Ask for a new trigger, or for changes to one.
        /// </summary>
        /// <param name="trigger">Trigger to change, or null for a new one.</param>
        /// <param name="choices">What the form offers.</param>
        /// <param name="saved">Called with the trigger once it is stored.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="choices"/> is null.</exception>
        public FormModal Open(Trigger? trigger, WorkChoices choices, Action<Trigger>? saved = null)
        {
            ArgumentNullException.ThrowIfNull(choices);
            Trigger now = trigger ?? new Trigger { Kind = TriggerKindEnum.GitHub };
            FormFields fields = new FormFields(_Context);
            InputField name = fields.Line("Name", now.Name);
            // The kind never changes once the trigger exists.
            SelectField<string>? kind = trigger != null ? null : fields.Choose("What should it listen to?", now.Kind.ToString(), fields.Options<TriggerKindEnum>(TriggerText.Kind, TriggerText.KindMeaning));
            MultiSelectField<string> deliveries = fields.ChooseMany("Which GitHub events?", now.Kind == TriggerKindEnum.GitHub ? now.EventTypes : null, TriggerDeliveryReader.GitHubEvents.Select(e => new SelectOption<string>(e, e)));
            deliveries.Placeholder = "All of them";
            InputField events = fields.Line("Which Armada events?", now.Kind == TriggerKindEnum.Event ? String.Join(", ", now.EventTypes) : "", "Such as mission.failed or pool.*, with commas between them.");
            InputField repository = fields.Line("Only this repository (optional)", now.Kind == TriggerKindEnum.GitHub ? now.Filter : "", null, "owner/name");
            SelectField<string> about = fields.Choose("Only about this vessel", now.Kind == TriggerKindEnum.Event ? now.Filter : "", new[] { fields.Option("", "Any vessel") }.Concat(Vessels(choices)));
            SelectField<string> channel = fields.Choose("Which channel?", now.ChatLinkId, choices.Channels.Select(l => new SelectOption<string>(l.Id, ChatSetup.ChatWords.Channel(_Context.Loc, l.ChannelId, l.ChannelName), choices.Employees.Find(e => e.Id == l.EmployeeId)?.Name ?? "")),
                choices.Channels.Count == 0 ? "No channel is linked to talk to an executive. Link one first." : null);
            SelectField<string> sender = fields.Choose("Only from this person (optional)", now.ChatSender ?? "", Senders(now.ChatSender, Array.Empty<UserMaster>()));
            InputField words = fields.Line("Only with one of these words (optional)", now.Kind == TriggerKindEnum.Chat ? now.Filter : "", "With commas between them, such as: outage, server down");
            List<SelectOption<string>> targets = fields.Options<TriggerTargetKindEnum>(TriggerText.Target);
            SelectField<string> target = fields.Choose("What should it do?", now.TargetKind.ToString(), targets);
            bool targetsForChat = false;
            SelectField<string> intake = fields.Choose("With each delivery", (now.IntakeAction ?? TriggerIntakeActionEnum.CreateObjective).ToString(), fields.Options<TriggerIntakeActionEnum>(TriggerText.Intake));
            SelectField<string> order = fields.Choose("Standing order", now.StandingOrderId, choices.Orders.Select(o => new SelectOption<string>(o.Id, o.Definition.Title, o.EmployeeName ?? "")));
            SelectField<string> employee = fields.Choose("Employee", now.EmployeeId, choices.Employees.Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")), "The work runs as this employee.");
            WorkerChoice stands = WorkerChoice.Of(now.PipelineId, now.WorkEmployeeId, now.WorkDuty);
            SelectField<string> worker = fields.Choose("Who does the work", stands.Value, WorkerChoice.Options(_Context.Loc.T, choices.Employees, choices.Pipelines.Select(p => new SelectOption<string>(p.Id, p.Name)), stands), WorkerChoice.Hint);
            SelectField<string> vessel = fields.Choose("Vessel", now.VesselId, new[] { fields.Option("", "None") }.Concat(Vessels(choices)));
            TextAreaField labels = fields.Area("Labels that set a kind or priority (optional)", TriggerText.Labels(now.LabelMappings), 2, "One a line, such as: urgent = Bug, P0");
            MultiSelectField<string> may = fields.ChooseMany("What may the work do without asking?", now.AuthorityKinds.Select(k => k.ToString()),
                PermissionText.Grantable.Select(k => fields.Option(k.ToString(), PermissionText.Name(k), PermissionText.Detail(k))), "Only permissions the employee already has.");
            may.Placeholder = "Nothing";
            InputField rate = fields.Line("Deliveries a minute", now.RatePerMinute.ToString(CultureInfo.InvariantCulture));

            TriggerKindEnum Kind() => kind == null ? now.Kind : Enum.Parse<TriggerKindEnum>(kind.Value ?? nameof(TriggerKindEnum.Webhook));
            TriggerTargetKindEnum Target() => Enum.Parse<TriggerTargetKindEnum>(target.Value ?? nameof(TriggerTargetKindEnum.Employee));
            void Follow()
            {
                // A message dispatches no pipeline by itself, so a chat trigger does not offer one.
                if (targetsForChat != (Kind() == TriggerKindEnum.Chat))
                {
                    targetsForChat = !targetsForChat;
                    string was = target.Value ?? nameof(TriggerTargetKindEnum.Employee);
                    target.Options = targetsForChat ? targets.Where(o => o.Value != nameof(TriggerTargetKindEnum.Pipeline)).ToList() : targets;
                    target.SetValue(targetsForChat && was == nameof(TriggerTargetKindEnum.Pipeline) ? nameof(TriggerTargetKindEnum.Employee) : was);
                }

                deliveries.Visible = Kind() == TriggerKindEnum.GitHub;
                repository.Visible = Kind() == TriggerKindEnum.GitHub;
                events.Visible = Kind() == TriggerKindEnum.Event;
                about.Visible = Kind() == TriggerKindEnum.Event;
                channel.Visible = Kind() == TriggerKindEnum.Chat;
                sender.Visible = Kind() == TriggerKindEnum.Chat;
                words.Visible = Kind() == TriggerKindEnum.Chat;
                intake.Visible = Target() == TriggerTargetKindEnum.IntakeRule;
                order.Visible = Target() == TriggerTargetKindEnum.StandingOrder;
                employee.Visible = Target() != TriggerTargetKindEnum.StandingOrder;
                worker.Visible = Target() == TriggerTargetKindEnum.Pipeline;
                vessel.Visible = Target() == TriggerTargetKindEnum.Pipeline || Target() == TriggerTargetKindEnum.IntakeRule;
                labels.Visible = Kind() == TriggerKindEnum.GitHub && Target() == TriggerTargetKindEnum.IntakeRule && intake.Value == nameof(TriggerIntakeActionEnum.CreateObjective);
            }

            foreach (SelectField<string>? field in new SelectField<string>?[] { kind, target, intake })
                if (field != null) field.ValueChanged += (s, e) => Follow();
            Follow();

            TriggerWriteRequest request = new TriggerWriteRequest();
            FormModal modal = fields.Dialog(trigger == null ? "New trigger" : "Change the trigger", "Continue", _Context.Loc.T("A trigger starts work when something happens outside a person's request."));
            modal.Submit = () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                List<string> types = Kind() == TriggerKindEnum.GitHub ? deliveries.Values.ToList() : Kind() == TriggerKindEnum.Event ? EntityUi.SplitLines(events.Value) : new List<string>();
                if (Kind() == TriggerKindEnum.Event && types.Count == 0) return "Name at least one Armada event, such as mission.failed.";
                if (Kind() == TriggerKindEnum.Chat && String.IsNullOrEmpty(channel.Value)) return choices.Channels.Count == 0 ? "No channel is linked to talk to an executive. Link one first." : "Choose the channel.";
                if (Kind() == TriggerKindEnum.Chat && Target() == TriggerTargetKindEnum.Pipeline) return "A message dispatches no pipeline by itself. Wake an employee, who decides what to do.";
                StandingOrder? wakes = Target() == TriggerTargetKindEnum.StandingOrder ? choices.Orders.Find(o => o.Id == order.Value) : null;
                if (Target() == TriggerTargetKindEnum.StandingOrder && wakes == null) return "Choose the standing order it wakes.";
                if (wakes == null && String.IsNullOrEmpty(employee.Value)) return "Choose an employee.";
                if (Target() == TriggerTargetKindEnum.Pipeline && (String.IsNullOrEmpty(worker.Value) || String.IsNullOrEmpty(vessel.Value))) return "Choose who does the work and the vessel.";
                WorkerChoice does = WorkerChoice.Read(worker.Visible ? worker.Value : "");
                TriggerIntakeActionEnum takes = Enum.Parse<TriggerIntakeActionEnum>(intake.Value ?? nameof(TriggerIntakeActionEnum.CreateObjective));
                if (intake.Visible && takes == TriggerIntakeActionEnum.CreateObjective && Kind() != TriggerKindEnum.GitHub) return "Only GitHub sends issues. Choose what else it does with a delivery.";
                List<TriggerLabelMapping> mappings = TriggerText.ParseLabels(labels.Visible ? labels.Value : "", out string? wrong);
                if (wrong != null) return _Context.Loc.T("\"{{line}}\" does not read as a label and what it sets. Write it like this: urgent = Bug, P0", LocalizationArgs.Of("line", wrong));
                if (!Int32.TryParse(rate.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int perMinute) || perMinute < 1 || perMinute > Trigger.MaxRatePerMinute)
                    return _Context.Loc.T("Deliveries a minute is a whole number from 1 to {{max}}.", LocalizationArgs.Of("max", Trigger.MaxRatePerMinute));
                request = new TriggerWriteRequest
                {
                    Name = name.Value.Trim(),
                    Kind = trigger == null ? Kind() : null,
                    TargetKind = Target(),
                    Employee = wakes?.EmployeeId ?? employee.Value,
                    StandingOrderId = wakes?.Id,
                    Pipeline = worker.Visible ? does.Pipeline : null,
                    WorkEmployee = worker.Visible ? does.Employee : null,
                    WorkDuty = does.Duty,
                    VesselId = vessel.Visible ? vessel.Value : null,
                    IntakeAction = intake.Visible ? takes : null,
                    AuthorityKinds = may.Values.Select(Enum.Parse<AuthorityKindEnum>).ToList(),
                    EventTypes = types,
                    Filter = Kind() == TriggerKindEnum.GitHub ? repository.Value.Trim() : Kind() == TriggerKindEnum.Event ? about.Value ?? "" : Kind() == TriggerKindEnum.Chat ? words.Value.Trim() : null,
                    ChatLinkId = channel.Visible ? channel.Value : null,
                    ChatSender = sender.Visible ? sender.Value ?? "" : null,
                    LabelMappings = mappings,
                    RatePerMinute = perMinute
                };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                _Context.Confirm(trigger == null ? "Create this trigger?" : "Change this trigger?", Summary(Kind(), request, choices), () => Save(trigger, request, saved), trigger == null ? "Create" : "Change|verb");
            });
            ScreenOps.Quiet(_Context, () => ArmadaPaging.ReadWholeAsync(new PagedQuery(), _Context.Client.Users.ListAsync), page =>
            {
                if (page == null) return;
                string? chosen = sender.Value;
                modal.Form.Fill(() =>
                {
                    sender.Options = Senders(now.ChatSender, page.Objects);
                    sender.SetValue(chosen ?? "");
                });
            });
            return modal;
        }

        /// <summary>
        /// Turn a trigger on or off.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="saved">Called once it is done.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="trigger"/> is null.</exception>
        public void Switch(Trigger trigger, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            string message = _Context.Loc.T(trigger.Enabled ? "{{name}} starts nothing until you turn it on again. What arrives is refused and recorded." : "{{name}} starts work again when something arrives.", LocalizationArgs.Of("name", trigger.Name));
            _Context.Confirm(trigger.Enabled ? "Turn this trigger off?" : "Turn this trigger on?", message, () =>
                ScreenOps.Run(_Context, () => _Context.Client.Triggers.UpdateAsync(trigger.Id, new TriggerWriteRequest { Enabled = !trigger.Enabled }), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, trigger.Enabled ? "The trigger is off." : "The trigger is on.");
                    saved?.Invoke();
                }, "The change could not be saved."), trigger.Enabled ? "Turn off" : "Turn on");
        }

        /// <summary>
        /// Make a new signing secret, shown once.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="saved">Called once it is done.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="trigger"/> is null.</exception>
        public ConfirmDialog Rotate(Trigger trigger, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ConfirmDialog confirm = _Context.Confirm("Make a new signing secret?", _Context.Loc.T("The old secret stops working at once. Deliveries are refused until the sender has the new one."), () =>
                ScreenOps.Run(_Context, () => _Context.Client.Triggers.UpdateAsync(trigger.Id, new TriggerWriteRequest { RotateSecret = true }), written =>
                {
                    saved?.Invoke();
                    if (written != null) ShowSecret(written);
                }, "The change could not be saved."), "Make a new one");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Delete a trigger.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="deleted">Called once it is done.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="trigger"/> is null.</exception>
        public ConfirmDialog Delete(Trigger trigger, Action? deleted = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            ConfirmDialog confirm = _Context.Confirm("Delete this trigger?", _Context.Loc.T("{{name}} and its signing secret are deleted. Whatever posts to it gets an error. This cannot be undone.", LocalizationArgs.Of("name", trigger.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.Triggers.DeleteAsync(trigger.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The trigger is deleted.");
                    deleted?.Invoke();
                }, "The trigger could not be deleted."), "Delete");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Try a trigger with a sample: what would start, for whom, and the text the employee would read. Nothing starts
        /// unless the person asks for it.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <param name="fired">Called when the test started work.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="trigger"/> is null.</exception>
        public FormModal Test(Trigger trigger, Action? fired = null)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            FormFields fields = new FormFields(_Context);
            SelectField<string>? delivery = trigger.Kind != TriggerKindEnum.GitHub ? null
                : fields.Choose("GitHub event", trigger.EventTypes.FirstOrDefault() ?? "issues", TriggerDeliveryReader.GitHubEvents.Select(e => new SelectOption<string>(e, e)));
            InputField? eventName = trigger.Kind != TriggerKindEnum.Event ? null : fields.Line("Armada event", trigger.EventTypes.FirstOrDefault(e => !e.Contains('*')) ?? "");
            TextAreaField payload = fields.Area("Payload (optional)", "", 6, "Empty uses a small sample.");
            ToggleField fire = fields.Toggle("Start the work for real", false, "Off only shows what would start");
            TriggerTestResult? tried = null;
            FormModal modal = fields.Dialog("Try the trigger", "Try it", trigger.Name);
            modal.SubmitAsync = async () =>
            {
                tried = await _Context.Client.Triggers.TestAsync(trigger.Id, new TriggerTestRequest
                {
                    Payload = EntityUi.Blank(payload.Value),
                    EventName = delivery?.Value ?? EntityUi.Blank(eventName?.Value),
                    Fire = fire.Value
                }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || tried == null) return;
                ScreenOps.ShowText(_Context, tried.Fire != null ? "What it started" : "What would start", Describe(tried));
                if (tried.Fire != null) fired?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// The result of a try, as text: what starts, for whom, what it may do, and what the employee reads.
        /// </summary>
        /// <param name="tried">Result.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="tried"/> is null.</exception>
        public string Describe(TriggerTestResult tried)
        {
            ArgumentNullException.ThrowIfNull(tried);
            StringBuilder text = new StringBuilder();
            Line(text, "Taken", T(tried.Outcome == TriggerFireOutcomeEnum.Accepted ? "Yes" : "No"));
            if (tried.WouldStart.HasValue) Line(text, "Starts", T(TriggerText.Started(tried.WouldStart.Value)));
            Line(text, "Employee", tried.EmployeeName ?? _Context.Names.Employee(tried.EmployeeId));
            Line(text, "May do without asking", TriggerText.May(_Context.Loc, tried.AuthorityKinds));
            if (!String.IsNullOrEmpty(tried.ObjectiveTitle))
                Line(text, "Backlog item", tried.ObjectiveTitle + " (" + String.Join(", ", new[] { tried.ObjectiveSourceId, tried.ObjectiveKind?.ToString(), tried.ObjectivePriority?.ToString() }.Where(v => !String.IsNullOrEmpty(v))) + ")");
            if (tried.Fire != null) Line(text, "Result", T(TriggerText.Result(tried.Fire)) + (String.IsNullOrEmpty(tried.Fire.ResultMessage) ? "" : ": " + tried.Fire.ResultMessage));
            text.Append('\n').Append(tried.Explanation).Append('\n');
            if (!String.IsNullOrEmpty(tried.Delivered)) text.Append('\n').Append(T("What the employee would read")).Append(":\n\n").Append(tried.Delivered);
            return text.ToString().TrimEnd();
        }

        /// <summary>
        /// Where a sender is told to post, and how a GitHub repository is set up.
        /// </summary>
        /// <param name="trigger">Trigger.</param>
        /// <returns>Translated text, or null for a trigger nobody posts to.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="trigger"/> is null.</exception>
        public string? Setup(Trigger trigger)
        {
            ArgumentNullException.ThrowIfNull(trigger);
            string? address = Address(trigger);
            if (address == null) return null;
            if (trigger.Kind != TriggerKindEnum.GitHub) return _Context.Loc.T("Post to {{address}} and sign each message with the secret. docs/TRIGGERS.md shows how in five languages.", LocalizationArgs.Of("address", address));
            return _Context.Loc.T("In the repository on GitHub open Settings, Webhooks, Add webhook. Payload URL: {{address}}. Content type: application/json. Secret: the signing secret. Events: {{events}}.",
                LocalizationArgs.Of("address", address, "events", trigger.EventTypes.Count == 0 ? String.Join(", ", TriggerDeliveryReader.GitHubEvents) : String.Join(", ", trigger.EventTypes)));
        }

        #endregion

        #region Private-Methods

        private static IEnumerable<SelectOption<string>> Vessels(WorkChoices choices)
        {
            return choices.Vessels.Select(v => new SelectOption<string>(v.Id, v.Name));
        }

        // The stored one stays a choice, because it can be an account at the chat service that no person here has.
        private List<SelectOption<string>> Senders(string? stored, IEnumerable<UserMaster> people)
        {
            List<SelectOption<string>> senders = new List<SelectOption<string>> { new SelectOption<string>("", T("Everybody whom the link allows")) };
            senders.AddRange(people.OrderBy(u => u.Email, StringComparer.OrdinalIgnoreCase).Select(u => new SelectOption<string>(u.Id, u.Email)));
            if (!String.IsNullOrEmpty(stored) && !senders.Exists(s => s.Value == stored)) senders.Add(new SelectOption<string>(stored, _Context.Names.Person(stored) ?? stored));
            return senders;
        }

        private string? Address(Trigger trigger)
        {
            return String.IsNullOrEmpty(trigger.WebhookPath) ? null : _Context.Client.BaseUrl.TrimEnd('/') + trigger.WebhookPath;
        }

        private string Summary(TriggerKindEnum kind, TriggerWriteRequest request, WorkChoices choices)
        {
            StringBuilder text = new StringBuilder();
            string what = request.EventTypes!.Count > 0 ? String.Join(", ", request.EventTypes) : kind == TriggerKindEnum.GitHub ? T("All of them") : kind == TriggerKindEnum.Chat ? Channel(request, choices) : T("Every signed message");
            string? where = kind == TriggerKindEnum.Event ? choices.Vessels.Find(v => v.Id == request.Filter)?.Name : request.Filter;
            Line(text, "When", T(TriggerText.Kind(kind)) + ": " + what + (String.IsNullOrEmpty(where) ? "" : " (" + where + ")"));
            string does = T(TriggerText.Target(request.TargetKind!.Value));
            if (request.StandingOrderId != null) does += ": " + choices.Orders.Find(o => o.Id == request.StandingOrderId)?.Definition.Title;
            if (request.TargetKind == TriggerTargetKindEnum.Pipeline)
                does += ": " + WorkerChoice.Of(choices.Pipelines.Find(p => p.Id == request.Pipeline)?.Name, request.WorkEmployee, request.WorkDuty).Text(T, id => choices.Employees.Find(e => e.Id == id)?.Name) + ", " + choices.Vessels.Find(v => v.Id == request.VesselId)?.Name;
            if (request.IntakeAction != null) does += ": " + T(TriggerText.Intake(request.IntakeAction.Value));
            Line(text, "Does", does);
            Line(text, "As", choices.Employees.Find(e => e.Id == request.Employee)?.Name ?? _Context.Names.Employee(request.Employee));
            Line(text, "May do without asking", TriggerText.May(_Context.Loc, request.AuthorityKinds!));
            Line(text, "Deliveries a minute", request.RatePerMinute!.Value.ToString(CultureInfo.InvariantCulture));
            return text.ToString().TrimEnd();
        }

        private string Channel(TriggerWriteRequest request, WorkChoices choices)
        {
            ChatLink? link = choices.Channels.Find(l => l.Id == request.ChatLinkId);
            string name = link == null ? request.ChatLinkId ?? "" : ChatSetup.ChatWords.Channel(_Context.Loc, link.ChannelId, link.ChannelName);
            return String.IsNullOrEmpty(request.ChatSender) ? name : name + ", " + (_Context.Names.Person(request.ChatSender) ?? request.ChatSender);
        }

        private void Save(Trigger? trigger, TriggerWriteRequest request, Action<Trigger>? saved)
        {
            ScreenOps.Run(_Context, () => trigger == null ? _Context.Client.Triggers.CreateAsync(request) : _Context.Client.Triggers.UpdateAsync(trigger.Id, request), written =>
            {
                if (written == null) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, trigger == null ? "The trigger is on." : "Saved.");
                saved?.Invoke(written.Trigger);
                if (!String.IsNullOrEmpty(written.SigningSecret)) ShowSecret(written);
            }, trigger == null ? "The trigger could not be created." : "The change could not be saved.");
        }

        // Stays open until the person closes it: the server never shows the secret again.
        private void ShowSecret(TriggerWriteResult written)
        {
            if (String.IsNullOrEmpty(written.SigningSecret)) return;
            string text = T("Give this secret to the sender. It is not shown again. Press y to copy it.") + "\n\n" + written.SigningSecret + "\n\n" + Setup(written.Trigger);
            ScreenOps.ShowViewer(_Context, "Signing secret", new JsonOrTextViewer(text), written.SigningSecret, "Signing secret");
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            text.Append(T(label)).Append(": ").Append(EntityUi.Dash(value)).Append('\n');
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
