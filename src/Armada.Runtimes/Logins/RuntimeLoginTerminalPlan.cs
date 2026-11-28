namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using ShellLaunch = Armada.Core.Hosting.ShellLaunch;

    /// <summary>
    /// How to open a terminal on this host that runs a login's sign-in command (ML-10.2), described as data so the per-OS
    /// command lines can be checked without starting a process. Carries directory paths and the harness command only, never
    /// a credential. Not thread safe.
    /// </summary>
    public class RuntimeLoginTerminalPlan
    {
        /// <summary>
        /// The host platform the plan is for.
        /// </summary>
        public HostPlatformEnum Platform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// The folder the terminal starts in: the login's directory, or the home directory for a host default login.
        /// </summary>
        public string WorkingDirectory { get; set; } = "";

        /// <summary>
        /// The sign-in command as the terminal's shell runs it.
        /// </summary>
        public string Command { get; set; } = "";

        /// <summary>
        /// Launcher script to write before starting the terminal (macOS), or null when the command travels as arguments.
        /// </summary>
        public string? ScriptPath { get; set; } = null;

        /// <summary>
        /// Contents of <see cref="ScriptPath"/>, or null.
        /// </summary>
        public string? ScriptContents { get; set; } = null;

        /// <summary>
        /// Terminals to try in order, the preferred first; the first that starts wins.
        /// </summary>
        public List<ShellLaunch> Launches { get; set; } = new List<ShellLaunch>();
    }
}
