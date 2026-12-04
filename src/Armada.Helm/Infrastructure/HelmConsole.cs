namespace Armada.Helm.Infrastructure
{
    using System;
    using System.IO;
    using Spectre.Console;

    /// <summary>
    /// Where Helm writes. Results go to the standard <see cref="AnsiConsole"/> (stdout); errors and diagnostics go to
    /// <see cref="Error"/> (stderr), so a script that reads stdout never parses an error as a result.
    /// </summary>
    public static class HelmConsole
    {
        #region Public-Members

        /// <summary>
        /// A console over the current <see cref="Console.Error"/>, created per use so a redirected stderr is honored.
        /// Colors are kept only when stderr is an ANSI terminal.
        /// </summary>
        public static IAnsiConsole Error
        {
            get
            {
                bool terminal = !Console.IsErrorRedirected && AnsiConsole.Profile.Capabilities.Ansi;
                return CreateErrorConsole(Console.Error, terminal);
            }
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Create the error console over a writer. When it is not a terminal, Spectre's default enrichers are turned
        /// off as well: they detect CI hosts such as GitHub Actions and switch ANSI back on, so redirected stderr
        /// would carry escape codes despite <see cref="AnsiSupport.No"/>.
        /// </summary>
        /// <param name="writer">Where the console writes.</param>
        /// <param name="terminal">Whether the writer is an ANSI terminal.</param>
        /// <returns>The console.</returns>
        internal static IAnsiConsole CreateErrorConsole(TextWriter writer, bool terminal)
        {
            AnsiConsoleSettings settings = new AnsiConsoleSettings
            {
                Out = new AnsiConsoleOutput(writer),
                Ansi = terminal ? AnsiSupport.Detect : AnsiSupport.No,
                ColorSystem = terminal ? ColorSystemSupport.Detect : ColorSystemSupport.NoColors
            };

            if (!terminal) settings.Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false };
            return AnsiConsole.Create(settings);
        }

        #endregion
    }
}
