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
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List who revealed which secret, with the token and the admin who scoped it when a token asked.
    /// </summary>
    [Description("List who revealed which secret")]
    public class SecretRevealsCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<Reveal> reveals = (await EnumerateAllAsync<Reveal>("/api/v1/reveals/enumerate").ConfigureAwait(false) ?? new List<Reveal>())
                .Where(r => String.Equals(r.SubjectKind, Reveal.SecretKind, StringComparison.Ordinal)).ToList();
            if (IsJsonMode(settings))
            {
                WriteResponseJson(reveals);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Secret reveals (" + reveals.Count + ")", null);
            List<Secret> secrets = await EnumerateAllAsync<Secret>("/api/v1/secrets/enumerate").ConfigureAwait(false) ?? new List<Secret>();
            EntityNames names = await ReadNamesAsync(reveals.SelectMany(r => new[] { r.RevealedByUserId, r.ScopedByUserId })).ConfigureAwait(false);
            table.AddColumn(new TableColumn("When").Width(10));
            table.AddColumn(ListNotes.NamedColumn("Secret", reveals.Select(r => r.SubjectId)));
            table.AddColumn(ListNotes.NamedColumn("Shown to, and why", reveals.Select(r => r.TokenId ?? "")));
            foreach (Reveal reveal in reveals)
                table.AddRow(ListNotes.When(reveal.CreatedUtc), ListNotes.Named(secrets.FirstOrDefault(s => s.Id == reveal.SubjectId)?.Name ?? "Deleted", reveal.SubjectId),
                    ListNotes.Named(names.Of(reveal.RevealedByUserId) + ": " + reveal.Reason + (reveal.ScopedByUserId == null ? "" : " (token allowed by " + names.Of(reveal.ScopedByUserId) + ")"), reveal.TokenId ?? ""));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
