namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Remote;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Adds an agent outside Armada as an employee, accepts one that a peer announced, and accepts or fetches its Agent Card.
    /// Each confirmation says where Armada connects and what leaves it, and nothing is sent before it. Use on the UI loop thread.
    /// </summary>
    public class RemoteEmployeeDialogs
    {
        #region Private-Members

        private const string _None = "";
        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public RemoteEmployeeDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask for the agent's address and what it may do, then confirm. The new employee's page opens afterwards and shows the
        /// card that was read.
        /// </summary>
        /// <returns>The form.</returns>
        public FormModal Add()
        {
            FormView form = new FormView();
            SelectField<RemoteProtocolEnum> protocol = form.AddField("How it is reached", new SelectField<RemoteProtocolEnum>());
            protocol.ModalHost = _Context.Modals;
            protocol.PickerTitle = "How it is reached";
            protocol.Options = new List<SelectOption<RemoteProtocolEnum>>
            {
                new SelectOption<RemoteProtocolEnum>(RemoteProtocolEnum.A2A, "A2A", _Context.Loc.T("An agent with an Agent Card, which says what it does.")),
                new SelectOption<RemoteProtocolEnum>(RemoteProtocolEnum.Mcp, "MCP", _Context.Loc.T("A tool server; its work is one of its tools."))
            };
            protocol.SetValue(RemoteProtocolEnum.A2A);
            InputField endpoint = form.AddField("Address", new InputField { Placeholder = "https://..." });
            InputField tool = form.AddField("Tool to call", new InputField());
            InputField name = form.AddField("Name", new InputField { Placeholder = "Blank takes the name on its card" });
            MultiSelectField<DutyEnum> duties = form.AddField("Duties", DutyField(new[] { DutyEnum.General }));
            SelectField<string> manager = form.AddField("Reports to", ManagerField());
            SelectField<string> secret = form.AddField("Credential", new SelectField<string>(), "A secret from the Vault that Armada sends it.");
            secret.ModalHost = _Context.Modals;
            secret.PickerTitle = "Credential";
            secret.Options = new List<SelectOption<string>> { new SelectOption<string>(_None, _Context.Loc.T("None needed")) };
            secret.SetValue(_None);
            InputField reason = form.AddField("Reason (optional)", new InputField());
            void Arrange()
            {
                tool.Visible = protocol.Value == RemoteProtocolEnum.Mcp;
                name.Placeholder = tool.Visible ? "" : "Blank takes the name on its card";
            }

            protocol.ValueChanged += (s, e) => Arrange();
            Arrange();
            ScreenOps.Quiet(_Context, () => ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => _Context.Client.Secrets.EnumerateAsync(q, ct)), rows =>
            {
                string? kept = secret.Value;
                form.Fill(() =>
                {
                    secret.Options = new List<SelectOption<string>> { secret.Options[0] }
                        .Concat(rows.Where(Sendable).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => new SelectOption<string>(s.Id, s.Name, s.Description ?? ""))).ToList();
                    secret.SetValue(kept);
                });
            });
            form.MarkClean();
            form.Scope.FocusFirst();
            RemoteEmployeeRequest request = new RemoteEmployeeRequest();
            FormModal modal = new FormModal("Add a remote employee", form, _Context, "Continue")
            {
                Intro = _Context.Loc.T("An agent that runs somewhere else and works for you as an employee. It returns reports and answers; it changes no repository and manages nobody.")
            };
            modal.Submit = () =>
            {
                string address = endpoint.Value.Trim();
                if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)) return "Enter the agent's address, starting with https:// or http://.";
                if (uri.UserInfo.Length > 0) return "Leave the user name and password out of the address. Store them in the Vault and choose the secret here.";
                if (tool.Visible && String.IsNullOrWhiteSpace(tool.Value)) return "Enter the tool to call.";
                if (tool.Visible && String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (duties.Values.Count == 0) return "Choose at least one duty.";
                request = new RemoteEmployeeRequest
                {
                    Protocol = protocol.Value,
                    Endpoint = address,
                    McpTool = tool.Visible ? tool.Value.Trim() : null,
                    Name = Blank(name.Value),
                    Duties = duties.Values.ToList(),
                    ParentEmployeeId = Blank(manager.Value),
                    CredentialSecretId = Blank(secret.Value),
                    Reason = Blank(reason.Value)
                };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                string text = RemoteText.Add(_Context.Loc, request, request.CredentialSecretId == null ? null : secret.Selected?.Label, request.ParentEmployeeId == null ? null : manager.Selected?.Label);
                _Context.Confirm("Add this remote employee?", text, () => ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.AddRemoteEmployeeAsync(request), remote =>
                {
                    if (remote == null) return;
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is hired.", LocalizationArgs.Of("name", remote.Employee.Name));
                    _Context.Navigate("/employees/" + Uri.EscapeDataString(remote.Employee.Id));
                }, "The remote employee could not be added."), "Add");
            });
            return modal;
        }

        /// <summary>
        /// Accept an agent that a peer announced into the organization.
        /// </summary>
        /// <param name="remote">Remote employee that nobody accepted yet.</param>
        /// <param name="accepted">Called after it was accepted.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="remote"/> is null.</exception>
        public FormModal Hire(RemoteEmployee remote, Action? accepted = null)
        {
            ArgumentNullException.ThrowIfNull(remote);
            FormView form = new FormView();
            SelectField<string> manager = form.AddField("Reports to", ManagerField(remote.Employee.Id));
            MultiSelectField<DutyEnum> duties = form.AddField("Duties", DutyField(remote.Employee.Duties));
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            RemoteHireRequest request = new RemoteHireRequest();
            FormModal modal = new FormModal("Accept into the organization", form, _Context, "Continue")
            {
                Intro = remote.Employee.Name + ". " + _Context.Loc.T("A peer announced this agent. It takes no work until you accept it.")
            };
            modal.Submit = () =>
            {
                if (duties.Values.Count == 0) return "Choose at least one duty.";
                request = new RemoteHireRequest { ParentEmployeeId = Blank(manager.Value), Duties = duties.Values.ToList(), Reason = Blank(reason.Value) };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                List<string> lines = new List<string>();
                lines.Add(_Context.Loc.T("{{name}} can get work from now on, at {{address}}.", LocalizationArgs.Of("name", remote.Employee.Name, "address", remote.Agent.Endpoint)));
                lines.Add(_Context.Loc.T("Its Agent Card") + ": " + _Context.Loc.T(RemoteText.Signature(remote.Agent.CardSigned, remote.Agent.CardVerified)));
                lines.AddRange(RemoteText.Leaves(_Context.Loc, remote.Agent.Endpoint, null));
                lines.Add(_Context.Loc.T("Reports to") + ": " + (request.ParentEmployeeId == null ? _Context.Loc.T("No manager (top of the tree)") : manager.Selected?.Label));
                lines.Add(_Context.Loc.T("Duties") + ": " + DutyText.Names(request.Duties!, _Context.Loc.T));
                _Context.Confirm("Accept this agent as an employee?", String.Join("\n", lines), () => ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.HireRemoteEmployeeAsync(remote.Employee.Id, request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is hired.", LocalizationArgs.Of("name", remote.Employee.Name));
                    accepted?.Invoke();
                }, "The agent could not be accepted."), "Accept");
            });
            return modal;
        }

        /// <summary>
        /// Show what changed on the agent's card and accept it.
        /// </summary>
        /// <param name="remote">Remote employee with a card that waits.</param>
        /// <param name="accepted">Called after it was accepted.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="remote"/> is null.</exception>
        public ConfirmDialog AcceptCard(RemoteEmployee remote, Action? accepted = null)
        {
            ArgumentNullException.ThrowIfNull(remote);
            return _Context.Confirm("Accept the changed Agent Card?", RemoteText.Accept(_Context.Loc, remote), () =>
                ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.AcceptAgentCardAsync(remote.Employee.Id, remote.PendingCardHash ?? ""), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The card is accepted.");
                    accepted?.Invoke();
                }, "The card could not be accepted."), "Accept");
        }

        /// <summary>
        /// Read the agent's card again now and say what was found.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="fetched">Called after the read.</param>
        /// <returns>The background task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        public Task Fetch(string employeeId, Action? fetched = null)
        {
            ArgumentNullException.ThrowIfNull(employeeId);
            return ScreenOps.Run(_Context, () => _Context.Client.A2AManagement.RefreshRemoteAgentCardAsync(employeeId), remote =>
            {
                if (remote?.Agent.State == RemoteAgentStateEnum.Unavailable) ScreenOps.Toast(_Context, NotificationSeverityEnum.Error, remote.Agent.LastError ?? "Cannot be reached");
                else if (remote?.Agent.PendingCardJson != null) ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The card changed. Read what changed and accept it before the agent gets work again.");
                else ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The card is unchanged.");
                fetched?.Invoke();
            }, "The card could not be read.");
        }

        /// <summary>
        /// Ask what a remote employee should do, send it as a task and open the task, where the answer arrives.
        /// </summary>
        /// <param name="employee">A remote employee that takes work.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public FormModal SendTask(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            FormView form = new FormView();
            TextAreaField text = form.AddField("What should it do or answer?", new TextAreaField());
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal(_Context.Loc.T("Send a task to {{name}}", LocalizationArgs.Of("name", employee.Name)), form, _Context, "Send")
            {
                Intro = _Context.Loc.T("This text leaves Armada and goes to the agent behind {{name}}. The agent sees nothing else, so write down what it needs to know. Its answer is the result of the task.", LocalizationArgs.Of("name", employee.Name))
            };
            AgentTask? sent = null;
            modal.SubmitAsync = async () =>
            {
                // A refusal stays in the form, with what was written.
                if (String.IsNullOrWhiteSpace(text.Value)) return "Write what it should do.";
                try
                {
                    sent = await _Context.Client.AgentTasks.CreateAsync(new AgentTaskCreateRequest { Employee = employee.Id, Text = text.Value.Trim() }).ConfigureAwait(false);
                    return sent == null ? "The task could not be sent." : null;
                }
                catch (ArmadaApiException ex)
                {
                    return ex.Message;
                }
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok && sent != null) _Context.Navigate("/agent-tasks/" + Uri.EscapeDataString(sent.Id));
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private MultiSelectField<DutyEnum> DutyField(IEnumerable<DutyEnum> chosen)
        {
            MultiSelectField<DutyEnum> duties = new MultiSelectField<DutyEnum> { ModalHost = _Context.Modals, PickerTitle = "Duties", Placeholder = "None" };
            duties.Options = Enum.GetValues<DutyEnum>().Where(RemoteDuties.Allows).Select(d => new SelectOption<DutyEnum>(d, DutyText.Name(d, _Context.Loc.T))).ToList();
            duties.SetValues(chosen.Where(RemoteDuties.Allows), false);
            return duties;
        }

        private SelectField<string> ManagerField(string? except = null)
        {
            SelectField<string> manager = new SelectField<string> { ModalHost = _Context.Modals, PickerTitle = "Reports to" };
            manager.Options = new List<SelectOption<string>> { new SelectOption<string>(_None, _Context.Loc.T("No manager (top of the tree)")) };
            manager.SetValue(_None);
            ScreenOps.Quiet(_Context, () => EntityLookups.EmployeesAsync(_Context.Client), rows =>
            {
                string? kept = manager.Value;
                manager.Options = new List<SelectOption<string>> { manager.Options[0] }
                    .Concat(rows.Where(e => e.Status != EmployeeStatusEnum.Retired && e.RuntimeKind != EmployeeRuntimeKindEnum.Remote && e.Id != except)
                        .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? ""))).ToList();
                manager.SetValue(kept);
            });
            return manager;
        }

        // Keys the Admiral signs with and credentials others present to it are never sent to an agent.
        private static bool Sendable(Secret secret)
        {
            return secret.Kind == SecretKindEnum.Token || secret.Kind == SecretKindEnum.Password || secret.Kind == SecretKindEnum.Other;
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
