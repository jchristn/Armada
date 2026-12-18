namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List tokens without their values.
    /// </summary>
    [Description("List tokens without their values")]
    public class TokenListCommand : BaseCommand<TokenListSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, TokenListSettings settings, CancellationToken cancellationToken)
        {
            List<Credential> credentials = await EnumerateAllAsync<Credential>("/api/v1/credentials/enumerate").ConfigureAwait(false) ?? new List<Credential>();
            if (!settings.Sessions) credentials = credentials.Where(credential => credential.Kind != CredentialKindEnum.Session).ToList();
            if (settings.Json)
            {
                WriteResponseJson(credentials);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Tokens (" + credentials.Count + ")", null);
            foreach (string column in new[] { "Id", "Name", "Kind", "Owner", "State", "Last used" }) table.AddColumn(column);
            foreach (Credential credential in credentials)
            {
                string state = !credential.Active ? "[red]off[/]"
                    : credential.ExpiresUtc != null && credential.ExpiresUtc <= DateTime.UtcNow ? "[red]expired[/]"
                    : credential.ExpiresUtc != null ? "until " + credential.ExpiresUtc.Value.ToLocalTime().ToString("yyyy-MM-dd")
                    : credential.IssuedBeforeUpgrade ? "[gold1]issued before 2.0[/]" : "active";
                table.AddRow(Markup.Escape(credential.Id), Markup.Escape(credential.Name ?? ""), credential.Kind + (credential.Scope == null ? "" : " " + Markup.Escape(credential.Scope)),
                    Markup.Escape(credential.UserId), state, credential.LastUsedUtc == null ? "[dim]never[/]" : credential.LastUsedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
            }

            AnsiConsole.Write(table);
            if (credentials.Any(credential => credential.IssuedBeforeUpgrade))
                AnsiConsole.MarkupLine("[gold1]Some tokens were issued by a 1.x release.[/] Its backups hold them in the clear. Replace them with: armada token rotate --issued-before-upgrade");
            return 0;
        }
    }
}
