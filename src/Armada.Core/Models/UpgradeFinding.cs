namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;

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
        /// Catalog key of <see cref="Subject"/>, so a client can word it in its own language. Null when the subject is a
        /// name, and in a report of an older build.
        /// </summary>
        public string? SubjectKey { get; set; } = null;

        /// <summary>
        /// Catalog key of <see cref="Message"/>, or null in a report of an older build.
        /// </summary>
        public string? MessageKey { get; set; } = null;

        /// <summary>
        /// Values of the placeholders of <see cref="SubjectKey"/> and <see cref="MessageKey"/>, or null when they have none.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The values of two sentences")]
        public Dictionary<string, string>? MessageParams { get; set; } = null;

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

        /// <summary>
        /// Instantiate with a sentence a client can word in its own language.
        /// </summary>
        /// <param name="kind">What it is about.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="subject">The name of the thing it concerns.</param>
        /// <param name="message">What was found and what to do.</param>
        /// <param name="count">How many rows it concerns.</param>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        public UpgradeFinding(UpgradeFindingKindEnum kind, UpgradeFindingSeverityEnum severity, string subject, ServerMessage message, long count = 0)
            : this(kind, severity, subject, message?.Text!, count)
        {
            MessageKey = message!.Key;
            MessageParams = message.CopyParams();
        }

        /// <summary>
        /// Instantiate with a subject and a sentence a client can word in its own language.
        /// </summary>
        /// <param name="kind">What it is about.</param>
        /// <param name="severity">How much it matters.</param>
        /// <param name="subject">The thing it concerns. A value it shares with the message has the same placeholder there.</param>
        /// <param name="message">What was found and what to do.</param>
        /// <param name="count">How many rows it concerns.</param>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        public UpgradeFinding(UpgradeFindingKindEnum kind, UpgradeFindingSeverityEnum severity, ServerMessage subject, ServerMessage message, long count = 0)
            : this(kind, severity, subject?.Text!, message, count)
        {
            SubjectKey = subject!.Key;
            Dictionary<string, string> values = MessageParams ?? new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> value in subject.Params) values[value.Key] = value.Value;
            MessageParams = values.Count == 0 ? null : values;
        }
    }
}
