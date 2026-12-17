namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One thing a person should know about an upgrade: what could not be kept, what to change, or what stops it.
    /// </summary>
    public class UpgradeFinding
    {
        /// <summary>
        /// What it is about.
        /// </summary>
        public UpgradeFindingKindEnum Kind { get; set; } = UpgradeFindingKindEnum.NameNotResolved;

        /// <summary>
        /// How much it matters.
        /// </summary>
        public UpgradeFindingSeverityEnum Severity { get; set; } = UpgradeFindingSeverityEnum.Info;

        /// <summary>
        /// The thing it concerns, for example a captain's name or a settings key.
        /// </summary>
        public string Subject { get; set; } = "";

        /// <summary>
        /// What was found and what to do.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// How many rows it concerns; 0 when it is not about rows.
        /// </summary>
        public long Count { get; set; } = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public UpgradeFinding()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">What it is about.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="subject">The thing it concerns.</param>
        /// <param name="message">What was found and what to do.</param>
        /// <param name="count">How many rows it concerns.</param>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        public UpgradeFinding(UpgradeFindingKindEnum kind, UpgradeFindingSeverityEnum severity, string subject, string message, long count = 0)
        {
            Kind = kind;
            Severity = severity;
            Subject = subject ?? throw new ArgumentNullException(nameof(subject));
            Message = message ?? throw new ArgumentNullException(nameof(message));
            Count = count;
        }
    }
}
