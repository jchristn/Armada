namespace Armada.Helm.Infrastructure
{
    using System;
    using Spectre.Console;

    /// <summary>
    /// The question a command asks before it deletes or stops something. Without <c>--yes</c> it needs a terminal to ask on.
    /// </summary>
    public static class HelmConfirmation
    {
        #region Public-Methods

        /// <summary>
        /// Ask whether to go ahead. With <c>--yes</c> nothing is asked. With <c>--json</c>, or without a terminal, the
        /// command is not confirmed and standard error says to pass <c>--yes</c>.
        /// </summary>
        /// <param name="yes">The <c>--yes</c> option.</param>
        /// <param name="json">The <c>--json</c> option: standard output then holds nothing but JSON.</param>
        /// <param name="question">What the command would do, as a question in plain text, for example "Remove fleet web?".</param>
        /// <param name="effect">What goes with it and what stays, in plain text.</param>
        /// <returns>True to go ahead.</returns>
        /// <exception cref="ArgumentNullException">Thrown when question or effect is null.</exception>
        public static bool Ask(bool yes, bool json, string question, string effect)
        {
            if (question == null) throw new ArgumentNullException(nameof(question));
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (yes) return true;

            if (json || !AnsiConsole.Profile.Capabilities.Interactive || Console.IsInputRedirected)
            {
                HelmConsole.Error.MarkupLine("[red]Not confirmed:[/] " + Markup.Escape(question) + " " + Markup.Escape(effect));
                HelmConsole.Error.MarkupLine("Nothing was changed. " + (json ? "--json does not ask." : "There is no terminal to ask on.") + " Pass --yes (-y) to go ahead.");
                return false;
            }

            if (effect.Length > 0) AnsiConsole.MarkupLine(Markup.Escape(effect));
            if (AnsiConsole.Confirm("[bold]" + Markup.Escape(question) + "[/]", false)) return true;
            AnsiConsole.MarkupLine("[dim]Nothing was changed.[/]");
            return false;
        }

        #endregion
    }
}
