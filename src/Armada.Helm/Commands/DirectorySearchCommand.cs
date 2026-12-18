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
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Search the directory.
    /// </summary>
    [Description("Find employees by duty, skill, tag or words")]
    public class DirectorySearchCommand : EmployeeCommandBase<DirectorySearchSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, DirectorySearchSettings settings, CancellationToken cancellationToken)
        {
            string? from = null;
            if (!String.IsNullOrWhiteSpace(settings.From))
            {
                Employee? employee = await ReadEmployeeAsync(settings.From).ConfigureAwait(false);
                if (employee == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                    return 1;
                }

                from = employee.Id;
            }

            List<string> parts = new List<string>();
            Add(parts, "duty", settings.Duty);
            Add(parts, "skill", settings.Skill);
            Add(parts, "tag", settings.Tag);
            Add(parts, "text", settings.Text);
            Add(parts, "from", from);
            parts.AddRange(PagingArguments.Parts(settings.ApplyPaging(new PagedQuery(), 25)));
            EnumerationResult<DirectoryEntry>? page = await GetAsync<EnumerationResult<DirectoryEntry>>("/api/v1/directory" + (parts.Count == 0 ? "" : "?" + String.Join("&", parts))).ConfigureAwait(false);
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

            Table table = new Table().AddColumn("Name").AddColumn("Duties").AddColumn("Skills").AddColumn("Manager").AddColumn("How to reach it");
            foreach (DirectoryEntry entry in page.Objects)
            {
                table.AddRow(
                    Markup.Escape(entry.Name + (String.IsNullOrEmpty(entry.Title) ? "" : ", " + entry.Title)) + "\n[dim]" + Markup.Escape(entry.EmployeeId) + "[/]",
                    OrganizationWords.Duties(entry.Duties),
                    entry.Skills.Count == 0 ? "-" : Markup.Escape(String.Join(", ", entry.Skills)),
                    Markup.Escape(entry.ManagerName ?? "-"),
                    Markup.Escape(entry.Reach == null ? "-" : entry.Reach.Text));
            }

            AnsiConsole.Write(table);
            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private static void Add(List<string> parts, string name, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value)) parts.Add(name + "=" + Uri.EscapeDataString(value.Trim()));
        }
    }
}
