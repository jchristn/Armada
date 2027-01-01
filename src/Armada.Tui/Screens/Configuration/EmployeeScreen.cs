namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Freezes;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Insights;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Employee detail (dashboard <c>EmployeeDetail.tsx</c>, route <c>/employees/:id</c>): actions View JSON, Edit
    /// (description, prompt template, default captain), Duplicate, Open Backing Prompt, and Delete (not for built-in
    /// employees); panels Overview (ID, name, description, prompt template link, default captain, built-in, active,
    /// created, last updated) and Backing Prompt, an inline editor for the backing prompt template's description and
    /// content (<c>Ctrl+E</c> opens <c>$EDITOR</c>) with Save Prompt, Reset to Default for built-in templates, and Open
    /// Full Template. The History panel lists the revisions of the definition (<see cref="EmployeeRevisionsPanel"/>) and,
    /// beside them, the trials and shadow runs of draft revisions (<see cref="EmployeeTrialsPanel"/>).
    /// <c>?tab=</c> with <c>overview</c>, <c>definition</c>, <c>authority</c>, <c>track-record</c> or <c>history</c> opens a panel, as on the dashboard.
    /// </summary>
    public class EmployeeScreen : EntityDetailScreen<Employee>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Employee"; }
        }

        /// <summary>
        /// Overview panel.
        /// </summary>
        public LinkDetailView Overview { get; } = new LinkDetailView();

        /// <summary>
        /// Revisions panel.
        /// </summary>
        public EmployeeRevisionsPanel Revisions { get; }

        /// <summary>
        /// Trials panel.
        /// </summary>
        public EmployeeTrialsPanel Trials { get; }

        /// <summary>
        /// Authority panel.
        /// </summary>
        public AuthorityPanel Authority { get; }

        /// <summary>
        /// What was sent to the employee.
        /// </summary>
        public EmployeeInboxPanel Incoming { get; }

        /// <summary>
        /// What the employee remembers.
        /// </summary>
        public EmployeeNotesPanel Notes { get; }

        /// <summary>
        /// What the employee is told at the start of every turn.
        /// </summary>
        public DeskPanel Desk { get; }

        /// <summary>
        /// How well it did.
        /// </summary>
        public TrackRecordPanel TrackRecord { get; }

        /// <summary>
        /// Backing prompt summary.
        /// </summary>
        public LinkDetailView PromptSummary { get; } = new LinkDetailView();

        /// <summary>
        /// Backing prompt editor form.
        /// </summary>
        public EntityForm? PromptForm { get; private set; } = null;

        /// <summary>
        /// Backing prompt description field.
        /// </summary>
        public InputField? PromptDescription { get; private set; } = null;

        /// <summary>
        /// Backing prompt content field.
        /// </summary>
        public TextAreaField? PromptContent { get; private set; } = null;

        /// <summary>
        /// The backing prompt template, or null.
        /// </summary>
        public PromptTemplate? Template { get; private set; } = null;

        /// <summary>
        /// The largest task it does reliably.
        /// </summary>
        public Armada.Tui.Screens.Plans.EnvelopePanel Envelope { get; }

        /// <summary>
        /// The tool servers it has.
        /// </summary>
        public Armada.Tui.Screens.Tools.ToolGrantsPanel Tools { get; }

        /// <summary>
        /// The secrets it may use. Never null.
        /// </summary>
        public Armada.Tui.Screens.Publishing.EmployeeSecretsPanel Secrets { get; }

        #endregion

        #region Private-Members

        private List<PromptTemplate> _Templates = new List<PromptTemplate>();
        private List<Captain> _Captains = new List<Captain>();
        private PromptTemplate? _LoadedTemplate = null;
        private string? _TemplateError = null;
        private Employee? _Manager = null;
        private NextWake? _NextWake = null;
        private RemoteEmployee? _Remote = null;
        private string? _RemoteError = null;
        private string? _Address = null;
        private string? _SecretName = null;
        private string? _PeerName = null;
        private IDisposable? _IncomingChanges = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public EmployeeScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Revisions = new EmployeeRevisionsPanel(context, Reload);
            Trials = new EmployeeTrialsPanel(context, Reload);
            Authority = new AuthorityPanel(context);
            Envelope = new Armada.Tui.Screens.Plans.EnvelopePanel(context);
            Tools = new Armada.Tui.Screens.Tools.ToolGrantsPanel(context);
            Secrets = new Armada.Tui.Screens.Publishing.EmployeeSecretsPanel(context);
            Incoming = new EmployeeInboxPanel(context);
            Notes = new EmployeeNotesPanel(context);
            Desk = new DeskPanel(context);
            TrackRecord = new TrackRecordPanel(context);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            _IncomingChanges = Context.Events.SubscribeCoalesced(Armada.Client.Socket.ArmadaEventTypes.EmployeeInboxChanged, () =>
            {
                if (Entity != null && ActivePanel == "incoming") Incoming.Grid.Reload();
            });
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            _IncomingChanges?.Dispose();
            _IncomingChanges = null;
            base.OnDeactivated();
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<Employee?> FetchAsync(CancellationToken token)
        {
            // A pipeline stage of 1.x may hold only the name.
            return EntityId.StartsWith(Armada.Core.Constants.EmployeeIdPrefix, StringComparison.Ordinal)
                ? Context.Client.Employees.GetAsync(EntityId, token)
                : Context.Client.Employees.GetByNameAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override async Task FetchRelatedAsync(Employee entity, CancellationToken token)
        {
            Task<List<PromptTemplate>> templates = EntityLookups.PromptTemplatesAsync(Context.Client, token);
            Task<List<Captain>> captains = EntityLookups.CaptainsAsync(Context.Client, token);
            await Task.WhenAll(templates, captains).ConfigureAwait(false);
            _Templates = templates.Result;
            _Captains = captains.Result;
            _Manager = await ManagerAsync(entity, token).ConfigureAwait(false);
            _NextWake = await NextWakeAsync(entity, token).ConfigureAwait(false);
            await OutsideAsync(entity, token).ConfigureAwait(false);
            _LoadedTemplate = null;
            _TemplateError = null;
            if (!String.IsNullOrEmpty(entity.PromptTemplateName))
            {
                try
                {
                    _LoadedTemplate = await Context.Client.PromptTemplates.GetAsync(entity.PromptTemplateName, token).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    _TemplateError = ex.Message;
                }
            }
        }

        /// <inheritdoc />
        protected override int MaxActionLines(int height)
        {
            // At 24 rows the acts take one line, so that the two lists of a tab both show rows.
            return height < 24 ? 1 : base.MaxActionLines(height);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            // What a person comes for first; the open tab puts its own acts before the ones every tab has.
            AddAction("edit", "Edit", () => { if (Entity != null) EmployeeForms.OpenDetailForm(Context, Entity, _Templates, _Captains, Reload); }, () => Entity != null && CanEditEmployee(), "e");
            AddAction("talk", "Talk", () => new MessageDialogs(Context).Talk(Entity!.Id, Entity.Name, Entity.HasOffice), CanReach, "k");
            AddAction("message", "Leave A Message", () => new MessageDialogs(Context).Leave(Entity!.Id, Entity.Name), CanReach, "m");
            AddAction("send-task", "Send a task", () => new RemoteEmployeeDialogs(Context).SendTask(Entity!), () => OnOverview() && Entity?.RuntimeKind == EmployeeRuntimeKindEnum.Remote && Entity.Status == EmployeeStatusEnum.Active && _Remote?.Agent.State == RemoteAgentStateEnum.Available, "K");
            AddAction("accept-remote", "Accept into the organization", () => new RemoteEmployeeDialogs(Context).Hire(_Remote!, Reload), () => OnOverview() && CanEditEmployee() && _Remote?.Agent.State == RemoteAgentStateEnum.Draft, "a");
            AddAction("accept-card", "Accept the changed card", () => new RemoteEmployeeDialogs(Context).AcceptCard(_Remote!, Reload), () => OnOverview() && CanEditEmployee() && _Remote?.Agent.State == RemoteAgentStateEnum.CardChanged, "a");
            AddAction("fetch-card", "Read its card again", () => new RemoteEmployeeDialogs(Context).Fetch(Entity!.Id, Reload), () => OnOverview() && CanEditEmployee() && _Remote?.Agent.Protocol == RemoteProtocolEnum.A2A, "f");
            AddAction("reach", "Who can reach it", () => new ExposureDialogs(Context).Change(Entity!, Reload), () => OnOverview() && Entity != null && ExposureDialogs.CanChange(Context.Session, Entity), "o");
            AddAction("save-prompt", "Save Prompt", SavePrompt, () => Template != null && PromptForm != null && PromptForm.View.IsDirty);
            AddAction("reset-prompt", "Reset to Default", ResetPrompt, () => Template != null && Template.IsBuiltIn);
            AddAction("read-revision", "Read Revision", Revisions.Read, () => OnHistory() && Revisions.Grid.Current != null);
            AddAction("compare-previous", "Compare with Previous", Revisions.CompareWithPrevious, () => OnHistory() && Revisions.HasPrevious(), "p");
            AddAction("compare-current", "Compare with Current", Revisions.CompareWithCurrent, () => OnHistory() && Revisions.Grid.Current != null, "d");
            AddAction("effect", "Did it help?", Revisions.ShowEffect, () => OnHistory() && Revisions.HasPrevious(), "w");
            AddAction("scorecard", "Scorecard", () => Context.Navigate(InsightLinks.Scorecard(Entity!.Id)), () => Entity != null && (OnOverview() || OnHistory()), "i");
            AddAction("rollback", "Roll Back", Revisions.RollBack, () => OnHistory() && CanEditEmployee() && Revisions.CanRollBack(), "b");
            AddAction("try-revision", "Try This Revision", () => { if (Revisions.Grid.Current != null) Trials.Start(Revisions.Grid.Current); }, () => OnHistory() && CanEditEmployee() && Revisions.Grid.Current?.State == EmployeeRevisionStateEnum.Draft, "T");
            AddAction("read-trial", "Read Trial", Trials.Read, () => OnHistory() && Trials.Grid.Current != null);
            AddAction("stop-trial", "Stop Trial", () => Trials.Stop(), () => OnHistory() && CanEditEmployee() && Trials.CanStop(), "X");
            AddAction("grant", "Give a permission", () => Authority.Grant(), () => ActivePanel == "authority" && CanEditEmployee(), "g");
            AddAction("revoke", "Take back", Authority.Revoke, () => ActivePanel == "authority" && CanEditEmployee() && Authority.CanRevoke(), "t");
            AddAction("give-secret", "Let It Use a Secret", Secrets.Give, () => ActivePanel == "secrets" && Secrets.CanChange(), "k");
            AddAction("take-secret", "Take a Secret Back", Secrets.TakeBack, () => ActivePanel == "secrets" && Secrets.CanChange() && Secrets.Grid.Current?.State == SecretGrantStateEnum.Active, "x");
            AddAction("acts", "Agent Acts", Authority.OpenActs, () => ActivePanel == "authority");
            AddAction("give-tool", "Give a Tool Server", Tools.Give, () => ActivePanel == "limits" && Tools.CanChange(), "g");
            AddAction("take-tool", "Take Tool Server Back", Tools.TakeBack, () => ActivePanel == "limits" && Tools.CanChange() && Tools.Grid.Current != null, "t");
            AddAction("new-size", "Set a Size", () => Envelope.Edit(true), () => ActivePanel == "limits" && CanEditEmployee(), "n");
            AddAction("change-size", "Change Size", () => Envelope.Edit(false), () => ActivePanel == "limits" && CanEditEmployee() && Envelope.Grid.Current != null, "w");
            AddAction("accept-size", "Use Measured Size", Envelope.Accept, () => ActivePanel == "limits" && CanEditEmployee() && Envelope.CanAccept(), "a");
            AddAction("clear-size", "Remove Size", Envelope.Clear, () => ActivePanel == "limits" && CanEditEmployee() && Envelope.Grid.Current?.Configured != null, "x");
            AddAction("measure", "Measure it", () => new ReviewerBatteryDialogs(Context).Open(Entity, () => Context.Navigate("/captains?tab=battery-runs")), () => ActivePanel == "track-record" && TrackRecord.CanMeasure(), "M");
            AddAction("read-item", "Read it", Incoming.Read, () => ActivePanel == "incoming" && Incoming.Grid.Current != null);
            AddAction("open-item", "Open the conversation or lineage", () => Context.Navigate(Incoming.Address()!), () => ActivePanel == "incoming" && Incoming.Address() != null, "o");
            AddAction("new-note", "New note", () => Notes.Write(), () => ActivePanel == "memory", "n");
            AddAction("edit-note", "Change the note", Notes.Edit, () => ActivePanel == "memory" && Notes.IsOwn(), "w");
            AddAction("pin-note", "Pin or unpin", Notes.Pin, () => ActivePanel == "memory" && Notes.IsOwn(), "p");
            AddAction("remove-note", "Remove the note", Notes.Remove, () => ActivePanel == "memory" && Notes.IsOwn(), "x");
            AddAction("new-order", "New standing order", () => new StandingOrderDialogs(Context).Open(null, o => Context.Navigate(TabLinks.StandingOrder(o.Id)), Entity!.Id), () => ActivePanel == "desk" && Entity != null && Entity.Status != EmployeeStatusEnum.Retired && Entity.RuntimeKind != EmployeeRuntimeKindEnum.Remote, "n");
            AddAction("wake-once", "Wake it once", () => new OneTimeWakeDialogs(Context).Schedule(Entity!, Reload), () => CanReach() && (OnOverview() || ActivePanel == "desk"), "W");
            AddAction("orders", "Standing orders", () => Context.Navigate(TabLinks.StandingOrdersPath + "&employee=" + Uri.EscapeDataString(Entity!.Id)), () => Entity != null && (ActivePanel == "desk" || ActivePanel == "incoming"), "O");
            AddAction("reports", "Reports", () => Context.Navigate(TabLinks.ReportsPath + "&employee=" + Uri.EscapeDataString(Entity!.Id)), () => Entity != null && ActivePanel == "desk", "r");
            AddAction("freeze", "Freeze", () => { if (Entity != null) new FreezeDialogs(Context).Ask(FreezeDialogs.ForEmployee(Entity.Id, Entity.Name)); }, () => Entity != null && Entity.Status != EmployeeStatusEnum.Retired);
            AddAction("retire", "Retire", RequestRetire, () => Entity != null && !Entity.IsBuiltIn && CanEditEmployee(), "delete");
            AddAction("restore", "Bring back", () => new OrgTreeDialogs(Context).Restore(Entity!, Reload), () => Entity != null && OrgTreeDialogs.CanRestore(Context.Session, Entity), "u");
            AddAction("duplicate", "Duplicate|verb", () => { if (Entity != null) EmployeeForms.Duplicate(Context, Entity); }, () => Entity != null);
            AddAction("open-prompt", "Open Backing Prompt", OpenTemplate, () => ActivePanel != "definition" && !String.IsNullOrEmpty(Entity?.PromptTemplateName));
            AddAction("open-template", "Open Full Template", OpenTemplate, () => ActivePanel == "definition" && Template != null);
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Overview.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("overview", "Overview", Overview);
            EntityForm form = new EntityForm(Context);
            PromptDescription = form.Text("Template Description", "", Context.Loc.T("Optional prompt template description..."));
            PromptContent = form.Area("Prompt Content", "", 14, false, "This is the prompt template Armada resolves when this employee is assigned to a mission. Edit it here to change future mission instructions.");
            form.View.SaveButton.Label = "Save Prompt";
            form.View.DiscardButton.Visible = false;
            form.View.SaveRequested += (s, e) => SavePrompt();
            PromptForm = form;
            StackPanel prompt = new StackPanel();
            prompt.Add(PromptSummary, 4, "Backing Prompt");
            prompt.Add(form.View, null);
            AddPanel("definition", "Definition", prompt);
            StackPanel authority = new StackPanel();
            authority.Add(Authority.Meaning, null, "What this means", 2);
            authority.Add(Authority.Grid, null, "Permissions");
            AddPanel("authority", "Permissions", authority);
            AddPanel("secrets", "Secrets", Secrets.Grid);
            StackPanel limits = new StackPanel();
            limits.Add(Envelope.Grid, null, "Largest task it does reliably");
            limits.Add(Tools.Grid, null, "Tool servers it has");
            AddPanel("limits", "Size and Tools", limits);
            AddPanel("track-record", "Track record", TrackRecord.View);
            AddPanel("desk", "Desk", Desk.View);
            AddPanel("incoming", "Incoming", Incoming.Grid);
            AddPanel("memory", "Memory", Notes.Grid);
            StackPanel history = new StackPanel();
            history.Add(Revisions.Grid, null, "Revisions", 2);
            history.Add(Trials.Grid, null, "Trials");
            AddPanel("history", "History", history);
            if (Route.Query.TryGetValue("tab", out string? tab)) ShowPanel(tab);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(Employee entity)
        {
            return entity.Name;
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(Employee entity)
        {
            List<string> statuses = new List<string> { entity.Status.ToString() };
            if (entity.IsBuiltIn) statuses.Add("Built-in");
            if (_Remote != null && _Remote.Agent.State != RemoteAgentStateEnum.Available) statuses.Add(RemoteText.State(_Remote.Agent.State));
            return statuses;
        }

        /// <inheritdoc />
        protected override void Populate(Employee p)
        {
            Overview.Reset();
            if (p.RuntimeKind == EmployeeRuntimeKindEnum.Remote)
            {
                // What may wait for a person comes first.
                RemoteSection();
                Overview.Section("As an employee");
            }

            if (_NextWake != null)
            {
                NextWake next = _NextWake;
                Overview.Link("When it wakes", OneTimeWakeText.Next(Context, next), next.StandingOrderId != null ? () => Context.Navigate(TabLinks.StandingOrder(next.StandingOrderId)) : next.WakeId != null ? () => Context.Navigate(TabLinks.Wake(next.WakeId)) : (Action?)null);
                string idle = OneTimeWakeText.Idle(Context.Loc, next);
                if (idle.Length > 0) Overview.Row("", idle, t => t.Muted);
            }

            Overview.Row("ID", p.Id, t => t.Code);
            Overview.Row("Name", p.Name);
            Overview.Row("Title", EntityUi.Dash(p.Title));
            Overview.Row("Description", EntityUi.Dash(p.Description));
            string? managerId = p.ParentEmployeeId;
            Overview.Link("Manager", String.IsNullOrEmpty(managerId) ? T("None") : _Manager?.Name ?? managerId, String.IsNullOrEmpty(managerId) ? (Action?)null : () => Context.Navigate("/employees/" + Uri.EscapeDataString(managerId)));
            Overview.Link("Prompt Template Name", EntityUi.Dash(p.PromptTemplateName), String.IsNullOrEmpty(p.PromptTemplateName) ? (Action?)null : OpenTemplate);
            Overview.Row("Duties", EntityUi.Dash(DutyText.Names(p.Duties, T)));
            Overview.Row("", T(p.Duties.Contains(DutyEnum.General) ? DutyText.GeneralNotice : DutyText.Explanation), t => t.Muted);
            Captain? captain = _Captains.FirstOrDefault(c => c.Id == p.DefaultCaptainId);
            string captainText = String.IsNullOrEmpty(p.DefaultCaptainId) ? T("None (default routing)") : captain != null ? captain.Name + " (" + captain.Id + ")" : p.DefaultCaptainId!;
            Overview.Link("Default Captain", captainText, String.IsNullOrEmpty(p.DefaultCaptainId) ? (Action?)null : () => Context.Navigate("/captains/" + p.DefaultCaptainId));
            Overview.Row("CLI tool permissions", p.CliPermissionPolicy.HasValue ? Armada.Tui.Approvals.CliPermissionText.Policy(Context.Loc, p.CliPermissionPolicy) : T("Inherit (captain, then server default)"));
            Dictionary<string, string> names = _Captains.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            Overview.Row("Captain priorities", String.Join(" -> ", p.CaptainPriorities.Select(priority => EmployeePriorityEditor.Describe(priority, names, Context.Loc))));
            if ((p.HasOffice || p.Duties.Contains(DutyEnum.Manage) || p.Duties.Contains(DutyEnum.Converse)) && p.CaptainPriorities.Count == 0 && String.IsNullOrEmpty(p.DefaultCaptainId))
            {
                Overview.Row("", T("No captain is set here, so the server setting \"Captains for conversations and disputes\" applies to conversations."), t => t.Muted);
                Overview.Link("", T("Open the server setting"), () => Context.Navigate("/server?tab=server"));
            }

            Overview.Row("Selection strategy", T(CaptainTargetText.Strategy(p.SelectionStrategy)));
            Overview.Row("When a priority is unavailable", Context.Loc.T(p.PriorityAvailability == Armada.Core.Enums.EmployeePriorityAvailabilityEnum.WaitForFirstPriority ? "Wait for the first priority" : "Try lower priorities"));
            Overview.Row("When all priorities are unavailable", Context.Loc.T(p.PriorityAvailability == Armada.Core.Enums.EmployeePriorityAvailabilityEnum.WaitForFirstPriority || p.PriorityExhaustion == Armada.Core.Enums.EmployeePriorityExhaustionEnum.Wait ? "Wait" : "Use any eligible captain"));
            Overview.Row("Tier-up ladder", p.Ladder.Count == 0 ? T("None (higher tier only)") : String.Join(" -> ", p.Ladder.Select(rung => EmployeePriorityEditor.Describe(rung, names, Context.Loc))));
            Overview.Row("Built-in", p.IsBuiltIn ? T("Built-in") : T("No"));
            Overview.Row("Status", EntityUi.Badge(Context, p.Status.ToString()));
            Overview.Row("Visibility", T(ScopeRules.Label(p.Scope)));
            Overview.Row("Open to", T(ExposureText.Name(p.Exposure)), t => p.Exposure == EmployeeExposureEnum.None ? t.Text : t.Warning);
            if (p.Exposure != EmployeeExposureEnum.None) Overview.Row("Address", EntityUi.Dash(_Address), t => t.Code);
            Overview.Row("Created", Provenance.Text(Context, p));
            Overview.Row("Last Updated", EntityUi.Date(Context, p.LastUpdateUtc));

            Authority.Show(p);
            Envelope.Show(p, _Captains);
            Tools.Show(p);
            Secrets.Show(p);
            Desk.Show(p.Id);
            TrackRecord.Show(p, _Captains);
            Incoming.Show(p.Id);
            Notes.Show(p);
            Revisions.Show(p, _LoadedTemplate?.Content, _Captains);
            Trials.Show(p);
            if (PromptForm == null || !PromptForm.View.IsDirty || Template == null || _LoadedTemplate == null || Template.Name != _LoadedTemplate.Name) ApplyTemplate(_LoadedTemplate);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> LiveEvents
        {
            get { return new[] { Armada.Client.Socket.ArmadaEventTypes.EmployeeChanged }; }
        }

        #endregion

        #region Private-Methods

        private bool CanReach()
        {
            return Entity != null && Entity.RuntimeKind != EmployeeRuntimeKindEnum.Remote && Entity.Status != EmployeeStatusEnum.Retired;
        }

        private bool OnOverview()
        {
            return ActivePanel == "overview";
        }

        // A help: the page shows without it.
        private async Task<NextWake?> NextWakeAsync(Employee employee, CancellationToken token)
        {
            if (employee.Status == EmployeeStatusEnum.Retired || employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote) return null;
            try
            {
                return await Context.Client.Wakes.GetNextAsync(employee.Id, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        // Read only for an employee that is open to the outside or runs there; what cannot be read is said on the page.
        private async Task OutsideAsync(Employee employee, CancellationToken token)
        {
            _Remote = null;
            _RemoteError = null;
            _Address = null;
            _SecretName = null;
            _PeerName = null;
            try
            {
                if (employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote) _Remote = await Context.Client.A2AManagement.GetRemoteEmployeeAsync(employee.Id, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                _RemoteError = ex.Message;
            }

            try
            {
                if (employee.Exposure != EmployeeExposureEnum.None) _Address = ExposureText.Address(await Context.Client.AgentCards.GetAsync(employee.Id, token).ConfigureAwait(false));
            }
            catch (ArmadaApiException)
            {
                // The address is shown as unknown.
            }

            try
            {
                if (!String.IsNullOrEmpty(_Remote?.Agent.CredentialSecretId)) _SecretName = (await Context.Client.Secrets.GetAsync(_Remote.Agent.CredentialSecretId, token).ConfigureAwait(false))?.Name;
                if (!String.IsNullOrEmpty(_Remote?.Agent.AnnouncedByPeerId)) _PeerName = (await Context.Client.A2AManagement.GetPeerAsync(_Remote.Agent.AnnouncedByPeerId, token).ConfigureAwait(false))?.Name;
            }
            catch (ArmadaApiException)
            {
                // Ids stand in for the names.
            }
        }

        private void RemoteSection()
        {
            Overview.Section("Runs somewhere else");
            if (_Remote == null)
            {
                Overview.Row("", _RemoteError ?? T("The details could not be loaded."), t => t.Error);
                return;
            }

            RemoteAgent agent = _Remote.Agent;
            Overview.Row("State", T(RemoteText.State(agent.State)), t => agent.State == RemoteAgentStateEnum.Available ? t.Success : t.Warning);
            if (!String.IsNullOrEmpty(agent.LastError)) Overview.Row("Last error", agent.LastError, t => t.Error);
            Overview.Row("How it is reached", agent.Protocol == RemoteProtocolEnum.Mcp ? "MCP, " + agent.McpTool : "A2A");
            Overview.Row("Address", agent.Endpoint, t => t.Code);
            Overview.Link("Credential", _SecretName ?? agent.CredentialSecretId ?? T("None needed"), agent.CredentialSecretId == null ? (Action?)null : () => Context.Navigate(TabLinks.VaultPath));
            if (!String.IsNullOrEmpty(agent.AnnouncedByPeerId)) Overview.Link("Announced by", _PeerName ?? agent.AnnouncedByPeerId, () => Context.Navigate("/peers/" + Uri.EscapeDataString(agent.AnnouncedByPeerId)));
            if (agent.AcceptedUtc == null && agent.AnnouncementExpiresUtc.HasValue) Overview.Row("Announcement ends", EntityUi.Date(Context, agent.AnnouncementExpiresUtc));
            if (agent.Protocol != RemoteProtocolEnum.A2A) return;
            Overview.Row("Agent Card", T(RemoteText.Signature(agent.CardSigned, agent.CardVerified)), t => agent.CardVerified ? t.Success : t.Warning);
            Overview.Row("Card read", EntityUi.Date(Context, agent.CardFetchedUtc));
            if (!String.IsNullOrEmpty(agent.CardJson)) Overview.Link("", T("Read the card"), () => ScreenOps.ShowText(Context, "Agent Card", agent.CardJson));
            if (_Remote.CardChanges.Count == 0) return;
            Overview.Section("Changes that wait for you");
            Overview.Row("New card", T(agent.PendingCardVerified ? RemoteText.Signature(true, true) : RemoteText.Signature(false, false)));
            foreach (string change in _Remote.CardChanges) Overview.Row("", change);
        }

        private bool OnHistory()
        {
            return ActivePanel == "history";
        }

        private async Task<Employee?> ManagerAsync(Employee employee, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employee.ParentEmployeeId)) return null;
            try
            {
                return await Context.Client.Employees.GetAsync(employee.ParentEmployeeId, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // A manager the person may not see: the id is shown instead.
                return null;
            }
        }

        private bool CanEditEmployee()
        {
            // The server refuses every change to a retired employee; it is brought back first.
            Employee? p = Entity;
            return p != null && p.Status != EmployeeStatusEnum.Retired && ScopeRules.CanEdit(Context.Session, p.Scope, p.TenantId, p.UserId);
        }

        private void ApplyTemplate(PromptTemplate? template)
        {
            Template = template;
            PromptSummary.Reset();
            if (template == null)
            {
                PromptSummary.Row("Backing Prompt", _TemplateError ?? T("No prompt template is linked to this employee."));
                if (PromptForm != null) PromptForm.View.Visible = false;
                return;
            }

            PromptSummary.Link("Template Name", template.Name, OpenTemplate);
            PromptSummary.Row("Template Type", template.IsBuiltIn ? T("Built-in") : T("Custom"));
            PromptSummary.Row("Category", template.Category);
            if (PromptForm != null && PromptDescription != null && PromptContent != null)
            {
                PromptForm.View.Visible = true;
                PromptDescription.Value = template.Description ?? "";
                PromptContent.Value = template.Content ?? "";
                PromptForm.MarkClean();
            }
        }

        private void OpenTemplate()
        {
            string? name = Template?.Name ?? Entity?.PromptTemplateName;
            if (!String.IsNullOrEmpty(name)) Context.Navigate("/prompt-templates/" + Uri.EscapeDataString(name!));
        }

        private void SavePrompt()
        {
            PromptTemplate? template = Template;
            if (template == null || PromptContent == null || PromptDescription == null) return;
            PromptTemplateUpdateRequest body = new PromptTemplateUpdateRequest();
            body.Content = PromptContent.Value;
            body.Description = EntityUi.Blank(PromptDescription.Value);
            EntityUi.Run<PromptTemplate?>(Context, ct => Context.Client.PromptTemplates.UpdateAsync(template.Name, body, ct), result =>
            {
                if (result != null)
                {
                    _LoadedTemplate = result;
                    ApplyTemplate(result);
                }

                EntityUi.Toast(Context, NotificationSeverityEnum.Success, EntityUi.T(Context, "Prompt template \"{{name}}\" saved.", "name", result?.Name ?? template.Name));
            }, "Prompt save failed.");
        }

        private void ResetPrompt()
        {
            PromptTemplate? template = Template;
            if (template == null || !template.IsBuiltIn) return;
            Context.Confirm("Reset Backing Prompt",
                EntityUi.T(Context, "Reset prompt template \"{{name}}\" to its built-in default content? Your customizations will be lost.", "name", template.Name), () =>
                {
                    EntityUi.Run<PromptTemplate?>(Context, ct => Context.Client.PromptTemplates.ResetAsync(template.Name, ct), result =>
                    {
                        if (result != null)
                        {
                            _LoadedTemplate = result;
                            ApplyTemplate(result);
                        }

                        EntityUi.Toast(Context, NotificationSeverityEnum.Success, EntityUi.T(Context, "Prompt template \"{{name}}\" reset to default.", "name", result?.Name ?? template.Name));
                    }, "Prompt reset failed.");
                }, "Reset to Default");
        }

        private void RequestRetire()
        {
            Employee? p = Entity;
            if (p == null) return;
            if (p.IsBuiltIn)
            {
                EntityUi.Toast(Context, NotificationSeverityEnum.Error, T("Built-in employees ship with Armada. They cannot be renamed or retired."));
                return;
            }

            new OrgTreeDialogs(Context).Retire(p, () => Context.Navigate(TabLinks.EmployeesPath));
        }

        #endregion
    }
}
