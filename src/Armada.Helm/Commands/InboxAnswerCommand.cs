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
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Answer one item of the inbox, whatever its kind, or several items with the same answer.
    /// </summary>
    [Description("Answer an inbox item with one of its options")]
    public class InboxAnswerCommand : BaseCommand<InboxAnswerSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InboxAnswerSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Days.HasValue && settings.Days.Value < 1) throw new ArgumentException("--days must be 1 or more.");
            string wanted = settings.Option.Trim().Replace('-', '_').ToLowerInvariant();
            bool json = IsJsonMode(settings);
            List<string> ids = SplitIds(settings.Id);
            if (ids.Count == 0) throw new ArgumentException("Name the item to answer, as armada inbox lists it.");
            if (ids.Count > 1) return await AnswerSeveralAsync(ids, wanted, settings, json).ConfigureAwait(false);
            string path = "/api/v1/inbox/" + Uri.EscapeDataString(ids[0]);
            bool confirmed = settings.Yes;
            if (wanted == InboxKindCatalog.ApproveAndAllow && !confirmed)
            {
                InboxItemDetail? detail = await GetAsync<InboxItemDetail>(path).ConfigureAwait(false);
                StandingAllowPreview allow = detail?.Proposal?.StandingAllow ?? throw new ArgumentException("This item cannot be allowed from now on. Its options are: " + String.Join(", ", detail?.Options.Select(o => o.Name) ?? Array.Empty<string>()) + ".");
                string says = allow.EmployeeName + " will not ask again for " + allow.Kind + (allow.Scopes.Count == 0 ? "" : " (" + String.Join(", ", allow.Scopes.Select(s => s.Kind + "=" + s.Value)) + ")") + ". " + allow.KindText;
                if (!String.IsNullOrEmpty(detail.WaitingPeerName)) says += " " + detail.WaitingPeerName + ", an agent from outside, waits for this answer. What you allow here, it can have " + allow.EmployeeName + " do from now on too, and nobody is asked.";
                if (json || !AnsiConsole.Profile.Capabilities.Interactive)
                {
                    HelmConsole.Error.MarkupLine(Markup.Escape(says) + "\n[red]Add --yes to grant this.[/]");
                    return 1;
                }

                AnsiConsole.MarkupLine(Markup.Escape(says));
                confirmed = await AnsiConsole.ConfirmAsync("Grant this?", false, cancellationToken).ConfigureAwait(false);
                if (!confirmed) return 1;
            }

            InboxAnswer? answer = await PostAsync<InboxAnswer>(path + "/answer", Request(wanted, settings, confirmed)).ConfigureAwait(false);
            if (answer == null) return 1;
            if (json) WriteResponseJson(answer);
            else AnsiConsole.MarkupLine("[green]Answered:[/] " + Markup.Escape(answer.Option) + (String.IsNullOrEmpty(answer.Message) ? "" : ". " + Markup.Escape(answer.Message)));
            return 0;
        }

        /// <summary>
        /// The item IDs of the argument: one, or several separated by commas.
        /// </summary>
        /// <param name="text">The argument.</param>
        /// <returns>The IDs, in order, without repeats.</returns>
        internal static List<string> SplitIds(string? text)
        {
            return (text ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.Ordinal).ToList();
        }

        private static InboxAnswerRequest Request(string wanted, InboxAnswerSettings settings, bool confirmed)
        {
            return new InboxAnswerRequest
            {
                Option = wanted,
                Reason = settings.Reason,
                Choice = settings.Choice,
                SeenUtc = settings.Seen?.ToUniversalTime(),
                Confirm = confirmed,
                ExpiresUtc = settings.Days.HasValue ? DateTime.UtcNow.AddDays(settings.Days.Value) : null
            };
        }

        // Several items take one answer, each on its own; the password is asked once for all of them. One that is refused
        // says why and the others go on.
        private async Task<int> AnswerSeveralAsync(List<string> ids, string wanted, InboxAnswerSettings settings, bool json)
        {
            if (wanted == InboxKindCatalog.ApproveAndAllow) throw new ArgumentException("Allow from now on one item at a time: it grants something that each item names.");
            if (settings.Seen.HasValue) throw new ArgumentException("--seen belongs to one item. Answer that item on its own.");
            List<InboxAnswer> answered = new List<InboxAnswer>();
            int failed = 0;
            foreach (string id in ids)
            {
                try
                {
                    InboxAnswer? answer = await PostAsync<InboxAnswer>("/api/v1/inbox/" + Uri.EscapeDataString(id) + "/answer", Request(wanted, settings, false)).ConfigureAwait(false);
                    if (answer == null) { failed++; continue; }
                    answered.Add(answer);
                    if (!json) AnsiConsole.MarkupLine("[green]Answered:[/] " + Markup.Escape(id) + " " + Markup.Escape(answer.Option) + (String.IsNullOrEmpty(answer.Message) ? "" : ". " + Markup.Escape(answer.Message)));
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is AdmiralTargetException)
                {
                    failed++;
                    HelmConsole.Error.MarkupLine("[red]Not answered:[/] " + Markup.Escape(id) + ": " + Markup.Escape(ex.Message));
                }
            }

            if (json) WriteResponseJson(answered);
            else if (failed > 0) HelmConsole.Error.MarkupLine(Markup.Escape(failed + " of " + ids.Count + " were not answered."));
            return failed == 0 ? 0 : 1;
        }
    }
}
