namespace Armada.Helm.Infrastructure
{
    using System;
    using Spectre.Console;

    /// <summary>
    /// Asks on the terminal. A password never comes from a pipe, an argument or the environment, because a script or an
    /// agent could supply it.
    /// </summary>
    public sealed class TerminalElevationPrompt : IElevationPrompt
    {
        private readonly bool _Json;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="json">True when the command prints JSON, which a script reads.</param>
        public TerminalElevationPrompt(bool json)
        {
            _Json = json;
        }

        /// <inheritdoc />
        public bool CanAsk
        {
            get { return !_Json && !Console.IsInputRedirected && !Console.IsOutputRedirected && HelmSecretInput.CanPrompt(); }
        }

        /// <inheritdoc />
        public string? Ask(string message)
        {
            if (!CanAsk) return null;
            string entered = AnsiConsole.Prompt(new TextPrompt<string>(Markup.Escape(message)).Secret().AllowEmpty());
            return String.IsNullOrEmpty(entered) ? null : entered;
        }
    }
}
