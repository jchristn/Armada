namespace Armada.Core.Services.Routing
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The work <see cref="WorkClassifier"/> found in a mission. Nothing is found for software work and for anything unclear.
    /// </summary>
    internal sealed class WorkClassification
    {
        /// <summary>The rule that matched.</summary>
        internal string RuleId { get; }

        /// <summary>Clear, WarnOnly or Mixed.</summary>
        internal WorkKindEnum Kind { get; }

        /// <summary>The duty the work belongs to. Null for a versioned release, which no dispatch does.</summary>
        internal DutyEnum? Duty { get; }

        /// <summary>Whether a Judge stage follows the work.</summary>
        internal bool Reviewed { get; }

        /// <summary>Why, in one sentence that holds none of the text.</summary>
        internal string Reason { get; }

        internal WorkClassification(string ruleId, WorkKindEnum kind, DutyEnum? duty, bool reviewed, string reason)
        {
            RuleId = ruleId ?? throw new ArgumentNullException(nameof(ruleId));
            Kind = kind;
            Duty = duty;
            Reviewed = reviewed;
            Reason = reason ?? throw new ArgumentNullException(nameof(reason));
        }

        internal static WorkClassification Of(WorkRule rule, bool reviewed)
        {
            ArgumentNullException.ThrowIfNull(rule);
            return new WorkClassification(rule.Id, rule.Kind, rule.Duty, reviewed, rule.Reason);
        }
    }
}
