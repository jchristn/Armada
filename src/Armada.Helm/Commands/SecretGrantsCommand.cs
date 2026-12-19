namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List who may use which secret, where and how.
    /// </summary>
    [Description("List who may use which secret")]
    public class SecretGrantsCommand : BaseCommand<SecretGrantsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, SecretGrantsSettings settings, CancellationToken cancellationToken)
        {
            List<SecretGrant> grants = await EnumerateAllAsync<SecretGrant>("/api/v1/secret-grants/enumerate", query: new SecretGrantQuery { IncludeRevoked = settings.All }).ConfigureAwait(false) ?? new List<SecretGrant>();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(grants);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Secret grants (" + grants.Count + ")", null);
            foreach (string column in new[] { "Secret", "Receives it", "Where", "As", "State", "Ends", "Id" }) table.AddColumn(column);
            foreach (SecretGrant grant in grants)
                table.AddRow(Markup.Escape(grant.SecretName ?? grant.SecretId), Markup.Escape(grant.GranteeName ?? ""), Markup.Escape(String.Join(", ", grant.Scopes.Select(s => s.Kind + " " + s.Value))),
                    Markup.Escape(grant.DeliveryMode + (grant.VariableName == null ? "" : " " + grant.VariableName)), grant.State.ToString(),
                    grant.ExpiresUtc?.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "-", Markup.Escape(grant.Id));
            AnsiConsole.Write(table);
            foreach (string protects in grants.Select(g => g.Containment?.Protects).OfType<string>().Distinct(StringComparer.Ordinal)) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(protects) + "[/]");
            return 0;
        }
    }
}
