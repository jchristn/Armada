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
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.Publishing;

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
            EntityNames names = await ReadNamesAsync(grants.SelectMany(g => g.Scopes.Select(s => (string?)s.Value))).ConfigureAwait(false);
            table.AddColumn(ListNotes.NamedColumn("Secret and grant", grants.Select(g => g.Id)));
            foreach (string column in new[] { "Receives it", "For", "State" }) table.AddColumn(column);
            foreach (SecretGrant grant in grants)
                table.AddRow(ListNotes.Named(grant.SecretName ?? grant.SecretId, grant.Id), Markup.Escape((grant.GranteeName ?? "-") + "\n" + OrganizationWords.English.T(SecretText.Delivery(grant.DeliveryMode)) + (grant.VariableName == null ? "" : ": " + grant.VariableName)),
                    Markup.Escape(SecretText.Scopes(OrganizationWords.English, grant.Scopes, names.ById, names.ById)),
                    Markup.Escape(SecretText.State(grant.State)) + (grant.ExpiresUtc == null ? "" : "\nuntil " + grant.ExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            AnsiConsole.Write(table);
            foreach (string protects in grants.Select(g => g.Containment?.Protects).OfType<string>().Distinct(StringComparer.Ordinal)) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(protects) + "[/]");
            return 0;
        }
    }
}
