namespace Armada.Helm.Commands
{
    using System;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Organization;

    /// <summary>
    /// Base of the commands about one employee.
    /// </summary>
    /// <typeparam name="T">Settings type.</typeparam>
    public abstract class EmployeeCommandBase<T> : BaseCommand<T> where T : OutputSettings
    {
        /// <summary>
        /// Write when the employee wakes by itself next, or that nothing wakes it.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>Task.</returns>
        protected async Task WriteNextWakeAsync(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            if (employee.Status == EmployeeStatusEnum.Retired || employee.RuntimeKind == EmployeeRuntimeKindEnum.Remote) return;
            NextWake? next = await GetAsync<NextWake>("/api/v1/employees/" + Uri.EscapeDataString(employee.Id) + "/next-wake").ConfigureAwait(false);
            if (next == null) return;
            AnsiConsole.MarkupLine(Markup.Escape(NextWakeWords.Of(next)));
            string idle = NextWakeWords.Idle(next);
            if (idle.Length > 0) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(idle) + "[/]");
        }

        /// <summary>
        /// Read an employee by id or by name.
        /// </summary>
        /// <param name="idOrName">Employee id (emp_ prefix) or name.</param>
        /// <returns>The employee, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">When the id or name is missing.</exception>
        protected async Task<Employee?> ReadEmployeeAsync(string idOrName)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) throw new ArgumentNullException(nameof(idOrName));
            string wanted = idOrName.Trim();
            string path = wanted.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal) ? wanted : "by-name/" + Uri.EscapeDataString(wanted);
            return await GetAsync<Employee>("/api/v1/employees/" + path).ConfigureAwait(false);
        }

        /// <summary>
        /// The path of an employee for an update.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The path.</returns>
        /// <exception cref="ArgumentNullException">When the employee is missing.</exception>
        protected static string PathOf(Employee employee)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return "/api/v1/employees/" + Uri.EscapeDataString(employee.Id);
        }

        /// <summary>
        /// Print what retiring an employee would do: its reports, open work and permissions, and why it cannot be retired.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="request">The retirement.</param>
        /// <returns>True when it can be retired.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        protected async Task<bool> PreviewRetireAsync(Employee employee, RetireRequest request)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(request);
            RetirePreview? preview = await PostAsync<RetirePreview>(PathOf(employee) + "/retire/preview", request).ConfigureAwait(false);
            if (preview == null) return false;
            AnsiConsole.WriteLine(TreeOperationText.Retire(OrganizationWords.English, preview));
            return preview.Refusals.Count == 0;
        }
    }
}
