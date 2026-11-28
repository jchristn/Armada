namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Console rendering for a persona's routing lists.
    /// </summary>
    public static class PersonaRendering
    {
        /// <summary>
        /// Write the persona's name, captain priorities and escalation ladder.
        /// </summary>
        /// <param name="persona">Persona to render.</param>
        /// <param name="loginAccounts">Accounts by login ID, shown dim after a row's copyable <c>login=</c> spec; null
        /// shows the spec alone.</param>
        /// <exception cref="ArgumentNullException">When persona is null.</exception>
        public static void Write(Persona persona, IReadOnlyDictionary<string, string>? loginAccounts = null)
        {
            if (persona == null) throw new ArgumentNullException(nameof(persona));
            AnsiConsole.MarkupLine($"[bold]{Markup.Escape(persona.Name)}[/]" + (String.IsNullOrEmpty(persona.Description) ? "" : " " + Markup.Escape(persona.Description!)));
            AnsiConsole.MarkupLine("When a priority is unavailable: " + Markup.Escape(persona.PriorityAvailability == PersonaPriorityAvailabilityEnum.FallThrough ? "try lower priorities" : "wait for the first priority")
                + "; when all are unavailable: " + Markup.Escape(persona.PriorityExhaustion == PersonaPriorityExhaustionEnum.Wait ? "wait" : "use any eligible captain"));
            AnsiConsole.MarkupLine("Selection strategy: " + Markup.Escape(persona.SelectionStrategy.HasValue ? CaptainTargetText.StrategyLabel(persona.SelectionStrategy.Value) : "server setting"));
            WriteList("Captain priorities", persona.CaptainPriorities, "none (default captain order)", loginAccounts);
            WriteList("Escalation ladder", persona.EscalationLadder, "none (escalation uses the next tier up)", loginAccounts);
        }

        /// <summary>
        /// Write what each captain priority matches right now: captains matched, how many pass the router's rules, how
        /// many have a free slot, and why a row cannot run now.
        /// </summary>
        /// <param name="preview">Preview from the Admiral.</param>
        /// <exception cref="ArgumentNullException">When preview is null.</exception>
        public static void WriteMatchesNow(PersonaPriorityPreview preview)
        {
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            if (preview.Priorities.Count == 0) return;
            Table table = TableRenderer.CreateTable("Matches now", null);
            table.AddColumn("#");
            table.AddColumn("Captains");
            table.AddColumn("Can run");
            table.AddColumn("Free");
            table.AddColumn("Why not now");
            foreach (PersonaPriorityMatch row in preview.Priorities)
            {
                string selected = preview.SelectedIndex.HasValue && preview.SelectedIndex.Value == row.Index ? " [green]<- next[/]" : "";
                table.AddRow((row.Index + 1).ToString(CultureInfo.InvariantCulture) + selected,
                    row.MatchCount.ToString(CultureInfo.InvariantCulture),
                    row.EligibleCount.ToString(CultureInfo.InvariantCulture),
                    row.FreeCount.ToString(CultureInfo.InvariantCulture),
                    Markup.Escape(ReasonText(row.ReasonCode)));
            }

            AnsiConsole.Write(table);
            if (preview.GeneralFallback) AnsiConsole.MarkupLine("[dim]No priority can run now; the persona falls back to any eligible captain.[/]");
        }

        private static string ReasonText(string? code)
        {
            switch (code)
            {
                case null:
                case "": return "-";
                case "NoMatchingCaptain": return "No captain matches this row";
                case "NotConsidered": return "Not reached: the persona waits for the first priority";
                case "NoIdleCaptain": return "Every matching captain is busy";
                default: return SelectionReasonText.For(code);
            }
        }

        private static void WriteList(string heading, List<PersonaCaptainPriority> rungs, string empty, IReadOnlyDictionary<string, string>? loginAccounts)
        {
            AnsiConsole.MarkupLine($"[dodgerblue1]{Markup.Escape(heading)}:[/]" + (rungs.Count == 0 ? " " + Markup.Escape(empty) : ""));
            for (int i = 0; i < rungs.Count; i++)
            {
                // The spec stays copyable as a --priority or --rung value; the account follows it, dim.
                string account = "";
                if (loginAccounts != null && !String.IsNullOrEmpty(rungs[i].LoginId) && loginAccounts.TryGetValue(rungs[i].LoginId!, out string? found) && !String.IsNullOrEmpty(found))
                    account = " [dim]" + Markup.Escape(found) + "[/]";
                AnsiConsole.MarkupLine("  " + (i + 1).ToString(CultureInfo.InvariantCulture) + ". " + Markup.Escape(PersonaRungParser.Describe(rungs[i])) + account);
            }
        }
    }
}
