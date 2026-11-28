namespace Armada.Helm.Infrastructure
{
    using System;
    using Spectre.Console;

    /// <summary>
    /// Reads a secret (an API key) from standard input only: a hidden prompt on an interactive terminal, otherwise the
    /// first line of piped input. A secret is never taken from an argument, so it does not appear in shell history or
    /// process listings, and it is never echoed.
    /// </summary>
    public static class HelmSecretInput
    {
        #region Public-Methods

        /// <summary>
        /// Whether a person can answer prompts: an interactive console whose input is not redirected.
        /// </summary>
        /// <returns>True for an interactive terminal.</returns>
        public static bool CanPrompt()
        {
            return AnsiConsole.Profile.Capabilities.Interactive && !Console.IsInputRedirected;
        }

        /// <summary>
        /// Read a secret from standard input.
        /// </summary>
        /// <param name="prompt">Prompt shown on an interactive terminal.</param>
        /// <returns>The trimmed secret, or null when standard input was empty.</returns>
        public static string? Read(string prompt)
        {
            string? value;
            if (CanPrompt())
            {
                value = AnsiConsole.Prompt(new TextPrompt<string>(Markup.Escape(prompt)).Secret().AllowEmpty());
            }
            else
            {
                value = Console.In.ReadLine();
            }

            if (value == null) return null;
            value = value.Trim();
            return value.Length == 0 ? null : value;
        }

        /// <summary>
        /// On an interactive terminal, wait for Enter (true) or for the user to type anything else to skip (false).
        /// Without a terminal, returns false at once.
        /// </summary>
        /// <param name="prompt">Prompt text.</param>
        /// <returns>True when the user pressed Enter alone.</returns>
        public static bool WaitForEnter(string prompt)
        {
            if (!CanPrompt()) return false;
            AnsiConsole.Markup(Markup.Escape(prompt) + " ");
            string? line = Console.In.ReadLine();
            return line != null && line.Trim().Length == 0;
        }

        #endregion
    }
}
