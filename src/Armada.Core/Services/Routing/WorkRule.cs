namespace Armada.Core.Services.Routing
{
    using System;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// One rule of <see cref="WorkClassifier"/>: a clause that matches <see cref="Match"/> and not <see cref="Unless"/> asks for this work.
    /// </summary>
    internal sealed class WorkRule
    {
        /// <summary>Stable id, returned with the advice.</summary>
        internal string Id { get; }

        /// <summary>What the clause asks for.</summary>
        internal WorkKindEnum Kind { get; }

        /// <summary>The duty, or null for work that no dispatch does.</summary>
        internal DutyEnum? Duty { get; }

        /// <summary>Whether a Judge stage follows the work.</summary>
        internal bool Reviewed { get; init; } = false;

        /// <summary>Why the work belongs to the duty, in one sentence.</summary>
        internal string Reason { get; }

        /// <summary>A further condition on the clause, or null.</summary>
        internal Func<string, bool>? Also { get; init; } = null;

        private Regex Match { get; }

        private Regex? Unless { get; }

        internal WorkRule(string id, WorkKindEnum kind, DutyEnum? duty, string reason, string match, string? unless = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Kind = kind;
            Duty = duty;
            Reason = reason ?? throw new ArgumentNullException(nameof(reason));
            Match = Pattern(match);
            Unless = unless == null ? null : Pattern(unless);
        }

        internal bool Matches(string clause)
        {
            return Match.IsMatch(clause) && (Unless == null || !Unless.IsMatch(clause)) && (Also == null || Also(clause));
        }

        // The text comes from outside, so every pattern runs in time linear to its length.
        internal static Regex Pattern(string pattern)
        {
            return new Regex(pattern, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
        }
    }
}
