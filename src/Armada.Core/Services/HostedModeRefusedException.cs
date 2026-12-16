namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Thrown when hosted mode (1.8.0) refuses work that would run on the Admiral's own host: commands, git, files,
    /// runtime logins or captain tool probes. On a hosted Admiral that work runs only on a connected Harbor. REST answers
    /// 409 Conflict with <see cref="ErrorCode"/> in Data.Code; MCP answers Conflict with the same code.
    /// </summary>
    public class HostedModeRefusedException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code carried by every hosted-mode refusal (REST Data.Code, MCP Code).
        /// </summary>
        public const string ErrorCode = "HostedModeRefused";

        /// <summary>
        /// What was refused, in words (for example "Workspace commands").
        /// </summary>
        public string Operation { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the standard guidance: connect a Harbor and set the vessel's preferred Harbor.
        /// </summary>
        /// <param name="operation">What was refused, in words (for example "Workspace commands").</param>
        public HostedModeRefusedException(string operation)
            : this(operation, "Connect a Harbor and set the vessel's preferred Harbor.")
        {
        }

        /// <summary>
        /// Instantiate with specific guidance.
        /// </summary>
        /// <param name="operation">What was refused, in words.</param>
        /// <param name="guidance">What to do instead, as one or more sentences; null or empty for none.</param>
        public HostedModeRefusedException(string operation, string? guidance)
            : base(BuildMessage(operation, guidance))
        {
            Operation = String.IsNullOrWhiteSpace(operation) ? "This operation" : operation.Trim();
        }

        private HostedModeRefusedException(string operation, string message, bool verbatim)
            : base(verbatim ? message : BuildMessage(operation, message))
        {
            Operation = String.IsNullOrWhiteSpace(operation) ? "This operation" : operation.Trim();
        }

        /// <summary>
        /// A refusal whose message is given whole (for refusals that are not about the Admiral's host, such as an outbound
        /// call a hosted Admiral does not make).
        /// </summary>
        /// <param name="operation">What was refused, in words.</param>
        /// <param name="message">The complete message.</param>
        /// <returns>The exception.</returns>
        public static HostedModeRefusedException WithMessage(string operation, string message)
        {
            return new HostedModeRefusedException(operation, message ?? String.Empty, true);
        }

        #endregion

        #region Private-Methods

        private static string BuildMessage(string operation, string? guidance)
        {
            string what = String.IsNullOrWhiteSpace(operation) ? "This operation" : operation.Trim();
            string message = "This Admiral is hosted: " + what + " runs only on a connected Harbor, never on the Admiral's host.";
            if (!String.IsNullOrWhiteSpace(guidance)) message += " " + guidance!.Trim();
            return message;
        }

        #endregion
    }
}
