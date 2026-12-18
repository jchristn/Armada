namespace Armada.Helm.Commands
{
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the secrets of the vault by name and kind, never with a value.
    /// </summary>
    [Description("List secrets without their values")]
    public class SecretListCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<Secret> secrets = await EnumerateAllAsync<Secret>("/api/v1/secrets/enumerate").ConfigureAwait(false) ?? new List<Secret>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(secrets);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Secrets (" + secrets.Count + ")", null);
            foreach (string column in new[] { "Name", "Kind", "Value", "Last revealed", "Id" }) table.AddColumn(column);
            foreach (Secret secret in secrets)
            {
                string value = !secret.HasValue ? "none" : secret.ValuePreview == null ? "stored" : "..." + secret.ValuePreview;
                table.AddRow(Markup.Escape(secret.Name), secret.Kind.ToString(), Markup.Escape(value), secret.LastRevealedUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "never", Markup.Escape(secret.Id));
            }

            AnsiConsole.Write(table);
            return 0;
        }
    }
}
