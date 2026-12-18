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
    /// List who revealed which token.
    /// </summary>
    [Description("List who revealed which token")]
    public class TokenRevealsCommand : BaseCommand<OutputSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, OutputSettings settings, CancellationToken cancellationToken)
        {
            List<Reveal> reveals = await EnumerateAllAsync<Reveal>("/api/v1/reveals/enumerate").ConfigureAwait(false) ?? new List<Reveal>();
            if (settings.Json)
            {
                WriteResponseJson(reveals);
                return 0;
            }

            Table table = TableRenderer.CreateTable("Reveals (" + reveals.Count + ")", null);
            foreach (string column in new[] { "When", "Token", "Owner", "Revealed by", "Reason" }) table.AddColumn(column);
            foreach (Reveal reveal in reveals)
                table.AddRow(reveal.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Markup.Escape(reveal.SubjectId), Markup.Escape(reveal.OwnerUserId ?? ""), Markup.Escape(reveal.RevealedByUserId), Markup.Escape(reveal.Reason));
            AnsiConsole.Write(table);
            return 0;
        }
    }
}
