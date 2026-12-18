namespace Armada.Core.Authorization
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One row of <see cref="AuthorityDecisionTable"/>.
    /// </summary>
    public sealed class AuthorityDecisionRow
    {
        /// <summary>
        /// When the row applies, in words.
        /// </summary>
        public string When { get; }

        /// <summary>
        /// The answer.
        /// </summary>
        public AuthorityOutcomeEnum Outcome { get; }

        /// <summary>
        /// The reason.
        /// </summary>
        public AuthorityReasonEnum Reason { get; }

        /// <summary>
        /// Error code of the answer, or null when the act runs or the plain refusal says it.
        /// </summary>
        public string? Code { get; }

        private readonly Func<AuthorityFacts, bool> _Matches;

        internal AuthorityDecisionRow(string when, Func<AuthorityFacts, bool> matches, AuthorityOutcomeEnum outcome, AuthorityReasonEnum reason, string? code = null)
        {
            When = when ?? throw new ArgumentNullException(nameof(when));
            _Matches = matches ?? throw new ArgumentNullException(nameof(matches));
            Outcome = outcome;
            Reason = reason;
            Code = code;
        }

        /// <summary>
        /// Whether the row applies.
        /// </summary>
        /// <param name="facts">Facts.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when facts is null.</exception>
        public bool Matches(AuthorityFacts facts)
        {
            if (facts == null) throw new ArgumentNullException(nameof(facts));
            return _Matches(facts);
        }
    }
}
