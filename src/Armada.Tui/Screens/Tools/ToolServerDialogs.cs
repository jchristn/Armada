namespace Armada.Tui.Screens.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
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
    /// Registers, changes, checks and removes a tool server, and gives one to an employee. Each act that lets a program run or an
    /// employee use one is confirmed with what it means. Use on the UI loop thread.
    /// </summary>
    public class ToolServerDialogs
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
        public ToolServerDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the person may change tool servers and who has them, which the administrators of the tenant may.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>True for an administrator.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static bool CanManage(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Session.IsTenantAdmin || context.Session.IsGlobalAdmin;
        }

        /// <summary>
        /// Every tool server of the tenant.
        /// </summary>
        /// <returns>Servers.</returns>
        public Task<List<ToolServer>> ServersAsync()
        {
            return Armada.Client.ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => _Context.Client.ToolServers.EnumerateAsync(q, ct));
        }

        /// <summary>
        /// Register a tool server, or change one: the form, then what it means.
        /// </summary>
        /// <param name="server">Server to change, or null to register one.</param>
        /// <param name="saved">Called with the server after the change.</param>
        /// <returns>The form.</returns>
        public FormModal Open(ToolServer? server = null, Action<ToolServer>? saved = null)
        {
            bool open = true;
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField { Value = server?.Name ?? "", Placeholder = "docs-search" });
            SelectField<ToolServerTransportEnum> transport = form.AddField("How it is reached", new SelectField<ToolServerTransportEnum>());
            transport.ModalHost = _Context.Modals;
            transport.PickerTitle = "How it is reached";
            transport.Options = new List<SelectOption<ToolServerTransportEnum>>
            {
                new SelectOption<ToolServerTransportEnum>(ToolServerTransportEnum.Stdio, _Context.Loc.T("A command"), _Context.Loc.T("Started on the host of the run.")),
                new SelectOption<ToolServerTransportEnum>(ToolServerTransportEnum.Http, _Context.Loc.T("A web address"), _Context.Loc.T("A server that already runs."))
            };
            transport.SetValue(server?.Transport ?? ToolServerTransportEnum.Stdio);
            InputField command = form.AddField("Command", new InputField { Value = server?.Command ?? "" });
            MultilineField arguments = form.AddField("Arguments (optional)", new MultilineField(String.Join("\n", server?.Arguments ?? new List<string>())), "One on a line.", 3);
            InputField url = form.AddField("Address", new InputField { Value = server?.Url ?? "", Placeholder = "https://tools.example.com/mcp" });
            SelectField<ToolServerEffectClassEnum> effect = form.AddField("What its tools can do", new SelectField<ToolServerEffectClassEnum>());
            effect.ModalHost = _Context.Modals;
            effect.PickerTitle = "What its tools can do";
            effect.Placeholder = "Choose the strongest thing any of its tools does";
            effect.Options = Enum.GetValues<ToolServerEffectClassEnum>().Select(e => new SelectOption<ToolServerEffectClassEnum>(e, _Context.Loc.T(ToolServerText.Effect(e)), _Context.Loc.T(ToolServerText.EffectMeaning(e)))).ToList();
            if (server != null) effect.SetValue(server.EffectClass);
            InputField description = form.AddField("Purpose (optional)", new InputField { Value = server?.Description ?? "" });
            MultilineField allowed = form.AddField("Allowed tools", new MultilineField(String.Join("\n", server?.AllowedTools ?? new List<string>())), "One on a line. Empty allows every tool.", 3);
            MultiSelectField<string> hosts = form.AddField("Where it may run", new MultiSelectField<string>());
            hosts.ModalHost = _Context.Modals;
            hosts.PickerTitle = "Where it may run";
            hosts.Placeholder = "The Admiral";
            hosts.Options = Hosts(server, new List<Harbor>());
            hosts.SetValues(server?.Hosts ?? new List<string> { ToolServer.AdmiralHost }, false);
            MultilineField secrets = form.AddField("Secrets (optional)", new MultilineField(String.Join("\n", (server == null ? new List<ToolServerSecretReference>() : server.Environment.Concat(server.Headers)).Select(s => s.Name + "=" + s.Secret))), "NAME=secret in the Vault, one on a line.", 2);
            Action shown = () =>
            {
                bool isCommand = transport.Value == ToolServerTransportEnum.Stdio;
                command.Visible = isCommand;
                arguments.Visible = isCommand;
                url.Visible = !isCommand;
            };
            transport.ValueChanged += (s, e) => shown();
            shown();
            form.MarkClean();
            form.Scope.FocusFirst();
            ToolServerRequest request = new ToolServerRequest();
            FormModal modal = new FormModal(server == null ? "Add a tool server" : "Change the tool server", form, _Context, "Continue")
            {
                Intro = _Context.Loc.T("A tool server is a program that gives employees more tools. Nobody can use it until you give it to an employee.")
            };
            modal.Submit = () =>
            {
                bool isCommand = transport.Value == ToolServerTransportEnum.Stdio;
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (isCommand && String.IsNullOrWhiteSpace(command.Value)) return "Enter the command that starts it.";
                if (!isCommand && String.IsNullOrWhiteSpace(url.Value)) return "Enter its address.";
                if (effect.Selected == null) return "Say what its tools can do.";
                if (!ToolServerText.TrySecrets(secrets.Value, out List<ToolServerSecretReference> references)) return "Write each secret as NAME=secret, one on a line.";
                request = new ToolServerRequest
                {
                    Name = name.Value.Trim(),
                    Description = description.Value.Trim(),
                    Transport = transport.Value,
                    Command = isCommand ? command.Value.Trim() : null,
                    Arguments = isCommand ? EntityUi.SplitLines(arguments.Value) : new List<string>(),
                    Url = isCommand ? null : url.Value.Trim(),
                    Environment = isCommand ? references : new List<ToolServerSecretReference>(),
                    Headers = isCommand ? new List<ToolServerSecretReference>() : references,
                    AllowedTools = EntityUi.SplitLines(allowed.Value),
                    Hosts = hosts.Values.Count > 0 ? hosts.Values.ToList() : new List<string> { ToolServer.AdmiralHost },
                    EffectClass = effect.Value
                };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                open = false;
                if (result is bool ok && ok) Ask(server, request, saved);
            });
            ScreenOps.Quiet(_Context, () => _Context.Client.Harbors.ListAsync(), harbors =>
            {
                if (open && harbors != null) hosts.Options = Hosts(server, harbors);
            });
            return modal;
        }

        /// <summary>
        /// Start or call a server as a run would, and say what came of it.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="done">Called after the check.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public void Probe(ToolServer server, Action? done = null)
        {
            ArgumentNullException.ThrowIfNull(server);
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "Checking {{name}}. This takes up to 20 seconds.", LocalizationArgs.Of("name", server.Name));
            ScreenOps.Run(_Context, () => _Context.Client.ToolServers.ProbeAsync(server.Id), result =>
            {
                done?.Invoke();
                if (result == null) return;
                if (result.Health == ToolServerHealthEnum.Healthy) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, result.Tools.Count == 1 ? "{{name}} works and has 1 tool." : "{{name}} works and has {{count}} tools.", LocalizationArgs.Of("name", server.Name, "count", _Context.Loc.FormatNumber(result.Tools.Count)));
                else _Context.Notifications.Toast(NotificationSeverityEnum.Warning, server.Name + ": " + _Context.Loc.T(ToolServerText.Health(result.Health)) + ". " + (result.Message ?? ""));
            }, "The tool server could not be checked.");
        }

        /// <summary>
        /// Remove a server after a confirmation.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="removed">Called after the removal.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public ConfirmDialog Remove(ToolServer server, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(server);
            ConfirmDialog confirm = _Context.Confirm("Remove this tool server?", _Context.Loc.T("Every employee that has {{name}} loses it from its next run on. Runs that already use it go on.", LocalizationArgs.Of("name", server.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.ToolServers.RemoveAsync(server.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The tool server is removed.");
                    removed?.Invoke();
                }, "The tool server could not be removed."), "Remove");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Choose an employee, and give it a server after saying what that means.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="granted">Called after the grant.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public void GiveTo(ToolServer server, Action? granted = null)
        {
            ArgumentNullException.ThrowIfNull(server);
            ScreenOps.Run(_Context, () => Armada.Tui.Screens.Organization.PeerDialogs.EmployeesAsync(_Context.Client), everyone =>
            {
                List<SelectOption<Employee>> options = everyone.Where(e => e.RuntimeKind != EmployeeRuntimeKindEnum.Remote).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).Select(e => new SelectOption<Employee>(e, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")).ToList();
                PickerModal<Employee> picker = new PickerModal<Employee>("Who gets it", options, _Context.Loc, _Context.Theme.Current);
                _Context.Modals.Show(picker, result => { if (result is SelectOption<Employee> chosen) Grant(chosen.Value.Id, chosen.Value.Name, server, granted); });
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// Choose a server for an employee, and give it after saying what that means.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="employeeName">Its name.</param>
        /// <param name="held">Ids of the servers it has.</param>
        /// <param name="granted">Called after the grant.</param>
        public void Choose(string employeeId, string employeeName, IReadOnlyCollection<string> held, Action? granted = null)
        {
            ScreenOps.Run(_Context, ServersAsync, servers =>
            {
                List<SelectOption<ToolServer>> options = servers.Where(s => !held.Contains(s.Id)).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(s => new SelectOption<ToolServer>(s, s.Name, _Context.Loc.T(ToolServerText.Effect(s.EffectClass)) + (String.IsNullOrEmpty(s.Description) ? "" : ". " + s.Description))).ToList();
                if (options.Count == 0)
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, servers.Count == 0 ? "No tool server is registered. Add one under Configuration, Tool Servers." : "It has every tool server already.");
                    return;
                }

                PickerModal<ToolServer> picker = new PickerModal<ToolServer>("Tool server to give", options, _Context.Loc, _Context.Theme.Current);
                _Context.Modals.Show(picker, result => { if (result is SelectOption<ToolServer> chosen) Grant(employeeId, employeeName, chosen.Value, granted); });
            }, "The list could not be loaded.");
        }

        /// <summary>
        /// Give a server to an employee after saying what that means, and what a shadow run is refused.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="employeeName">Its name.</param>
        /// <param name="server">Server.</param>
        /// <param name="granted">Called after the grant.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public ConfirmDialog Grant(string employeeId, string employeeName, ToolServer server, Action? granted = null)
        {
            ArgumentNullException.ThrowIfNull(server);
            return _Context.Confirm("Give it this tool server?", String.Join("\n\n", ToolServerText.Grant(_Context.Loc, server, employeeName)), () =>
                ScreenOps.Run(_Context, () => _Context.Client.ToolServers.GrantAsync(employeeId, server.Id), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{employee}} has {{server}} now.", LocalizationArgs.Of("employee", employeeName, "server", server.Name));
                    granted?.Invoke();
                }, "The tool server could not be given."), "Give");
        }

        /// <summary>
        /// Take a server back from an employee after a confirmation.
        /// </summary>
        /// <param name="employeeName">Name of the employee.</param>
        /// <param name="grant">Grant.</param>
        /// <param name="revoked">Called after it is taken back.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="grant"/> is null.</exception>
        public ConfirmDialog TakeBack(string employeeName, EmployeeToolGrant grant, Action? revoked = null)
        {
            ArgumentNullException.ThrowIfNull(grant);
            return _Context.Confirm("Take this tool server back?", _Context.Loc.T("{{employee}} runs without {{server}} from its next run on.", LocalizationArgs.Of("employee", employeeName, "server", grant.ToolServerName ?? grant.ToolServerId)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.ToolServers.RevokeAsync(grant.EmployeeId, grant.ToolServerId), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The tool server is taken back.");
                    revoked?.Invoke();
                }, "The tool server could not be taken back."), "Take back");
        }

        #endregion

        #region Private-Methods

        private List<SelectOption<string>> Hosts(ToolServer? server, List<Harbor> harbors)
        {
            List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>(ToolServer.AdmiralHost, _Context.Loc.T("The Admiral")) };
            options.AddRange(harbors.Select(h => new SelectOption<string>(h.Id, h.Name)));
            options.AddRange((server?.Hosts ?? new List<string>()).Where(h => options.All(o => o.Value != h)).Select(h => new SelectOption<string>(h, h)).ToList());
            return options;
        }

        private void Ask(ToolServer? server, ToolServerRequest request, Action<ToolServer>? saved)
        {
            List<string> lines = new List<string>
            {
                _Context.Loc.T(request.Transport == ToolServerTransportEnum.Stdio ? "Runs that use it start this command with the rights of their agent program:" : "Runs that use it call this address:"),
                ToolServerText.Target(request.Transport!.Value, request.Command, request.Arguments, request.Url),
                "",
                _Context.Loc.T(ToolServerText.EffectMeaning(request.EffectClass!.Value)) + " " + _Context.Loc.T("Armada takes your word for this and does not check it.")
            };
            _Context.Confirm(server == null ? "Add this tool server?" : "Change this tool server?", String.Join("\n", lines), () =>
                ScreenOps.Run(_Context, () => server == null ? _Context.Client.ToolServers.RegisterAsync(request) : _Context.Client.ToolServers.UpdateAsync(server.Id, request), result =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                    if (result != null) saved?.Invoke(result);
                }, "The change could not be saved."), server == null ? "Add" : "Save");
        }

        #endregion
    }
}
