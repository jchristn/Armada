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
