namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Text.RegularExpressions;
    using Armada.Core.Models;

    /// <summary>
    /// How a command line reaches <c>cmd.exe</c>. An argument list is quoted for programs that split their own command line, so
    /// a quote inside a command arrives as <c>\"</c>, which cmd.exe does not understand: <c>git add "a b"</c> reached git with
    /// the quotes as part of the name. With <c>/s</c> cmd.exe drops the first and the last quote of the line and takes what is
    /// between them as it was written, so the command needs no quoting at all. The rules are plain text and can be tested on
    /// any host.
    /// </summary>
    public static class WindowsCommandPrompt
    {
        /// <summary>
        /// Exit code cmd.exe leaves in a batch file for a command that does not exist.
        /// </summary>
        public const int CommandNotFoundExitCode = 9009;

        // cmd.exe itself ends with 1 when the command of /c does not exist, and only the message tells it from a failed command.
        // The whole of the error output has to be that message: a check that prints it among other errors has run.
        private static readonly Regex _NotFoundMessage = new Regex("^'[^\\r\\n]*' is not recognized as an internal or external command,\\s+operable program or batch file\\.$", RegexOptions.CultureInvariant);

        /// <summary>
        /// The arguments of cmd.exe that run a command line as it was written.
        /// </summary>
        /// <param name="command">Command line.</param>
        /// <returns>The raw argument text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when command is null.</exception>
        public static string RawArguments(string command)
        {
            ArgumentNullException.ThrowIfNull(command);
            return "/s /c \"" + command + "\"";
        }

        /// <summary>
        /// The raw argument text for a program and its arguments, when the program is cmd.exe and one command line follows
        /// <c>/c</c>.
        /// </summary>
        /// <param name="executable">Program.</param>
        /// <param name="arguments">Its arguments.</param>
        /// <returns>The raw argument text, or null when the arguments are an ordinary argument list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when arguments is null.</exception>
        public static string? RawArgumentsFor(string? executable, IReadOnlyList<string> arguments)
        {
            ArgumentNullException.ThrowIfNull(arguments);
            if (!IsCommandPrompt(executable) || arguments.Count < 2) return null;
            int last = arguments.Count - 2;
            if (!String.Equals(arguments[last], "/c", StringComparison.OrdinalIgnoreCase)) return null;
            string flags = String.Empty;
            for (int i = 0; i < last; i++)
            {
                if (!arguments[i].StartsWith('/') || arguments[i].Contains(' ')) return null;
                if (!String.Equals(arguments[i], "/s", StringComparison.OrdinalIgnoreCase)) flags += arguments[i] + " ";
            }

            return flags + RawArguments(arguments[last + 1]);
        }

        /// <summary>
        /// Give a process its arguments: as an argument list, or as raw text for a command line of cmd.exe.
        /// </summary>
        /// <param name="start">Process to start, with its file name set and no arguments yet.</param>
        /// <param name="arguments">Arguments.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void SetArguments(ProcessStartInfo start, IReadOnlyList<string> arguments)
        {
            ArgumentNullException.ThrowIfNull(start);
            ArgumentNullException.ThrowIfNull(arguments);
            string? raw = RawArgumentsFor(start.FileName, arguments);
            if (raw != null)
            {
                start.Arguments = raw;
                return;
            }

            foreach (string argument in arguments) start.ArgumentList.Add(argument);
        }

        /// <summary>
        /// A command line that succeeds when a file or folder exists.
        /// </summary>
        /// <param name="path">Path on the Windows host. A quote cannot be part of one and is left out.</param>
        /// <returns>The command line.</returns>
        /// <exception cref="ArgumentNullException">Thrown when path is null.</exception>
        public static string PathExists(string path)
        {
            ArgumentNullException.ThrowIfNull(path);
            return "if exist \"" + path.Replace("\"", String.Empty, StringComparison.Ordinal) + "\" (exit 0) else (exit 1)";
        }

        /// <summary>
        /// A command line that succeeds when an environment variable is set.
        /// </summary>
        /// <param name="name">Variable name. One that cmd.exe would read as more than a name is never set.</param>
        /// <returns>The command line.</returns>
        /// <exception cref="ArgumentNullException">Thrown when name is null.</exception>
        public static string VariableDefined(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            if (name.Length == 0 || name.IndexOfAny(new[] { ' ', '\t', '\r', '\n', '"', '&', '|', '<', '>', '^', '%', ',', ';', '=' }) >= 0) return "exit 1";
            return "if defined " + name + " (exit 0) else (exit 1)";
        }

        /// <summary>
        /// Whether cmd.exe found no such command, so that nothing ran. Windows in another language words the message
        /// differently, and there a missing command is told only by <see cref="CommandNotFoundExitCode"/>.
        /// </summary>
        /// <param name="result">Result of a command that ran through cmd.exe.</param>
        /// <returns>True when the command does not exist.</returns>
        /// <exception cref="ArgumentNullException">Thrown when result is null.</exception>
        public static bool IsCommandNotFound(HostCommandResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            if (result.TimedOut) return false;
            if (result.ExitCode == CommandNotFoundExitCode) return true;
            return result.ExitCode == 1 && _NotFoundMessage.IsMatch((result.StandardError ?? String.Empty).Trim());
        }

        private static bool IsCommandPrompt(string? executable)
        {
            if (String.IsNullOrWhiteSpace(executable)) return false;
            string name = executable.Substring(executable.LastIndexOfAny(new[] { '\\', '/' }) + 1);
            return String.Equals(name, "cmd.exe", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "cmd", StringComparison.OrdinalIgnoreCase);
        }
    }
}
