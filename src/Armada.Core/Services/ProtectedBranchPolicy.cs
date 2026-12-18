namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A vessel's branch settings (protected branch patterns, pull requests for protected branches, the merge queue for
    /// release branches) as one decision. The landing preview shows it and every landing path asks it before it changes a
    /// branch, whoever asked for the landing: local merge, merge and push, pull request, merge queue, and the branch merge
    /// and push a person starts from the vessel's Git page. Pure and thread safe.
    /// </summary>
    public static class ProtectedBranchPolicy
    {
        /// <summary>
        /// The protected branch pattern a target branch matches. With pull requests required and no pattern set, the
        /// vessel's default branch counts as protected.
        /// </summary>
        /// <param name="vessel">The vessel.</param>
        /// <param name="targetBranch">The branch work would land on.</param>
        /// <returns>The pattern, or null when the branch is not protected.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessel is null.</exception>
        public static string? MatchedPattern(Vessel vessel, string? targetBranch)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            string branch = ShortName(targetBranch);
            if (branch.Length == 0) return null;

            List<string> patterns = vessel.ProtectedBranchPatterns ?? new List<string>();
            bool anyPattern = false;
            foreach (string pattern in patterns)
            {
                if (String.IsNullOrWhiteSpace(pattern)) continue;
                anyPattern = true;
                if (Matches(branch, pattern.Trim())) return pattern;
            }

            if (vessel.RequirePullRequestForProtectedBranches && !anyPattern
                && String.Equals(branch, ShortName(vessel.DefaultBranch), StringComparison.OrdinalIgnoreCase))
                return vessel.DefaultBranch;
            return null;
        }

        /// <summary>
        /// Whether a source branch is a release branch of the vessel.
        /// </summary>
        /// <param name="vessel">The vessel.</param>
        /// <param name="sourceBranch">The branch that would land.</param>
        /// <returns>True for a release branch.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessel is null.</exception>
        public static bool IsReleaseBranch(Vessel vessel, string? sourceBranch)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            string prefix = String.IsNullOrWhiteSpace(vessel.ReleaseBranchPrefix) ? "release/" : vessel.ReleaseBranchPrefix.Trim();
            return ShortName(sourceBranch).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Why the vessel's settings refuse a landing, or null when they allow it. A protected branch takes a pull request
        /// or the merge queue, never a direct merge or push. A release branch lands through the merge queue when the vessel
        /// requires it. Mode None lands nothing and is never refused.
        /// </summary>
        /// <param name="vessel">The vessel.</param>
        /// <param name="sourceBranch">The branch that would land, when known.</param>
        /// <param name="targetBranch">The branch it would land on.</param>
        /// <param name="mode">How it would land.</param>
        /// <returns>The reason, with what to do about it, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessel is null.</exception>
        public static string? RefusalReason(Vessel vessel, string? sourceBranch, string? targetBranch, LandingModeEnum mode)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (mode == LandingModeEnum.None || mode == LandingModeEnum.MergeQueue) return null;

            if (vessel.RequireMergeQueueForReleaseBranches && IsReleaseBranch(vessel, sourceBranch)
                && !String.Equals(ShortName(sourceBranch), ShortName(targetBranch), StringComparison.OrdinalIgnoreCase))
            {
                return "Branch " + sourceBranch + " is a release branch, and this vessel lands release branches only through the merge queue"
                    + " (landing mode here: " + mode + "). Set the landing mode to MergeQueue, or change the vessel's branch policy.";
            }

            if (mode == LandingModeEnum.PullRequest || !vessel.RequirePullRequestForProtectedBranches) return null;
            string? pattern = MatchedPattern(vessel, targetBranch);
            if (pattern == null) return null;
            return "Branch " + targetBranch + " is protected (pattern " + pattern + "), and this vessel lands on protected branches only through a pull request or the merge queue"
                + " (landing mode here: " + mode + "). Set the landing mode to PullRequest or MergeQueue, or change the vessel's branch policy.";
        }

        private static string ShortName(string? branch)
        {
            string name = (branch ?? "").Trim();
            return name.StartsWith("refs/heads/", StringComparison.Ordinal) ? name.Substring("refs/heads/".Length) : name;
        }

        private static bool Matches(string branch, string pattern)
        {
            if (String.Equals(branch, pattern, StringComparison.OrdinalIgnoreCase)) return true;
            string expression = "^" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return Regex.IsMatch(branch, expression, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
    }
}
