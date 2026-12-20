namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Net.Http;
    using System.Runtime.InteropServices;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Check Admiral server status (the target's unauthenticated health endpoint).
    /// </summary>
    [Description("Check Admiral server status")]
    public class ServerStatusCommand : BaseCommand<ServerStatusSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ServerStatusSettings settings, CancellationToken cancellationToken)
        {
            AdmiralTarget target = GetTarget();
            try
            {
                using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                HttpResponseMessage resp = await client.GetAsync(GetBaseUrl() + "/api/v1/status/health", cancellationToken).ConfigureAwait(false);
                if (resp.IsSuccessStatusCode)
                {
                    AnsiConsole.MarkupLine("[green]Admiral server is running![/]");
                    AnsiConsole.MarkupLine("[dodgerblue1]Health:[/] healthy");
                    Armada.Server.Responses.ServerHealth? health = ReadHealth(await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
                    if (!String.IsNullOrEmpty(health?.Version))
                        AnsiConsole.MarkupLine("[dodgerblue1]Version:[/] " + Markup.Escape(health.Version + (String.IsNullOrEmpty(health.CommitHash) ? "" : ", commit " + (health.CommitHash.Length > 12 ? health.CommitHash.Substring(0, 12) : health.CommitHash))));
                    if (!target.IsLocal) AnsiConsole.MarkupLine("[dodgerblue1]Target:[/] " + Markup.Escape(target.Describe()));
                }
                else
                {
                    HelmConsole.Error.MarkupLine("[red]Admiral server returned unhealthy status.[/]");
                    return 1;
                }
            }
            catch (HttpRequestException)
            {
                HelmConsole.Error.MarkupLine("[red]Admiral server is not reachable.[/]");
                AnsiConsole.MarkupLine($"[dim]  Tried: {Markup.Escape(GetBaseUrl())}[/]");
                return 1;
            }
            catch (TaskCanceledException)
            {
                HelmConsole.Error.MarkupLine("[red]Admiral server did not answer within 5 seconds.[/]");
                AnsiConsole.MarkupLine($"[dim]  Tried: {Markup.Escape(GetBaseUrl())}[/]");
                return 1;
            }

            return 0;
        }

        private static Armada.Server.Responses.ServerHealth? ReadHealth(string json)
        {
            try
            {
                return System.Text.Json.JsonSerializer.Deserialize<Armada.Server.Responses.ServerHealth>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            catch (System.Text.Json.JsonException)
            {
                return null;
            }
        }
    }
}
