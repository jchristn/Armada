namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The environment variables a launch adds to its process, in the order they were added. The runtime's own hardening and
    /// the runtime login's variables are applied on the launch host and are not listed here. Not thread safe.
    /// </summary>
    internal sealed class AgentLaunchEnvironment
    {
        #region Public-Members

        /// <summary>What a value is shown as.</summary>
        public const string Redacted = "[redacted]";

        /// <summary>The variables, in the order they were added.</summary>
        public IReadOnlyList<AgentLaunchEnvironmentEntry> Entries => _Entries;

        #endregion

        #region Private-Members

        private readonly List<AgentLaunchEnvironmentEntry> _Entries = new List<AgentLaunchEnvironmentEntry>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a variable.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="value">Variable value.</param>
        /// <param name="reason">Why the process is handed it.</param>
        /// <exception cref="ArgumentNullException">Thrown when name or reason is empty, or value is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the variable was already added: each has one owner.</exception>
        public void Add(string name, string value, string reason)
        {
            AgentLaunchEnvironmentEntry entry = new AgentLaunchEnvironmentEntry(name, value, reason);
            if (_Entries.Any(e => String.Equals(e.Name, name, StringComparison.Ordinal)))
                throw new ArgumentException("The launch environment already holds " + name + ".", nameof(name));
            _Entries.Add(entry);
        }

        /// <summary>
        /// The variables as a runtime takes them.
        /// </summary>
        /// <returns>A new dictionary, or null when there are none.</returns>
        public Dictionary<string, string>? ToDictionary()
        {
            if (_Entries.Count == 0) return null;
            Dictionary<string, string> variables = new Dictionary<string, string>();
            foreach (AgentLaunchEnvironmentEntry entry in _Entries) variables[entry.Name] = entry.Value;
            return variables;
        }

        /// <summary>
        /// The names and reasons, with every value redacted.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            return "[" + String.Join(", ", _Entries) + "]";
        }

        #endregion
    }
}
