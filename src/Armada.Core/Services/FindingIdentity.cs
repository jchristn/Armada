namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What makes two findings the same one (AG-7.6): the kind of subject, the place and the scenario in plain form. Wording in
    /// capitals, spacing and line numbers do not count, as in <see cref="ReviewRoundFingerprint"/>.
    /// </summary>
    public static class FindingIdentity
    {
        /// <summary>
        /// The key of a finding.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">finding is null.</exception>
        public static string KeyOf(Finding finding)
        {
            ArgumentNullException.ThrowIfNull(finding);
            return KeyOf(finding.SubjectKind, finding.File, finding.Scenario);
        }

        /// <summary>
        /// The key of a finding that is not stored yet.
        /// </summary>
        /// <param name="kind">What it is about.</param>
        /// <param name="file">File, or null.</param>
        /// <param name="scenario">Scenario.</param>
        /// <returns>The key.</returns>
        public static string KeyOf(FindingSubjectKindEnum kind, string? file, string? scenario)
        {
            return ReviewRoundFingerprint.Hash(kind + "|" + ReviewRoundFingerprint.Plain(file) + "|" + ReviewRoundFingerprint.Plain(scenario)).ToLowerInvariant();
        }
    }
}
