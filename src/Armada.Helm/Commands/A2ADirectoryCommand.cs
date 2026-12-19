namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;
    using Voltaic.A2A;

    /// <summary>
    /// <c>armada a2a directory &lt;url&gt;</c>: the Agent Cards an Admiral's tenant shows this caller.
    /// </summary>
    [Description("List the Agent Cards an Admiral's tenant shows you (its /a2a/{tenant} address)")]
    public class A2ADirectoryCommand : A2ACommandBase<A2ADirectorySettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, A2ADirectorySettings settings, CancellationToken cancellationToken)
        {
            if (!IsUrl(settings.Url))
            {
                HelmConsole.Error.MarkupLine("[red]Give the tenant's address, for example https://armada.example.com/a2a/default.[/]");
                return 1;
            }

            string url = settings.Url.Trim().TrimEnd('/') + "?maxResults=" + (settings.MaxResults ?? 50)
                + (String.IsNullOrEmpty(settings.ContinuationToken) ? "" : "&continuationToken=" + Uri.EscapeDataString(settings.ContinuationToken));
            using HttpClient http = CreateA2AClient(settings, url);
            using HttpResponseMessage response = await http.GetAsync(url, cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(DescribeFailure(url, response.StatusCode)) + "[/]");
                return 1;
            }

            if (IsJsonMode(settings))
            {
                Console.WriteLine(body);
                return 0;
            }

            A2ADirectoryListing page = JsonSerializer.Deserialize<A2ADirectoryListing>(body, A2AJson.DefaultOptions) ?? new A2ADirectoryListing();
            Table table = new Table().AddColumn("Name").AddColumn("Address").AddColumn("Skills");
            foreach (AgentCard card in page.Agents)
            {
                string address = card.SupportedInterfaces.Count > 0 ? card.SupportedInterfaces[0].Url : "";
                table.AddRow(Markup.Escape(card.Name), Markup.Escape(address), card.Skills.Count.ToString());
            }

            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine(page.Agents.Count + " of " + page.TotalSize
                + (String.IsNullOrEmpty(page.ContinuationToken) ? "" : "; next page: --continuation-token " + Markup.Escape(page.ContinuationToken)));
            return 0;
        }
    }
}
