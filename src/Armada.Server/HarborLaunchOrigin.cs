namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.Database;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;

    /// <summary>
    /// Says who a Harbor job works for: its employee, its lineage and the executive behind that lineage. The Harbor shows it
    /// in its job list and decides nothing from it, so a lookup that fails leaves the field out and never stops a launch.
    /// </summary>
    internal static class HarborLaunchOrigin
    {
        private const string _Header = "[HarborLaunchOrigin] ";

        /// <summary>
        /// The executive whose organization a lineage works for.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive, or null for work a person started directly.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static async Task<Employee?> ExecutiveAsync(DatabaseDriver database, string? lineageId, LoggingModule logging, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(logging);
            try
            {
                string? id = await CliPermissionOrganization.ExecutiveOfAsync(database, lineageId, token).ConfigureAwait(false);
                return id == null ? null : await database.Employees.ReadAsync(id, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logging.Debug(_Header + "could not read the executive of lineage " + lineageId + ": " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Name the employee, the lineage and the executive of a conversation turn on the runtime that sends it to a Harbor.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="runtime">Runtime of the launch.</param>
        /// <param name="run">The run token the turn was given.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static async Task ApplyAsync(DatabaseDriver database, RemoteAgentRuntime runtime, RunToken run, LoggingModule logging, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(runtime);
            ArgumentNullException.ThrowIfNull(run);
            runtime.EmployeeId = run.EmployeeId;
            runtime.LineageId = run.LineageId;
            Employee? executive = await ExecutiveAsync(database, run.LineageId, logging, token).ConfigureAwait(false);
            runtime.ExecutiveId = executive?.Id;

            HarborLaunchDisplay display = runtime.Display?.Clone() ?? new HarborLaunchDisplay();
            display.ExecutiveName = executive?.Name;
            await DescribeEmployeeAsync(database, display, run.EmployeeId, executive, logging, token).ConfigureAwait(false);
            try
            {
                Turn? turn = run.TurnId == null ? null : await database.Turns.ReadAsync(run.TurnId, token).ConfigureAwait(false);
                if (turn != null) runtime.RevisionId = turn.RevisionId;
                if (turn?.InboxItemId != null)
                {
                    Wake? wake = (await database.Wakes.EnumerateByInboxItemsAsync(new List<string> { turn.InboxItemId }, token).ConfigureAwait(false)).FirstOrDefault();
                    if (wake != null)
                    {
                        runtime.JobKind = HarborJobKindEnum.Wake;
                        display.OrderTitle = (await database.StandingOrders.ReadAsync(wake.StandingOrderId, token).ConfigureAwait(false))?.Definition.Title;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logging.Debug(_Header + "could not read the employee of turn " + run.TurnId + ": " + ex.Message);
            }

            runtime.Display = display;
        }

        /// <summary>
        /// Name the employee a job works as on its display, with its title and its manager (AG-3.27). An executive has no
        /// manager shown. A lookup that fails leaves the fields as they were.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="display">The display to fill.</param>
        /// <param name="employeeId">The employee, or null to change nothing.</param>
        /// <param name="executive">The executive of the job's lineage, when already read, or null.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The display is null.</exception>
        internal static async Task DescribeEmployeeAsync(DatabaseDriver database, HarborLaunchDisplay display, string? employeeId, Employee? executive, LoggingModule logging, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(display);
            if (String.IsNullOrEmpty(employeeId)) return;
            try
            {
                Employee? employee = employeeId == executive?.Id ? executive : await database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
                if (employee == null) return;
                display.EmployeeName = employee.Name;
                display.EmployeeTitle = String.IsNullOrWhiteSpace(employee.Title) ? null : employee.Title!.Trim();
                if (String.IsNullOrEmpty(employee.ParentEmployeeId)) return;
                Employee? manager = employee.ParentEmployeeId == executive?.Id ? executive : await database.Employees.ReadAsync(employee.ParentEmployeeId, token).ConfigureAwait(false);
                display.ManagerName = manager?.Name;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logging.Debug(_Header + "could not read employee " + employeeId + " for the launch display: " + ex.Message);
            }
        }
    }
}
