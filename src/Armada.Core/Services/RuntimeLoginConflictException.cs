namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Raised when a bound captain's arguments, runtime options or launch settings would replace the login's config
    /// directory or credential store (for example a Mux config directory option, a Claude Code --settings argument or a
    /// Codex credential store override). The login owns those locations; configure the login instead.
    /// </summary>
    public class RuntimeLoginConflictException : ArgumentException
    {
        #region Public-Members

        /// <summary>
        /// The captain's runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; }

        /// <summary>
        /// The argument or option that conflicts with the login (its name, never its value).
        /// </summary>
        public string Conflict { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runtime">The captain's runtime.</param>
        /// <param name="conflict">The argument or option name (never its value).</param>
        public RuntimeLoginConflictException(AgentRuntimeEnum runtime, string conflict)
            : base("The " + runtime + " launch argument or option '" + (conflict ?? String.Empty) + "' would override the runtime login's directory or credential store. Remove it from the captain; the login supplies that location.")
        {
            Runtime = runtime;
            Conflict = conflict ?? String.Empty;
        }

        #endregion
    }
}
