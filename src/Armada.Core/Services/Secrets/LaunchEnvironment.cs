namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// What a process that runs other people's commands inherits from Armada (AG-8.5). Every variable of Armada's own is taken
    /// out: they configure the Admiral and can hold its passwords, and none of them is meant for a captain or a check. What a run
    /// needs of them is set again for that run alone. Pure.
    /// </summary>
    public static class LaunchEnvironment
    {
        /// <summary>
        /// How Armada's own variables begin.
        /// </summary>
        public const string Prefix = "ARMADA_";

        private static readonly string[] _CredentialWords = { "TOKEN", "SECRET", "PASSWORD", "PASSWD", "PASSPHRASE", "API_KEY", "APIKEY", "ACCESS_KEY", "PRIVATE_KEY", "CREDENTIAL", "SSH_AUTH_SOCK" };
        private static readonly string[] _HarnessPrefixes = { "ANTHROPIC_", "CLAUDE_", "OPENAI_", "PI_" };

        /// <summary>
        /// Take Armada's own variables out of an inherited environment. Call it before any variable of the run is set.
        /// </summary>
        /// <param name="environment">Environment of the process to start.</param>
        /// <exception cref="ArgumentNullException">Thrown when environment is null.</exception>
        public static void Strip(IDictionary<string, string?> environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            foreach (string name in environment.Keys.Where(n => IsArmadas(n) || IsTrace(n)).ToList()) environment.Remove(name);
        }

        private static bool IsTrace(string name)
        {
            // The trace Armada itself was started in is not the one of the work it starts.
            return String.Equals(name, LineageTrace.TraceParentVariable, StringComparison.OrdinalIgnoreCase) || String.Equals(name, "TRACESTATE", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Take what looks like a credential out of an inherited environment, except the sign-in of the harnesses. For a run
        /// that may hold one key and nothing else (AG-8.12).
        /// </summary>
        /// <param name="environment">Environment of the process to start.</param>
        /// <exception cref="ArgumentNullException">Thrown when environment is null.</exception>
        public static void StripCredentials(IDictionary<string, string?> environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            foreach (string name in environment.Keys.Where(IsCredential).ToList()) environment.Remove(name);
        }

        /// <summary>
        /// Whether a variable of the host looks like a credential that is not a harness's own.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>True when it does.</returns>
        public static bool IsCredential(string? name)
        {
            if (name == null || _HarnessPrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase))) return false;
            return name.EndsWith("_PAT", StringComparison.OrdinalIgnoreCase) || _CredentialWords.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Whether a variable is one of Armada's own.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>True when it is.</returns>
        public static bool IsArmadas(string? name)
        {
            return name != null && name.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
