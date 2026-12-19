namespace Armada.Helm.Infrastructure
{
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Core.ApiSurface;
    using Spectre.Console;
    using Spectre.Console.Cli;

    /// <summary>
    /// Renders an exception that escaped a CLI command, always on stderr. Targeting errors
    /// (<see cref="AdmiralTargetException"/>) and 401/403 responses get a one-line explanation with a hint; parse errors
    /// render the way Spectre.Console.Cli renders them; anything else prints the server's or exception's message.
    /// </summary>
    public static class HelmErrorHandler
    {
        #region Public-Members

        /// <summary>
        /// Exit code for a targeting error (refused local-only command, bad URL or profile, unreachable Admiral,
        /// rejected credential).
        /// </summary>
        public const int TargetErrorExitCode = 2;

        /// <summary>
        /// Exit code for a command or option that was removed.
        /// </summary>
        public const int RemovedExitCode = 1;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Say that a command or option was removed and what replaced it.
        /// </summary>
        /// <param name="entry">Entry of the removal list.</param>
        /// <param name="error">Error writer.</param>
        /// <returns>Process exit code, <see cref="RemovedExitCode"/>.</returns>
        /// <exception cref="ArgumentNullException">entry or error is null.</exception>
        public static int WriteRemoved(RetiredSurfaceEntry entry, TextWriter error)
        {
            if (error == null) throw new ArgumentNullException(nameof(error));
            error.WriteLine("Error: " + RemovedNotice.FromEntry(entry).ToMessage());
            return RemovedExitCode;
        }

        /// <summary>
        /// Handle an exception.
        /// </summary>
        /// <param name="exception">Exception.</param>
        /// <param name="resolver">Type resolver (unused).</param>
        /// <returns>Process exit code.</returns>
        public static int Handle(Exception exception, ITypeResolver? resolver)
        {
            return Handle(exception, Console.Error);
        }

        /// <summary>
        /// Handle an exception, writing targeting errors to <paramref name="error"/>.
        /// </summary>
        /// <param name="exception">Exception.</param>
        /// <param name="error">Error writer.</param>
        /// <returns>Process exit code.</returns>
        public static int Handle(Exception exception, TextWriter error)
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            if (error == null) throw new ArgumentNullException(nameof(error));

            Exception inner = Unwrap(exception);
            if (inner is AdmiralTargetException target)
            {
                error.WriteLine("Error: " + target.Message);
                return TargetErrorExitCode;
            }

            if (inner is ArmadaContractMismatchException mismatch)
            {
                error.WriteLine("Error: " + mismatch.Message);
                return TargetErrorExitCode;
            }

            if (inner is HttpRequestException http && (http.StatusCode == HttpStatusCode.Unauthorized || http.StatusCode == HttpStatusCode.Forbidden))
            {
                string hint = http.StatusCode == HttpStatusCode.Unauthorized
                    ? "The Admiral requires a valid credential: sign in with 'armada login', pass --token <token>, or set " + AdmiralTargetResolver.TokenEnvironmentVariable + "."
                    : "The credential is valid but its user may not do this.";
                error.WriteLine("Error: " + http.Message + Environment.NewLine + hint);
                return TargetErrorExitCode;
            }

            // Diagnostics go to stderr so a script that reads stdout never parses an error as a result.
            IAnsiConsole console = ErrorConsole(error);
            string? conversion = DescribeConversionFailure(exception.Message) ?? DescribeConversionFailure(inner.Message);
            if (conversion != null)
            {
                console.MarkupLine("[red]Error:[/] " + Markup.Escape(conversion));
                return -1;
            }

            if (exception is CommandAppException app && app.Pretty != null)
            {
                console.Write(app.Pretty);
                console.MarkupLine("[dim]Run the command with --help to see its arguments and options.[/]");
                return -1;
            }

            console.MarkupLine("[red]Error:[/] " + Markup.Escape(inner.Message));
            if (exception is CommandParseException || inner is CommandRuntimeException) console.MarkupLine("[dim]Run the command with --help to see its arguments and options.[/]");
            return -1;
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Spectre reports a bad option value as "Failed to convert 'abc' to Nullable`1." which names a CLR type,
        /// not what the user should type. Rewrite it in plain words; return null for any other message.
        /// </summary>
        private static string? DescribeConversionFailure(string? message)
        {
            if (String.IsNullOrEmpty(message)) return null;
            Match name = Regex.Match(message, "^(?<value>.*) is not a valid value for (?<type>\\w+)\\.", RegexOptions.Singleline);
            Type? names = name.Success ? typeof(Armada.Core.Constants).Assembly.GetTypes().FirstOrDefault(t => t.IsEnum && t.Name == name.Groups["type"].Value) : null;
            if (names != null) return "Invalid value '" + name.Groups["value"].Value + "': expected one of " + String.Join(", ", Enum.GetNames(names)) + ".";
            Match match = Regex.Match(message, "^Failed to convert '(?<value>.*)' to (?<type>[^ ]+)\\.$", RegexOptions.Singleline);
            if (!match.Success) return null;

            string value = match.Groups["value"].Value;
            string type = match.Groups["type"].Value;
            string expected;
            if (type.StartsWith("Int", StringComparison.Ordinal) || type.StartsWith("UInt", StringComparison.Ordinal) || type.StartsWith("Nullable", StringComparison.Ordinal))
                expected = "a number";
            else if (type == "Double" || type == "Single" || type == "Decimal")
                expected = "a number";
            else if (type == "Boolean")
                expected = "true or false";
            else if (type == "DateTime" || type == "DateTimeOffset")
                expected = "a date such as 2026-01-31";
            else
                expected = "a valid " + type + " value";

            return "Invalid value '" + value + "': expected " + expected + ". Run the command with --help to see each option's format.";
        }

        private static IAnsiConsole ErrorConsole(TextWriter error)
        {
            if (ReferenceEquals(error, Console.Error)) return HelmConsole.Error;
            return AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(error), Ansi = AnsiSupport.No, ColorSystem = ColorSystemSupport.NoColors });
        }

        private static Exception Unwrap(Exception exception)
        {
            Exception current = exception;
            while ((current is CommandRuntimeException || current is AggregateException) && current.InnerException != null) current = current.InnerException;
            return current;
        }

        #endregion
    }
}
