namespace Armada.Helm.Commands
{
    using System;
    using Spectre.Console;
    using Armada.Core.Models;

    /// <summary>
    /// Prints Agent Cards and their lint.
    /// </summary>
    public static class AgentCardRendering
    {
        /// <summary>
        /// Print a card with its lint.
        /// </summary>
        /// <param name="detail">Card.</param>
        /// <exception cref="ArgumentNullException">Thrown when detail is null.</exception>
        public static void Write(AgentCardDetail detail)
        {
            ArgumentNullException.ThrowIfNull(detail);
            AgentCard card = detail.Card;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(card.Name) + "[/] [dim]" + Markup.Escape(detail.Handle + ", version " + card.Version + ", exposure " + detail.Exposure) + "[/]");
            AnsiConsole.MarkupLine(Markup.Escape(card.Description));
            foreach (AgentCardInterface address in card.SupportedInterfaces) AnsiConsole.MarkupLine("[dim]" + Markup.Escape(address.ProtocolBinding + " " + address.Url) + "[/]");
            Table table = new Table().AddColumn("Skill").AddColumn("Description").AddColumn("Examples");
            foreach (AgentCardSkill skill in card.Skills)
                table.AddRow(Markup.Escape(skill.Name + " (" + skill.Id + ")"), Markup.Escape(skill.Description), Markup.Escape(skill.Examples == null ? "" : String.Join(" | ", skill.Examples)));
            AnsiConsole.Write(table);
            WriteLint(detail.Lint);
        }

        /// <summary>
        /// Print a card's lint.
        /// </summary>
        /// <param name="lint">Lint.</param>
        /// <exception cref="ArgumentNullException">Thrown when lint is null.</exception>
        public static void WriteLint(AgentCardLint lint)
        {
            ArgumentNullException.ThrowIfNull(lint);
            if (lint.Passed)
            {
                AnsiConsole.MarkupLine("[green]Lint passed[/] [dim](" + lint.SizeBytes + " of " + lint.LimitBytes + " bytes)[/]");
                return;
            }

            foreach (AgentCardLintFinding finding in lint.Findings)
                AnsiConsole.MarkupLine("[gold1]" + finding.Code + "[/] " + Markup.Escape(finding.Message));
        }
    }
}
