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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Show advice about the organization. Changes nothing.
    /// </summary>
    [Description("Show advice about the organization")]
    public class OrgAdviceCommand : EmployeeCommandBase<OrgAdviceSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OrgAdviceSettings settings, CancellationToken cancellationToken)
        {
            OrganizationAdviceQuery query = settings.ApplyPaging(new OrganizationAdviceQuery(), 100);
            List<string> parts = PagingArguments.Parts(query);
            if (!String.IsNullOrWhiteSpace(settings.Kind)) parts.Add("kind=" + Uri.EscapeDataString(settings.Kind.Trim()));
            if (!String.IsNullOrWhiteSpace(settings.Name))
            {
                Employee? top = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
                if (top == null)
                {
                    HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                    return 1;
                }

                parts.Add("employeeId=" + Uri.EscapeDataString(top.Id));
            }

            EnumerationResult<OrganizationAdvice>? page = await GetAsync<EnumerationResult<OrganizationAdvice>>("/api/v1/organization/advice" + (parts.Count > 0 ? "?" + String.Join("&", parts) : "")).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]No advice.[/] The organization looks in order.");
                return 0;
            }

            foreach (OrganizationAdvice advice in page.Objects)
            {
                AnsiConsole.MarkupLine("[bold]" + Markup.Escape(Topic(advice.Kind)) + "[/]: " + Markup.Escape(advice.Message));
                AnsiConsole.MarkupLine("     [dim]" + Markup.Escape(advice.Suggestion) + "[/]");
            }

            TableRenderer.RenderPaginationHeader(page);
            return 0;
        }

        private static string Topic(OrganizationAdviceKindEnum kind)
        {
            switch (kind)
            {
                case OrganizationAdviceKindEnum.Idle: return "No work";
                case OrganizationAdviceKindEnum.AtSpanLimit: return "Many direct reports";
                case OrganizationAdviceKindEnum.DuplicateDefinition: return "Two employees alike";
                case OrganizationAdviceKindEnum.NoCaptain: return "Nothing can run it";
                default: return "Card incomplete";
            }
        }
    }
}
