namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What a fake harness launched by <see cref="EnvironmentEchoHarness"/> received: its arguments in order and its
    /// environment.
    /// </summary>
    public sealed class EnvironmentEchoRecord
    {
        /// <summary>
        /// Arguments in order.
        /// </summary>
        public List<string> Arguments { get; } = new List<string>();

        /// <summary>
        /// Environment variables (case-insensitive keys on Windows).
        /// </summary>
        public Dictionary<string, string> Environment { get; } = new Dictionary<string, string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

        /// <summary>
        /// A variable's value, or null when it was not set.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <returns>The value, or null.</returns>
        public string? Get(string name)
        {
            return Environment.TryGetValue(name, out string? value) ? value : null;
        }
    }
}
