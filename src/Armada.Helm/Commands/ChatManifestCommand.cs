namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Print or save what creates the app at Slack or Teams.
    /// </summary>
    [Description("Print or save what creates the app at Slack or Teams")]
    public class ChatManifestCommand : ChatCommandBase<ChatManifestSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ChatManifestSettings settings, CancellationToken cancellationToken)
        {
            ChatProviderEnum provider = BlackBoxCli.ParseEnum<ChatProviderEnum>("<SERVICE>", settings.Service) ?? throw new ArgumentException("Name Slack or Teams.");
            string? connectionId = await ConnectionIdAsync(settings.Connection).ConfigureAwait(false);
            string query = ArmadaQueryString.FromPairs(new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("name", settings.Name), new KeyValuePair<string, string?>("connectionId", connectionId),
                new KeyValuePair<string, string?>("appId", settings.AppId), new KeyValuePair<string, string?>("address", settings.Address)
            });
            ChatAppManifest? manifest = await GetAsync<ChatAppManifest>("/api/v1/chat/manifests/" + provider + query).ConfigureAwait(false);
            if (manifest == null) return 1;
            if (IsJsonMode(settings))
            {
                WriteResponseJson(manifest);
                return 0;
            }

            bool slack = provider == ChatProviderEnum.Slack;
            if (!String.IsNullOrWhiteSpace(settings.Output))
            {
                if (File.Exists(settings.Output) && !settings.Force)
                {
                    HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(settings.Output) + " exists.[/] Use --force to replace it.");
                    return 1;
                }

                bool package = settings.Output.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                if (package && manifest.Package == null) throw new ArgumentException("Slack takes the manifest as text. Save it with --output manifest.json.");
                await File.WriteAllBytesAsync(settings.Output, package ? Convert.FromBase64String(manifest.Package!) : Encoding.UTF8.GetBytes(manifest.Content), cancellationToken).ConfigureAwait(false);
                AnsiConsole.MarkupLine("[green]Saved[/] " + Markup.Escape(settings.Output));
            }
            else
            {
                // Not through the table renderer, which would wrap it: it is pasted or piped as it is.
                AnsiConsole.Profile.Out.Writer.WriteLine(manifest.Content);
            }

            if (slack)
            {
                HelmConsole.Error.MarkupLine("On https://api.slack.com/apps choose Create New App, From a manifest, and");
                HelmConsole.Error.MarkupLine("paste this. Then make the app's two tokens:");
                HelmConsole.Error.MarkupLine("  1. App-level token (xapp-), which the manifest cannot make: Basic");
                HelmConsole.Error.MarkupLine("     Information, App-Level Tokens, Generate Token and Scopes, add the scope");
                HelmConsole.Error.MarkupLine("     connections:write, Generate.");
                HelmConsole.Error.MarkupLine("  2. Bot token (xoxb-): Install App, Install to Workspace, Allow, then copy");
                HelmConsole.Error.MarkupLine("     the Bot User OAuth Token.");
                HelmConsole.Error.MarkupLine("Then run [green]armada chat connection add <name> --provider Slack[/], which asks");
                HelmConsole.Error.MarkupLine("for both without echo.");
            }
            else HelmConsole.Error.MarkupLine("Import the app package into the Teams Developer Portal (" + Markup.Escape(manifest.CreateUrl) + "), or upload it in Teams." + (settings.Output?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true ? "" : " Save it with --output " + Markup.Escape(manifest.PackageFileName ?? "armada-teams.zip") + "."));
            if (manifest.MessagingEndpoint != null) HelmConsole.Error.MarkupLine("Enter this as the messaging endpoint of the bot: " + Markup.Escape(manifest.MessagingEndpoint));
            if (manifest.Note != null) HelmConsole.Error.MarkupLine("[gold1]" + Markup.Escape(manifest.Note) + "[/]");
            return 0;
        }
    }
}
