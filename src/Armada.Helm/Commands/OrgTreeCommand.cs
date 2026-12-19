namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show who reports to whom.
    /// </summary>
    [Description("Show who reports to whom")]
    public class OrgTreeCommand : EmployeeCommandBase<OrgTreeSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgTreeSettings settings, CancellationToken cancellationToken)
        {
            string retired = settings.IncludeRetired ? "includeRetired=true" : "";
            if (!String.IsNullOrWhiteSpace(settings.Name))
            {
                Employee? top = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
                if (top == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                    return 1;
                }

                OrganizationTreeNode? team = await GetAsync<OrganizationTreeNode>("/api/v1/organization/tree/" + Uri.EscapeDataString(top.Id) + (retired.Length > 0 ? "?" + retired : "")).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteJson(team);
                else if (team != null) Write(new List<OrganizationTreeNode> { team });
                return 0;
            }

            string path = "/api/v1/organization/tree" + PagingArguments.Querystring(settings.ApplyPaging(new PagedQuery(), OrganizationTreeService.DefaultPageSize)) + (retired.Length > 0 ? "&" + retired : "");
            EnumerationResult<OrganizationTreeNode>? page = await GetAsync<EnumerationResult<OrganizationTreeNode>>(path).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No employees found.[/]");
                return 0;
            }

            Write(page.Objects);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private static void Write(List<OrganizationTreeNode> roots)
        {
            foreach (OrganizationTreeNode root in roots)
            {
                Tree tree = new Tree(Label(root));
                tree.Guide = TreeGuide.Line;
                foreach (OrganizationTreeNode report in root.Reports) Add(tree.AddNode(Label(report)), report);
                AnsiConsole.Write(tree);
            }
        }

        private static void Add(TreeNode parent, OrganizationTreeNode node)
        {
            foreach (OrganizationTreeNode report in node.Reports) Add(parent.AddNode(Label(report)), report);
        }

        // Most specialists are only ever asked, so it is said for those that wake and for the executives.
        private static bool Wakes(OrganizationTreeNode node)
        {
            return node.NextWake != null && node.Employee.Status != EmployeeStatusEnum.Retired && (node.NextWake.DueUtc.HasValue || node.Employee.HasOffice);
        }

        private static string Label(OrganizationTreeNode node)
        {
            Employee employee = node.Employee;
            return "[bold]" + Markup.Escape(employee.Name) + "[/]"
                + (String.IsNullOrEmpty(employee.Title) ? "" : ", " + Markup.Escape(employee.Title))
                + (employee.Duties.Count == 0 ? "" : " [dim](" + OrganizationWords.Duties(employee.Duties) + ")[/]")
                + (employee.Status == EmployeeStatusEnum.Active ? "" : " [gold1]" + employee.Status + "[/]")
                + " [dim]" + Markup.Escape(employee.Id) + "[/]"
                + (Wakes(node) ? " [dim]" + Markup.Escape(NextWakeWords.Of(node.NextWake!)) + "[/]" : "");
        }
    }
}
