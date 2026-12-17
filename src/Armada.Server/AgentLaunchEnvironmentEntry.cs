namespace Armada.Server
{
    using System;

    /// <summary>
    /// One environment variable a launch adds, and why. The value may be a secret: <see cref="ToString"/> never shows it.
    /// </summary>
    internal sealed class AgentLaunchEnvironmentEntry
    {
        /// <summary>Variable name.</summary>
        public string Name { get; }

        /// <summary>Variable value. Never log it.</summary>
        public string Value { get; }

        /// <summary>Why the process is handed it.</summary>
        public string Reason { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Variable name.</param>
        /// <param name="value">Variable value.</param>
        /// <param name="reason">Why the process is handed it.</param>
        /// <exception cref="ArgumentNullException">Thrown when name or reason is empty, or value is null.</exception>
        public AgentLaunchEnvironmentEntry(string name, string value, string reason)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (String.IsNullOrEmpty(reason)) throw new ArgumentNullException(nameof(reason));
            Name = name;
            Value = value ?? throw new ArgumentNullException(nameof(value));
            Reason = reason;
        }

        /// <summary>
        /// The name and reason, with the value redacted.
        /// </summary>
        /// <returns>Text safe to log.</returns>
        public override string ToString()
        {
            return Name + "=" + AgentLaunchEnvironment.Redacted + " (" + Reason + ")";
        }
    }
}
