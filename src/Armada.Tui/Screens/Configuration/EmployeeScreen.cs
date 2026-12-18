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
    /// <c>?tab=</c> with <c>overview</c>, <c>definition</c>, <c>authority</c> or <c>history</c> opens a panel, as on the dashboard.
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

        #endregion

        #region Private-Members

        private List<PromptTemplate> _Templates = new List<PromptTemplate>();
        private List<Captain> _Captains = new List<Captain>();
        private PromptTemplate? _LoadedTemplate = null;
        private string? _TemplateError = null;
        private Employee? _Manager = null;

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
        protected override void BuildActions()
        {
            AddJsonAction();
            AddAction("edit", "Edit", () => { if (Entity != null) EmployeeForms.OpenDetailForm(Context, Entity, _Templates, _Captains, Reload); }, () => Entity != null && CanEditEmployee(), "e");
            AddAction("duplicate", "Duplicate", () => { if (Entity != null) EmployeeForms.Duplicate(Context, Entity); }, () => Entity != null);
            AddAction("open-prompt", "Open Backing Prompt", OpenTemplate, () => !String.IsNullOrEmpty(Entity?.PromptTemplateName));
            AddAction("save-prompt", "Save Prompt", SavePrompt, () => Template != null && PromptForm != null && PromptForm.View.IsDirty);
            AddAction("reset-prompt", "Reset to Default", ResetPrompt, () => Template != null && Template.IsBuiltIn);
            AddAction("open-template", "Open Full Template", OpenTemplate, () => Template != null);
            AddAction("read-revision", "Read Revision", Revisions.Read, () => OnHistory() && Revisions.Grid.Current != null);
            AddAction("compare-current", "Compare with Current", Revisions.CompareWithCurrent, () => OnHistory() && Revisions.Grid.Current != null, "d");
            AddAction("compare-previous", "Compare with Previous", Revisions.CompareWithPrevious, () => OnHistory() && Revisions.HasPrevious(), "p");
            AddAction("rollback", "Roll Back", Revisions.RollBack, () => OnHistory() && CanEditEmployee() && Revisions.CanRollBack(), "b");
            AddAction("try-revision", "Try This Revision", () => { if (Revisions.Grid.Current != null) Trials.Start(Revisions.Grid.Current); }, () => OnHistory() && CanEditEmployee() && Revisions.Grid.Current?.State == EmployeeRevisionStateEnum.Draft, "T");
            AddAction("read-trial", "Read Trial", Trials.Read, () => OnHistory() && Trials.Grid.Current != null);
            AddAction("stop-trial", "Stop Trial", () => Trials.Stop(), () => OnHistory() && CanEditEmployee() && Trials.CanStop(), "X");
            AddAction("grant", "Give a permission", () => Authority.Grant(), () => ActivePanel == "authority" && CanEditEmployee(), "g");
            AddAction("revoke", "Take back", Authority.Revoke, () => ActivePanel == "authority" && CanEditEmployee() && Authority.CanRevoke(), "t");
            AddAction("acts", "Agent Acts", Authority.OpenActs, () => ActivePanel == "authority");
            AddAction("freeze", "Freeze", () => { if (Entity != null) new FreezeDialogs(Context).Ask(); }, () => Entity != null && Entity.Status != EmployeeStatusEnum.Retired);
            AddAction("retire", "Retire", RequestRetire, () => Entity != null && !Entity.IsBuiltIn && Entity.Status != EmployeeStatusEnum.Retired && CanEditEmployee(), "delete");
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
            authority.Add(Authority.Grid, 7, "Permissions");
            authority.Add(Authority.Meaning, null, "What this means");
            AddPanel("authority", "Authority", authority);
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
            return statuses;
        }

        /// <inheritdoc />
        protected override void Populate(Employee p)
        {
            Overview.Reset();
            Overview.Row("ID", p.Id, t => t.Code);
            Overview.Row("Name", p.Name);
            Overview.Row("Title", EntityUi.Dash(p.Title));
            Overview.Row("Description", EntityUi.Dash(p.Description));
            string? managerId = p.ParentEmployeeId;
            Overview.Link("Manager", String.IsNullOrEmpty(managerId) ? T("None") : _Manager?.Name ?? managerId, String.IsNullOrEmpty(managerId) ? (Action?)null : () => Context.Navigate("/employees/" + Uri.EscapeDataString(managerId)));
            Overview.Link("Prompt Template Name", EntityUi.Dash(p.PromptTemplateName), String.IsNullOrEmpty(p.PromptTemplateName) ? (Action?)null : OpenTemplate);
            Overview.Row("Duties", DutyText.Names(p.Duties, T));
            Overview.Row("", T(p.Duties.Contains(DutyEnum.General) ? DutyText.GeneralNotice : DutyText.Explanation), t => t.Muted);
            Captain? captain = _Captains.FirstOrDefault(c => c.Id == p.DefaultCaptainId);
            string captainText = String.IsNullOrEmpty(p.DefaultCaptainId) ? T("None (default routing)") : captain != null ? captain.Name + " (" + captain.Id + ")" : p.DefaultCaptainId!;
            Overview.Link("Default Captain", captainText, String.IsNullOrEmpty(p.DefaultCaptainId) ? (Action?)null : () => Context.Navigate("/captains/" + p.DefaultCaptainId));
            Overview.Row("CLI tool permissions", p.CliPermissionPolicy.HasValue ? Armada.Tui.Approvals.CliPermissionText.Policy(Context.Loc, p.CliPermissionPolicy) : T("Inherit (captain, then server default)"));
            Dictionary<string, string> names = _Captains.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            Overview.Row("Captain priorities", String.Join(" -> ", p.CaptainPriorities.Select(priority => EmployeePriorityEditor.Describe(priority, names))));
            Overview.Row("Selection strategy", T(CaptainTargetText.Strategy(p.SelectionStrategy)));
            Overview.Row("When a priority is unavailable", Context.Loc.T(p.PriorityAvailability == Armada.Core.Enums.EmployeePriorityAvailabilityEnum.WaitForFirstPriority ? "Wait for the first priority" : "Try lower priorities"));
            Overview.Row("When all priorities are unavailable", Context.Loc.T(p.PriorityAvailability == Armada.Core.Enums.EmployeePriorityAvailabilityEnum.WaitForFirstPriority || p.PriorityExhaustion == Armada.Core.Enums.EmployeePriorityExhaustionEnum.Wait ? "Wait" : "Use any eligible captain"));
            Overview.Row("Tier-up ladder", p.Ladder.Count == 0 ? T("None (higher tier only)") : String.Join(" -> ", p.Ladder.Select(rung => EmployeePriorityEditor.Describe(rung, names))));
            Overview.Row("Built-in", p.IsBuiltIn ? T("Built-in") : T("No"));
            Overview.Row("Status", EntityUi.Badge(Context, p.Status.ToString()));
            Overview.Row("Visibility", T(ScopeRules.Label(p.Scope)));
            Overview.Row("Created", EntityUi.Date(Context, p.CreatedUtc));
            Overview.Row("Last Updated", EntityUi.Date(Context, p.LastUpdateUtc));

            Authority.Show(p);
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
            Employee? p = Entity;
            return p != null && ScopeRules.CanEdit(Context.Session, p.Scope, p.TenantId, p.UserId);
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

            Context.Confirm(EntityUi.T(Context, "Retire {{name}}", "name", p.Name), T("A retired employee takes no new work, and this cannot be undone. Its record, its revisions and its missions stay, and its name stays taken.") + " " + T("Its direct reports move to its manager."), () =>
            {
                DeleteProgress.RunVoid(Context, "Retiring employee", ct => Context.Client.Employees.RetireAsync(p.Id, null, ct), () =>
                {
                    EntityUi.Toast(Context, NotificationSeverityEnum.Warning, EntityUi.T(Context, "{{name}} is retired.", "name", p.Name));
                    Context.Navigate(TabLinks.EmployeesPath);
                }, "The employee could not be retired.");
            }, "Retire");
        }

        #endregion
    }
}
