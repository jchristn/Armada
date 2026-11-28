namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Everything one probe needs on the login's host: the login, its resolved directory, the complete child environment
    /// with the login's variables applied, the executable and arguments the login adds, and the deadline. Built by
    /// <see cref="RuntimeLoginProber"/>. May hold an inherited credential variable of the host default login: never log
    /// <see cref="Environment"/>. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginProbeContext
    {
        /// <summary>
        /// The login (rlg_ prefix), or null for a discovery candidate.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The harness runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// The login's mode.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// The resolved login directory on this host, or null for a host default login.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// The host user's home directory (where a host default login lives).
        /// </summary>
        public string HomeDirectory { get; set; } = "";

        /// <summary>
        /// The host's operating system.
        /// </summary>
        public HostPlatformEnum Platform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// The harness executable (name or path).
        /// </summary>
        public string Executable { get; set; } = "";

        /// <summary>
        /// Arguments the login contract adds before the status subcommand (for example Codex's credential store override).
        /// </summary>
        public List<string> LoginArguments { get; } = new List<string>();

        /// <summary>
        /// The complete child environment.
        /// </summary>
        public Dictionary<string, string?> Environment { get; } = new Dictionary<string, string?>(StringComparer.Ordinal);

        /// <summary>
        /// Deadline for one status command.
        /// </summary>
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(20);

        /// <summary>
        /// Reads a variable of the host environment the probe runs in (for example GEMINI_CLI_HOME for a host default login).
        /// </summary>
        public Func<string, string?> EnvironmentLookup { get; set; } = System.Environment.GetEnvironmentVariable;
    }
}
