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
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Answer one item of the inbox, whatever its kind.
    /// </summary>
    [Description("Answer an inbox item with one of its options")]
    public class InboxAnswerCommand : BaseCommand<InboxAnswerSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InboxAnswerSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Days.HasValue && settings.Days.Value < 1) throw new ArgumentException("--days must be 1 or more.");
            string path = "/api/v1/inbox/" + Uri.EscapeDataString(settings.Id);
            string wanted = settings.Option.Trim().Replace('-', '_').ToLowerInvariant();
            bool json = IsJsonMode(settings);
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

            InboxAnswerRequest request = new InboxAnswerRequest
            {
                Option = wanted,
                Reason = settings.Reason,
                Choice = settings.Choice,
                SeenUtc = settings.Seen?.ToUniversalTime(),
                Confirm = confirmed,
                ExpiresUtc = settings.Days.HasValue ? DateTime.UtcNow.AddDays(settings.Days.Value) : null
            };
            InboxAnswer? answer = await PostAsync<InboxAnswer>(path + "/answer", request).ConfigureAwait(false);
            if (answer == null) return 1;
            if (json) WriteResponseJson(answer);
            else AnsiConsole.MarkupLine("[green]Answered:[/] " + Markup.Escape(answer.Option) + (String.IsNullOrEmpty(answer.Message) ? "" : ". " + Markup.Escape(answer.Message)));
            return 0;
        }
    }
}
