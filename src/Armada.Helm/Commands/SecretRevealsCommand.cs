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
            foreach (string column in new[] { "When", "Secret", "Revealed by", "Token", "Scoped by", "Reason" }) table.AddColumn(column);
            foreach (Reveal reveal in reveals)
                table.AddRow(reveal.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Markup.Escape(reveal.SubjectId), Markup.Escape(reveal.RevealedByUserId),
                    Markup.Escape(reveal.TokenId ?? ""), Markup.Escape(reveal.ScopedByUserId ?? ""), Markup.Escape(reveal.Reason));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
