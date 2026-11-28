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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List runtime logins.
    /// </summary>
    [Description("List runtime logins")]
    public class RuntimeLoginListCommand : RuntimeLoginCommandBase<RuntimeLoginListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, RuntimeLoginListSettings settings, CancellationToken cancellationToken)
        {
            List<string> query = new List<string>();
            if (!String.IsNullOrWhiteSpace(settings.Runtime))
            {
                if (!AgentRuntimeParser.TryParse(settings.Runtime, out AgentRuntimeEnum runtime))
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.Runtime)) + "[/]");
                    return 1;
                }

                query.Add("runtime=" + runtime);
            }

            if (!String.IsNullOrWhiteSpace(settings.Status))
            {
                if (!Enum.TryParse<RuntimeLoginStatusEnum>(settings.Status.Trim(), true, out RuntimeLoginStatusEnum status) || !Enum.IsDefined(typeof(RuntimeLoginStatusEnum), status))
                {
                    HelmConsole.Error.MarkupLine("[red]--status must be one of: " + String.Join(", ", Enum.GetNames(typeof(RuntimeLoginStatusEnum))) + ".[/]");
                    return 1;
                }

                query.Add("status=" + status);
            }

            if (!String.IsNullOrWhiteSpace(settings.Harbor)) query.Add("harborId=" + Uri.EscapeDataString(settings.Harbor.Trim()));
            if (settings.AdmiralHost) query.Add("admiralHostOnly=true");
            if (!String.IsNullOrWhiteSpace(settings.Name)) query.Add("name=" + Uri.EscapeDataString(settings.Name.Trim()));
            query.Add("sortBy=Name");
            query.Add("includeUsage=true");
            query.Add("order=CreatedAscending");
            if (!settings.PageSize.HasValue) query.Add("pageSize=100");

            string path = AppendPagination("/api/v1/runtime-logins?" + String.Join("&", query), settings);
            EnumerationResult<RuntimeLogin>? page = await GetAsync<EnumerationResult<RuntimeLogin>>(path).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return page == null ? 1 : 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No runtime logins found.[/]");
                AnsiConsole.MarkupLine("Captains without a login use the host default login. Add one with [green]armada runtime-login add <name> --runtime claude[/],");
                AnsiConsole.MarkupLine("or find existing ones with [green]armada runtime-login discover[/].");
                return 0;
            }

            RuntimeLoginRendering.WriteTable(page);
            return 0;
        }
    }
}
