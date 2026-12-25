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
    using Armada.Helm.Rendering;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Show the "needs you" inbox: items across the fleet awaiting a decision or intervention.
    /// </summary>
    [Description("Show items awaiting your attention (reviews, failures, stalls)")]
    public class InboxCommand : BaseCommand<InboxSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, InboxSettings settings, CancellationToken cancellationToken)
        {
            List<InboxItem>? items = await EnumerateAllAsync<InboxItem>("/api/v1/inbox/enumerate", settings.Snoozed ? new EnumerationQuery { Status = nameof(InboxStatusEnum.Snoozed) } : null).ConfigureAwait(false);

            if (IsJsonMode(settings))
            {
                if (items != null) InboxListing.Record(GetTarget().BaseUrl, items, DateTime.UtcNow);
                WriteJson(items);
                return items == null ? 1 : 0;
            }

            if (items == null)
            {
                HelmConsole.Error.MarkupLine("[red]Unable to retrieve inbox.[/] Is the Admiral running?");
                return 1;
            }

            if (settings.CriticalOnly)
                items = items.Where(i => i.Severity == InboxSeverityEnum.Critical).ToList();

            if (settings.Snoozed && items.Count == 0)
            {
                AnsiConsole.MarkupLine("[dim]You put nothing aside.[/]");
                return 0;
            }

            if (items.Count == 0)
            {
                AnsiConsole.MarkupLine("[green]You are all caught up.[/] Nothing needs your attention right now.");
                return 0;
            }

            // Grouped as Needs You groups them: what asks for a decision, then problems, then notices. In each group the
            // critical first, then the oldest.
            items = items.OrderBy(i => i.Tier).ThenByDescending(i => i.Severity == InboxSeverityEnum.Critical).ThenBy(i => i.WaitingSinceUtc ?? DateTime.MaxValue).ToList();
            InboxListing.Record(GetTarget().BaseUrl, items, DateTime.UtcNow);
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape((settings.Snoozed ? "Put aside" : "Needs You") + " (" + items.Count + ")") + "[/]");
            foreach (IGrouping<InboxTierEnum, InboxItem> group in items.GroupBy(i => i.Tier))
            {
                Table table = TableRenderer.CreateTable(TierHeading(group.Key) + " (" + group.Count() + ")", null);
                table.AddColumn("Severity");
                table.AddColumn("Item");
                table.AddColumn("Detail");
                table.AddColumn("Answer");
                foreach (InboxItem item in group) table.AddRow(await RowAsync(item).ConfigureAwait(false));
                AnsiConsole.Write(table);
            }

            if (items.Any(i => i.Options.Count > 0))
            {
                AnsiConsole.MarkupLine("[dim]Answer with: armada inbox answer <id> <option> --reason \"why\". Hide one from you with: armada inbox snooze <id>[/]");
                AnsiConsole.MarkupLine("[dim]An item that changes after this list is not answered until you read it again.[/]");
            }
            if (items.Any(i => i.Options.Count == 0 && OtherCommand(i) != null)) AnsiConsole.MarkupLine("[dim]Where a command stands under the ID, run it with that ID, for example: armada release approve <id>[/]");
            if (items.Any(i => ModelAlertActionLines(i).Count > 0))
                AnsiConsole.MarkupLine("[dim]Model alerts are advisory: nothing changes until a suggested action is applied (dashboard, TUI, POST /api/v1/model-alerts/{id}/apply, or MCP).[/]");
            return 0;
        }

        /// <summary>
        /// The heading of a tier in the list, the words of Needs You.
        /// </summary>
        /// <param name="tier">The tier.</param>
        /// <returns>The heading.</returns>
        internal static string TierHeading(InboxTierEnum tier)
        {
            switch (tier)
            {
                case InboxTierEnum.Decision: return "Waiting for your approval";
                case InboxTierEnum.Problem: return "Needs intervention";
                default: return "Good to know";
            }
        }

        private async Task<string[]> RowAsync(InboxItem item)
        {
            string color = item.Severity switch
            {
                InboxSeverityEnum.Critical => "red",
                InboxSeverityEnum.Warning => "yellow",
                _ => "dim"
            };
            string detail = $"[dim]{Markup.Escape(item.Detail)}[/]";
            List<string> actions = ModelAlertActionLines(item);
            if (item.MissingKind.HasValue) detail += "\nMissing authority: " + item.MissingKind;
            string? peer = await WaitingPeerAsync(item).ConfigureAwait(false);
            if (peer != null) detail += "\n" + Markup.Escape("Who is waiting: " + peer + ", an agent from outside. Its task goes on once this is answered.");
            List<string> choices = EscalationChoiceLines(item);
            if (choices.Count > 0) detail += "\n" + Markup.Escape(String.Join("\n", choices));
            if (actions.Count > 0) detail += "\n" + String.Join("\n", actions.Select(Markup.Escape));
            return new[]
            {
                $"[{color}]{item.Severity}[/]",
                Markup.Escape(item.Title),
                detail,
                "[dim]" + Markup.Escape(item.EntityId ?? "") + "[/]" + (item.WaitingSinceUtc.HasValue ? "\n[dim]" + Markup.Escape(AskedText(item.WaitingSinceUtc.Value)) + "[/]" : "") + (item.Options.Count > 0 ? "\n" + Markup.Escape(OptionText(item)) : OtherCommand(item) is string command ? "\n" + Markup.Escape(command) : "")
            };
        }

        /// <summary>
        /// When an item was asked, to the second. --seen takes the exact time from armada inbox --json.
        /// </summary>
        /// <param name="waitingSinceUtc">When it was asked.</param>
        /// <returns>Text, unescaped.</returns>
        internal static string AskedText(DateTime waitingSinceUtc)
        {
            return "asked " + waitingSinceUtc.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + " UTC";
        }

        /// <summary>
        /// The options of an item as they are typed, each with what it does where the name alone does not say it.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Text, unescaped.</returns>
        internal static string OptionText(InboxItem item)
        {
            List<InboxAnswerWords> words = InboxAnswerWords.For(item);
            return words.Count == 0 ? String.Join(", ", item.Options) : String.Join("\n", words.Select(w => w.Option + ": " + w.Label));
        }

        /// <summary>
        /// The numbered choices of an escalation, as --choice takes them, the recommended one marked; empty for other items.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Lines, unescaped.</returns>
        internal static List<string> EscalationChoiceLines(InboxItem item)
        {
            List<string> lines = new List<string>();
            List<EscalationOption>? options = item?.Escalation?.Options;
            if (options == null || options.Count == 0) return lines;
            for (int i = 0; i < options.Count; i++)
                lines.Add("--choice " + (i + 1) + ": " + options[i].Label + (item!.Escalation!.Recommendation == i + 1 ? " (recommended)" : ""));
            return lines;
        }

        /// <summary>
        /// The command that settles an item which has no options of its own, or null. It takes the ID shown above it.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>The command without the ID.</returns>
        internal static string? OtherCommand(InboxItem item)
        {
            return item.Kind switch
            {
                InboxItemKinds.ReleaseApproval => "armada release approve",
                InboxItemKinds.Escalation => "armada escalation answer",
                InboxItemKinds.Dispute => "armada dispute decide",
                InboxItemKinds.GuardFreeze => "armada unfreeze",
                InboxItemKinds.PropagationLeft => "armada release settle",
                _ => null
            };
        }

        /// <summary>
        /// Plain-text lines describing a model alert item's suggested actions (label, then available or the reason it is
        /// unavailable) and its latest applied action; empty for other kinds.
        /// </summary>
        /// <param name="item">Inbox item.</param>
        /// <returns>Lines, unescaped.</returns>
        public static List<string> ModelAlertActionLines(InboxItem item)
        {
            List<string> lines = new List<string>();
            if (item == null || item.Kind != InboxItemKinds.ModelAlert || item.ModelAlert == null) return lines;
            foreach (ModelAlertSuggestedAction action in item.ModelAlert.SuggestedActions ?? new List<ModelAlertSuggestedAction>())
            {
                string state = action.Available
                    ? "available"
                    : "unavailable: " + (String.IsNullOrEmpty(action.UnavailableReason) ? "no reason given" : action.UnavailableReason);
                lines.Add("- " + action.Label + " [" + action.Action + "] " + (action.Recommended ? "(recommended) " : "") + "(" + state + ")");
            }

            ModelAlertActionRecord? last = item.ModelAlert.Actions?.LastOrDefault();
            if (last != null && !String.IsNullOrEmpty(last.Result)) lines.Add("Last action: " + last.Result);
            return lines;
        }

        private async Task<string?> WaitingPeerAsync(InboxItem item)
        {
            if (item.Kind != InboxItemKinds.Proposal || String.IsNullOrEmpty(item.EntityId)) return null;
            try
            {
                return (await GetAsync<InboxItemDetail>("/api/v1/inbox/" + Uri.EscapeDataString(item.EntityId)).ConfigureAwait(false))?.WaitingPeerName;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is AdmiralTargetException)
            {
                return null;
            }
        }
    }
}
