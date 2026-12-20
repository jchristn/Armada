namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The commands a Harbor probe (<c>POST /api/v1/harbors/{id}/probe</c>) may run, and its time limit. A probe checks
    /// that the link works and that git, gh or a runtime's CLI is installed on the Harbor's host; it runs nothing else.
    /// </summary>
    public static class HarborProbeCommands
    {
        #region Public-Members

        /// <summary>
        /// Longest time a probe may run, in milliseconds.
        /// </summary>
        public const int MaxTimeoutMs = 60000;

        /// <summary>
        /// The commands a probe may run, each written as its executable and arguments separated by spaces.
        /// </summary>
        public static IReadOnlyList<string> Allowed
        {
            get { return _Allowed; }
        }

        #endregion

        #region Private-Members

        private static readonly IReadOnlyList<string> _Allowed = new List<string>
        {
            "git --version",
            "gh --version",
            "gh auth status",
            "claude --version",
            "codex --version",
            "gemini --version",
            "agy --version",
            "cursor-agent --version",
            "opencode --version",
            "pi --version",
            "mux --version"
        }.AsReadOnly();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why a probe may not run, or null when it may: the time limit is outside 1 to <see cref="MaxTimeoutMs"/>, a
        /// working directory is named, or the command is not one of <see cref="Allowed"/>.
        /// </summary>
        /// <param name="probe">The probe as the request sent it.</param>
        /// <returns>The reason in words that say what to do, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when probe is null.</exception>
        public static string? Refuse(HarborProbeRequest probe)
        {
            if (probe == null) throw new ArgumentNullException(nameof(probe));
            if (probe.TimeoutMs < 1 || probe.TimeoutMs > MaxTimeoutMs)
                return "TimeoutMs must be from 1 to " + MaxTimeoutMs + " milliseconds.";

            HostCommandRequest command = probe.ToHostCommandRequest();
            if (!String.IsNullOrWhiteSpace(command.WorkingDirectory))
                return "A probe runs in the Harbor's default directory; leave WorkingDirectory empty.";

            List<string> words = new List<string> { command.Executable };
            words.AddRange(command.Arguments);
            if (!_Allowed.Any(a => a.Split(' ').SequenceEqual(words, StringComparer.Ordinal)))
                return "A probe runs only one of these commands: " + String.Join(", ", _Allowed) + ".";

            return null;
        }

        #endregion
    }
}
