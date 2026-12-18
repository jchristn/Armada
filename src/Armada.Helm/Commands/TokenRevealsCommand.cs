namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Net.Http;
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
            List<Reveal> reveals = (await EnumerateAllAsync<Reveal>("/api/v1/reveals/enumerate").ConfigureAwait(false) ?? new List<Reveal>())
                .Where(r => !String.Equals(r.SubjectKind, Reveal.SecretKind, StringComparison.Ordinal)).ToList();
            if (settings.Json)
            {
                WriteResponseJson(reveals);
                return 0;
            }

            // People and tokens by name where the caller may list them; ids otherwise.
            Dictionary<string, string> people = await NamesAsync<UserMaster>("/api/v1/users/enumerate", u => u.Id, u => u.Email).ConfigureAwait(false);
            Dictionary<string, string> tokens = await NamesAsync<Credential>("/api/v1/credentials/enumerate", c => c.Id, c => c.Name ?? "").ConfigureAwait(false);
            Table table = TableRenderer.CreateTable("Reveals (" + reveals.Count + ")", null);
            foreach (string column in new[] { "When", "Token", "Owner", "Revealed by", "Reason" }) table.AddColumn(column);
            foreach (Reveal reveal in reveals)
                table.AddRow(reveal.CreatedUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), Markup.Escape(NameOf(tokens, reveal.SubjectId)), Markup.Escape(NameOf(people, reveal.OwnerUserId ?? "")),
                    Markup.Escape(NameOf(people, reveal.RevealedByUserId)), Markup.Escape(reveal.Reason));
            AnsiConsole.Write(table);
            return 0;
        }

        private async Task<Dictionary<string, string>> NamesAsync<T>(string path, Func<T, string> id, Func<T, string> name)
        {
            try
            {
                List<T> rows = await EnumerateAllAsync<T>(path).ConfigureAwait(false) ?? new List<T>();
                return rows.Where(row => !String.IsNullOrEmpty(name(row))).GroupBy(id).ToDictionary(g => g.Key, g => name(g.First()), StringComparer.Ordinal);
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is HttpRequestException)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }
        }

        private static string NameOf(Dictionary<string, string> names, string id)
        {
            return names.TryGetValue(id, out string? name) ? name : id;
        }
    }
}
