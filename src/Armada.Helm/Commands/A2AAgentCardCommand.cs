namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Helm.Infrastructure;
    using Voltaic.A2A;

    /// <summary>
    /// <c>armada a2a agent-card &lt;url&gt;</c>: read the Agent Card an agent serves.
    /// </summary>
    [Description("Read the Agent Card an A2A agent serves, and verify its signature")]
    public class A2AAgentCardCommand : A2ACommandBase<A2AUrlSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, A2AUrlSettings settings, CancellationToken cancellationToken)
        {
            string? agent = await AgentUrlAsync(settings.Url).ConfigureAwait(false);
            if (agent == null)
            {
                HelmConsole.Error.MarkupLine("[red]No exposed employee has that name.[/]");
                return 1;
            }

            string url = agent.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? agent : agent + "/.well-known/agent-card.json";
            using HttpClient http = CreateA2AClient(settings, url);
            using HttpResponseMessage response = await http.GetAsync(url, cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                HelmConsole.Error.MarkupLine("[red]" + Markup.Escape((int)response.StatusCode + " from " + url) + "[/]");
                return 1;
            }

            AgentCard? card = JsonSerializer.Deserialize<AgentCard>(body);
            if (IsJsonMode(settings) || card == null)
            {
                Console.WriteLine(body);
                return card == null ? 1 : 0;
            }

            A2ARendering.WriteCard(card, response.Headers.ETag?.Tag);
            return await VerifyAsync(http, settings, agent, card, body, cancellationToken).ConfigureAwait(false);
        }

        private static async Task<int> VerifyAsync(HttpClient http, A2AUrlSettings settings, string agent, AgentCard card, string body, CancellationToken token)
        {
            if (card.Signatures == null || card.Signatures.Count == 0) return 0;
            string? keySetUrl = settings.KeySetUrl ?? AdmiralKeySetUrl(agent);
            if (keySetUrl == null)
            {
                AnsiConsole.MarkupLine("[yellow]Not verified: give the key set with --jwks.[/]");
                return 0;
            }

            using HttpResponseMessage keys = await http.GetAsync(keySetUrl, token).ConfigureAwait(false);
            if (!keys.IsSuccessStatusCode)
            {
                AnsiConsole.MarkupLine("[yellow]Not verified: " + Markup.Escape((int)keys.StatusCode + " from " + keySetUrl) + "[/]");
                return 0;
            }

            A2AJsonWebKeySet set = A2AJsonWebKeySet.Parse(await keys.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            A2ACardVerificationResult result = await new A2ACardVerifier(new A2ATrustedCardKeys(set.Keys.ToArray())).VerifyAsync(body, token).ConfigureAwait(false);
            if (result.IsValid)
            {
                AnsiConsole.MarkupLine("[green]Signature verified[/] with " + Markup.Escape(keySetUrl));
                return 0;
            }

            HelmConsole.Error.MarkupLine("[red]The signature does not verify: " + Markup.Escape(result.Error ?? "") + "[/]");
            return 1;
        }

        // An Admiral serves the keys of /a2a/{tenant}/{handle} at /a2a/{tenant}/.well-known/jwks.json.
        private static string? AdmiralKeySetUrl(string agent)
        {
            string address = agent.EndsWith("/.well-known/agent-card.json", StringComparison.OrdinalIgnoreCase) ? agent.Substring(0, agent.Length - "/.well-known/agent-card.json".Length) : agent;
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri)) return null;
            string[] segments = uri.AbsolutePath.Trim('/').Split('/');
            if (segments.Length < 3 || segments[segments.Length - 3] != "a2a") return null;
            return address.Substring(0, address.LastIndexOf('/')) + "/.well-known/jwks.json";
        }
    }
}
