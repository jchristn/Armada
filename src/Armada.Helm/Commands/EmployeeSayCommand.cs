namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Say something to any employee the caller can see: in a conversation, optionally on a vessel, or as a task to a remote
    /// employee, whose agent holds no conversation in Armada.
    /// </summary>
    [Description("Say something to an employee")]
    public class EmployeeSayCommand : SayCommandBase<EmployeeSaySettings>
    {
        private const int _PollMilliseconds = 1000;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeSaySettings settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            Employee employee = await ReadSpeakerAsync(settings).ConfigureAwait(false);
            if (employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote) return await base.ExecuteAsync(context, settings, cancellationToken).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(settings.Conversation) || !String.IsNullOrWhiteSpace(settings.Vessel) || !String.IsNullOrWhiteSpace(settings.Folder))
                throw new ArgumentException(employee.Name + " is a remote employee: it takes a task, not a conversation, and reads no vessel. Leave out --conversation, --vessel and --folder.");
            if (String.IsNullOrWhiteSpace(settings.Message)) throw new ArgumentException("The message is empty.");
            return await SendTaskAsync(employee, settings, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        protected override async Task<Employee> ReadSpeakerAsync(EmployeeSaySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            return employee ?? throw new ArgumentException("No employee is named " + settings.Name + ". List them with: armada employee list");
        }

        /// <inheritdoc />
        protected override async Task<string?> ReadVesselIdAsync(EmployeeSaySettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(settings.Vessel)) return null;
            List<Vessel> vessels = (await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false))?.Objects ?? new List<Vessel>();
            Vessel? vessel = EntityResolver.ResolveVessel(vessels, settings.Vessel.Trim());
            return vessel?.Id ?? throw new ArgumentException("Vessel not found: " + settings.Vessel + ". List them with: armada vessel list");
        }

        /// <inheritdoc />
        protected override string? ConversationsHint(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return employee.HasOffice ? "armada executive conversations " + employee.Id : null;
        }

        private async Task<int> SendTaskAsync(Employee employee, EmployeeSaySettings settings, CancellationToken token)
        {
            AgentTask? task = await PostAsync<AgentTask>("/api/v1/agent-tasks", new AgentTaskCreateRequest { Employee = employee.Id, Text = settings.Message.Trim() }).ConfigureAwait(false);
            if (task == null) return 1;
            bool json = IsJsonMode(settings);
            if (!json) AnsiConsole.MarkupLine("[dim]Task " + Markup.Escape(task.Id) + ", sent to the agent of " + Markup.Escape(employee.Name) + "[/]");
            while (settings.Follow && !AgentTaskStates.IsFinal(task.State))
            {
                await Task.Delay(_PollMilliseconds, token).ConfigureAwait(false);
                AgentTaskDetail? detail = await GetAsync<AgentTaskDetail>("/api/v1/agent-tasks/" + Uri.EscapeDataString(task.Id)).ConfigureAwait(false);
                if (detail == null) return 1;
                task = detail.Task;
            }

            if (json) WriteResponseJson(task);
            else if (!settings.Follow) AnsiConsole.MarkupLine("Read the answer with --follow next time, or with: armada a2a tasks " + Markup.Escape(task.Id));
            else if (task.State == AgentTaskStateEnum.Completed) AnsiConsole.MarkupLine("[bold]" + Markup.Escape(employee.Name) + "[/] [dim](an agent outside Armada; check it before you act on it)[/]\n" + Markup.Escape(UntrustedContent.Unwrap(task.ResultText) ?? ""));
            else HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(employee.Name + " did not finish the task: " + (task.ErrorText ?? task.State.ToString())) + "[/]");
            return AgentTaskStates.IsFinal(task.State) && task.State != AgentTaskStateEnum.Completed ? 1 : 0;
        }
    }
}
