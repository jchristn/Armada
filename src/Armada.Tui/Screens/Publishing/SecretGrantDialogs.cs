namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Let an employee or a workflow profile use a secret, after a page that says who receives it and what it is not protected against, and take it back.
    /// </summary>
    public class SecretGrantDialogs
    {
        #region Public-Members

        /// <summary>
        /// The answer to who receives a secret: an employee.
        /// </summary>
        public const string ToEmployee = "employee";

        /// <summary>
        /// The answer to who receives a secret: the checks of a workflow profile.
        /// </summary>
        public const string ToProfile = "profile";

        #endregion

        #region Private-Members

        private const int _MaxRuns = 8;
        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public SecretGrantDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the signed-in person may grant: administrators of the tenant.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <returns>True when they may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static bool CanManage(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Session.IsTenantAdmin || context.Session.IsGlobalAdmin;
        }

        /// <summary>
        /// Read what can be chosen, then ask who may use a secret.
        /// </summary>
        /// <param name="secretId">Secret to start with, or null.</param>
        /// <param name="employeeId">Employee to start with, or null.</param>
        /// <param name="granted">Called after the grant is stored, or null.</param>
        public void Open(string? secretId = null, string? employeeId = null, Action? granted = null)
        {
            ScreenOps.Run(_Context, ReadAsync, choices =>
            {
                if (choices.Secrets.Count == 0) ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "No secret is stored yet. Store one in the Vault first.");
                else Form(choices, secretId, employeeId, granted);
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// The form: what, who, where and how.
        /// </summary>
        /// <param name="choices">What can be chosen.</param>
        /// <param name="secretId">Secret to start with, or null.</param>
        /// <param name="employeeId">Employee to start with, or null.</param>
        /// <param name="granted">Called after the grant is stored, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="choices"/> is null.</exception>
        public FormModal Form(SecretGrantChoices choices, string? secretId = null, string? employeeId = null, Action? granted = null)
        {
            ArgumentNullException.ThrowIfNull(choices);
            FormFields fields = new FormFields(_Context);
            SelectField<string> secret = fields.Choose("Secret", secretId, choices.Secrets.Select(s => new SelectOption<string>(s.Id, s.Name, _Context.Loc.T(Admin.SecretDialogs.KindText(s.Kind)))));
            SelectField<string> kind = fields.Choose("Who receives it", ToEmployee, new[]
            {
                fields.Option(ToEmployee, "An employee", "In its missions, and in conversations when a person asks."),
                fields.Option(ToProfile, "A workflow profile", "The checks a person starts with it get the value.")
            });
            SelectField<string> employee = fields.Choose("Employee", employeeId, choices.Employees.Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")));
            SelectField<string> tool = fields.Choose("For a tool server of it (optional)", "", new[] { fields.Option("", "No, for its own runs") }.Concat(choices.ToolServers.Select(t => new SelectOption<string>(t.Id, t.Name))));
            SelectField<string> profile = fields.Choose("Workflow profile", null, choices.Profiles.Select(p => new SelectOption<string>(p.Id, p.Name)));
            MultiSelectField<string> vessels = fields.ChooseMany("On which vessels", null, new[] { fields.Option(SecretGrantScope.Any, "Every vessel", "Also those added later.") }.Concat(choices.Vessels.Select(v => new SelectOption<string>(v.Id, v.Name))));
            vessels.Placeholder = "Choose at least one";
            MultiSelectField<string> registries = fields.ChooseMany("To publish at", null, choices.Registries.Select(r => new SelectOption<string>(r.Id, r.Name, PublishingText.Kind(_Context.Loc, r.Kind))));
            registries.Placeholder = "Choose at least one";
            SelectField<string> delivery = fields.Choose("How a run gets it", nameof(SecretDeliveryModeEnum.EnvironmentVariable), fields.Options<SecretDeliveryModeEnum>(SecretText.Delivery, DeliveryMeaning));
            InputField variable = fields.Line("Name of the variable", "", null, "NUGET_API_KEY");
            InputField file = fields.Line("Name of the file (optional)", "", null, "key.pem");
            SelectField<string> host = fields.Choose("Where it may go", "", new[] { fields.Option("", "The Admiral's own host") }.Concat(choices.Harbors.Select(h => new SelectOption<string>(h.Id, h.Name))),
                "A stored value leaves the Admiral only for the Harbor named here.");
            InputField reach = fields.Line("What the key can do", "", "In your words, for example: push My.Library only. Armada cannot read it from the key.");
            InputField days = fields.Line("Expires after days (optional)", "", null, "30");
            MultiSelectField<string> duties = fields.ChooseMany("Only while it does (optional)", null, Enum.GetValues<DutyEnum>().Select(d => new SelectOption<string>(d.ToString(), EnumWords.Say(_Context.Loc, d.ToString()))));
            duties.Placeholder = "Any work";
            ToggleField delegable = fields.Toggle("It may pass it on", false, "To employees below it, never with more reach than its own.");

            void Follow()
            {
                bool toEmployee = kind.Value == ToEmployee;
                employee.Visible = toEmployee;
                tool.Visible = toEmployee && choices.ToolServers.Count > 0;
                duties.Visible = toEmployee;
                delegable.Visible = toEmployee;
                profile.Visible = !toEmployee;
                bool key = choices.Secrets.Any(s => s.Id == secret.Value && s.Kind == SecretKindEnum.RegistryKey);
                registries.Visible = key;
                reach.Visible = key;
                variable.Visible = delivery.Value != nameof(SecretDeliveryModeEnum.Brokered);
                file.Visible = delivery.Value == nameof(SecretDeliveryModeEnum.File);
                host.Visible = choices.Harbors.Count > 0;
            }

            foreach (SelectField<string> field in new[] { secret, kind, delivery }) field.ValueChanged += (s, e) => Follow();
            Follow();

            SecretGrantRequest request = new SecretGrantRequest();
            SecretGrantPreview? preview = null;
            FormModal modal = fields.Dialog("Let somebody use a secret", "Continue", _Context.Loc.T("Nothing is granted yet. The next page says who receives the value and what it is not protected against."));
            modal.SubmitAsync = async () =>
            {
                bool toEmployee = kind.Value == ToEmployee;
                if (String.IsNullOrEmpty(secret.Value)) return "Choose a secret.";
                if (toEmployee && String.IsNullOrEmpty(employee.Value)) return "Choose an employee.";
                if (!toEmployee && String.IsNullOrEmpty(profile.Value)) return "Choose a workflow profile.";
                if (vessels.Values.Count == 0) return "Choose the vessels it is for.";
                if (registries.Visible && registries.Values.Count == 0) return "Choose the registries this key publishes to.";
                string variableName = variable.Value.Trim();
                if (delivery.Value == nameof(SecretDeliveryModeEnum.EnvironmentVariable) && !Regex.IsMatch(variableName, "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant)) return "Enter the name of the variable: letters, digits and underscores.";
                if (!SecretText.TryDays(days.Value, _Context.Clock.UtcNow, out DateTime? expires)) return "Enter the days as a whole number from 1 to 3650, or leave it empty.";
                List<SecretGrantScope> scopes = vessels.Values.Contains(SecretGrantScope.Any) ? new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any) }
                    : vessels.Values.Select(v => new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, v)).ToList();
                if (registries.Visible) scopes.AddRange(registries.Values.Select(r => new SecretGrantScope(SecretGrantScopeKindEnum.Registry, r)));
                if (toEmployee) scopes.AddRange(duties.Values.Select(d => new SecretGrantScope(SecretGrantScopeKindEnum.Duty, d)));
                request = new SecretGrantRequest
                {
                    Secret = secret.Value!,
                    Employee = toEmployee ? employee.Value : null,
                    ToolServer = toEmployee ? EntityUi.Blank(tool.Value) : null,
                    WorkflowProfileId = toEmployee ? null : profile.Value,
                    Scopes = scopes,
                    DeliveryMode = Enum.Parse<SecretDeliveryModeEnum>(delivery.Value ?? nameof(SecretDeliveryModeEnum.EnvironmentVariable)),
                    VariableName = variable.Visible ? EntityUi.Blank(variableName) : null,
                    FileName = file.Visible ? EntityUi.Blank(file.Value) : null,
                    HarborId = EntityUi.Blank(host.Value),
                    KeyReach = reach.Visible ? EntityUi.Blank(reach.Value) : null,
                    ExpiresUtc = expires,
                    Delegable = toEmployee && delegable.Value
                };
                preview = await _Context.Client.SecretGrants.PreviewAsync(request).ConfigureAwait(false);
                return preview == null ? "The list could not be loaded." : preview.Refusal;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok && preview != null) Confirm(choices, request, preview, granted);
            });
            return modal;
        }

        /// <summary>
        /// Say who receives the value, where, how and what it is not protected against, and grant after a yes.
        /// </summary>
        /// <param name="choices">What could be chosen, for the names.</param>
        /// <param name="request">Grant.</param>
        /// <param name="preview">What the server says it would do.</param>
        /// <param name="granted">Called after the grant is stored, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConfirmDialog Confirm(SecretGrantChoices choices, SecretGrantRequest request, SecretGrantPreview preview, Action? granted = null)
        {
            ArgumentNullException.ThrowIfNull(choices);
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(preview);
            string secret = choices.Secrets.FirstOrDefault(s => s.Id == request.Secret)?.Name ?? request.Secret;
            string who = choices.Employees.FirstOrDefault(e => e.Id == request.Employee)?.Name ?? choices.Profiles.FirstOrDefault(p => p.Id == request.WorkflowProfileId)?.Name ?? "-";
            Dictionary<string, string> vessels = choices.Vessels.GroupBy(v => v.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            Dictionary<string, string> registries = choices.Registries.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            List<string> lines = new List<string>();
            for (int i = 0; i < preview.Warnings.Count; i++) lines.Add("! " + ServerWords.Say(_Context.Loc, i < preview.WarningKeys.Count ? preview.WarningKeys[i] : null, null, preview.Warnings[i]));
            lines.Add(_Context.Loc.T("{{who}} may use {{secret}}.", LocalizationArgs.Of("who", who, "secret", secret)) + " " + _Context.Loc.T("Where") + ": " + SecretText.Scopes(_Context.Loc, request.Scopes, vessels, registries) + ". "
                + _Context.Loc.T("How") + ": " + _Context.Loc.T(SecretText.Delivery(request.DeliveryMode)) + (request.VariableName == null ? "" : " (" + request.VariableName + ")") + ".");
            lines.Add(SecretText.Containment(_Context.Loc, preview.Containment));
            List<SecretGrantRun> now = preview.Runs.Where(r => r.Withheld == null).ToList();
            lines.Add(now.Count == 0 ? _Context.Loc.T("No open mission receives it now. Later ones do.")
                : _Context.Loc.T("These open missions receive it the next time they start:") + "\n" + String.Join("\n", now.Take(_MaxRuns).Select(r => "- " + r.Title)) + (now.Count > _MaxRuns ? "\n" + _Context.Loc.T("And {{count}} more.", LocalizationArgs.Of("count", now.Count - _MaxRuns)) : ""));
            lines.Add(_Context.Loc.T(request.ExpiresUtc.HasValue ? "It ends on {{date}}." : "It lasts until you take it back.", LocalizationArgs.Of("date", request.ExpiresUtc.HasValue ? _Context.Loc.FormatDateTime(request.ExpiresUtc.Value) : "")));
            ConfirmDialog confirm = _Context.Confirm("Let it use this secret?", String.Join("\n\n", lines), () =>
                ScreenOps.Run(_Context, () => _Context.Client.SecretGrants.GrantAsync(request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{who}} may use {{secret}} now.", LocalizationArgs.Of("who", who, "secret", secret));
                    granted?.Invoke();
                }, "The secret could not be granted."), "Allow");
            confirm.Destructive = preview.Warnings.Count > 0;
            return confirm;
        }

        /// <summary>
        /// Take a grant back after a yes.
        /// </summary>
        /// <param name="grant">Grant.</param>
        /// <param name="revoked">Called after it is taken back, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="grant"/> is null.</exception>
        public ConfirmDialog TakeBack(SecretGrant grant, Action? revoked = null)
        {
            ArgumentNullException.ThrowIfNull(grant);
            ConfirmDialog confirm = _Context.Confirm("Take this secret back?", _Context.Loc.T("{{who}} gets no value of {{secret}} in its next run. What it passed on ends too. A run that has the value keeps it until it ends, so replace the value if you do not trust it any more.",
                LocalizationArgs.Of("who", SecretText.Grantee(_Context.Loc, grant), "secret", grant.SecretName ?? grant.SecretId)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.SecretGrants.RevokeAsync(grant.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The secret is taken back.");
                    revoked?.Invoke();
                }, "The secret could not be taken back."), "Take back");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Show one grant: who, where, how, until when, and what it is not protected against.
        /// </summary>
        /// <param name="grant">Grant.</param>
        /// <param name="names">Names behind the ids.</param>
        /// <returns>The viewer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ViewerModal Show(SecretGrant grant, PublishingNames names)
        {
            ArgumentNullException.ThrowIfNull(grant);
            ArgumentNullException.ThrowIfNull(names);
            LinkDetailView view = new LinkDetailView();
            view.Row("Secret", grant.SecretName ?? grant.SecretId);
            view.Row("Who receives it", SecretText.Grantee(_Context.Loc, grant));
            view.Row("State", _Context.Loc.T(SecretText.State(grant.State)));
            view.Row("Where", SecretText.Scopes(_Context.Loc, grant.Scopes, names.Vessels, names.Registries));
            view.Row("How a run gets it", _Context.Loc.T(SecretText.Delivery(grant.DeliveryMode)) + (grant.VariableName == null ? "" : " (" + grant.VariableName + ")"));
            view.Row("Host", SecretText.Host(_Context.Loc, grant.HarborId, names.Harbors));
            if (!String.IsNullOrEmpty(grant.KeyReach)) view.Row("What the key can do", grant.KeyReach);
            view.Row("Protection", SecretText.Containment(_Context.Loc, grant.Containment));
            view.Row("Expires", EntityUi.Date(_Context, grant.ExpiresUtc));
            view.Row("Last used", grant.LastUsedUtc.HasValue ? EntityUi.Date(_Context, grant.LastUsedUtc) : _Context.Loc.T("Never"));
            view.Row("Given by", _Context.Names.Person(grant.GrantedByUserId) ?? _Context.Names.Employee(grant.GrantedByEmployeeId) ?? "-");
            view.Row("It may pass it on", _Context.Loc.T(grant.Delegable ? "Yes" : "No"));
            if (grant.RevokedUtc.HasValue) view.Row("Taken back", EntityUi.Date(_Context, grant.RevokedUtc) + ", " + (_Context.Names.Person(grant.RevokedByUserId) ?? _Context.Names.Employee(grant.RevokedByEmployeeId) ?? "-"));
            view.Row("ID", grant.Id, t => t.Code);
            return ScreenOps.ShowViewer(_Context, _Context.Loc.T("Grant") + ": " + (grant.SecretName ?? grant.SecretId), view, grant.Id, "ID");
        }

        #endregion

        #region Private-Methods

        private static string DeliveryMeaning(SecretDeliveryModeEnum mode)
        {
            switch (mode)
            {
                case SecretDeliveryModeEnum.File: return "Removed when the run ends.";
                case SecretDeliveryModeEnum.Brokered: return "The run never has the value. Choose this where you can.";
                default: return "The run and what it starts can read it.";
            }
        }

        private async Task<SecretGrantChoices> ReadAsync()
        {
            ArmadaClient client = _Context.Client;
            SecretGrantChoices choices = new SecretGrantChoices
            {
                Secrets = (await PublishingNames.SecretsAsync(client).ConfigureAwait(false)).Where(s => s.Kind != SecretKindEnum.PeerCredential).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                Employees = (await Organization.PeerDialogs.EmployeesAsync(client).ConfigureAwait(false)).Where(e => e.RuntimeKind != EmployeeRuntimeKindEnum.Remote && e.Status != EmployeeStatusEnum.Retired).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                Vessels = (await EntityLookups.VesselsAsync(client).ConfigureAwait(false)).OrderBy(v => v.Name, StringComparer.OrdinalIgnoreCase).ToList(),
                Profiles = await EntityLookups.WorkflowProfilesAsync(client).ConfigureAwait(false)
            };
            choices.Registries = await OptionalAsync(() => PublishingNames.RegistriesAsync(client)).ConfigureAwait(false);
            choices.ToolServers = await OptionalAsync(() => ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => client.ToolServers.EnumerateAsync(q, ct))).ConfigureAwait(false);
            choices.Harbors = await OptionalAsync(async () => await client.Harbors.ListAsync().ConfigureAwait(false) ?? new List<Harbor>()).ConfigureAwait(false);
            return choices;
        }

        private static async Task<List<T>> OptionalAsync<T>(Func<Task<List<T>>> read)
        {
            try
            {
                return await read().ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                // The field is left out.
                return new List<T>();
            }
        }

        #endregion
    }
}
