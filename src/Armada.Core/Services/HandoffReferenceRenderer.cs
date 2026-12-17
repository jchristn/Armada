namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Renders a prior stage's handoff by reference (R17-5.7) for a captain that can read files: the verdict, required
    /// actions, unresolved findings and check results stay in the prompt; the stage output, the diff and the earlier
    /// stages are files under <c>.armada/</c> in the dock, listed with the diff stat, the changed files and the tests
    /// that matter. Stateless and thread safe.
    /// </summary>
    public static class HandoffReferenceRenderer
    {
        #region Public-Members

        /// <summary>Most findings listed in the prompt; the rest are in the artifact file.</summary>
        public const int MaxFindings = 25;

        /// <summary>Most changed files listed in the prompt.</summary>
        public const int MaxChangedFiles = 60;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Render the reference handoff.
        /// </summary>
        /// <param name="reference">What to name.</param>
        /// <returns>A rendering whose <see cref="HandoffRendering.Diff"/> carries the changes and file list.</returns>
        /// <exception cref="ArgumentNullException">Thrown when reference or its prior artifact is null.</exception>
        public static HandoffRendering Render(HandoffReference reference)
        {
            if (reference?.Prior == null) throw new ArgumentNullException(nameof(reference));
            HandoffArtifact prior = reference.Prior;

            StringBuilder header = new StringBuilder();
            header.Append("Handoff artifact ").Append(prior.Id).Append(" from ").Append(prior.EmployeeName ?? "unknown").Append(" mission ")
                .Append(prior.MissionId).Append(", attempt ").Append(prior.Attempt).Append(". Verdict: ").Append(prior.Verdict ?? "none recorded")
                .Append(". Commits: ").Append(prior.CommitReferences.Count == 0 ? "none recorded" : String.Join(", ", prior.CommitReferences.Take(5))).Append(".\n")
                .Append("This handoff is by reference: the stage's full output, its diff and the earlier stages are files in your worktree, listed ")
                .Append("under Stage artifacts. Read what you need with your file tools. They are not part of the work; do not commit them.\n");

            StringBuilder actions = new StringBuilder();
            if (prior.RequiredActions.Count > 0)
                actions.Append("#### Required actions\n").Append(HandoffRenderer.ListOrNone(prior.RequiredActions));
            if (prior.CheckResults.Count > 0)
                actions.Append("#### Check results\n").Append(HandoffRenderer.ChecksText(prior.CheckResults));

            List<HandoffFinding> open = prior.Findings.Where(f => !f.Resolved)
                .OrderBy(f => f.Severity == HandoffFindingSeverityEnum.Blocking ? 0 : 1).ThenBy(f => f.Number).ToList();
            StringBuilder findings = new StringBuilder();
            if (open.Count > 0)
            {
                findings.Append("#### Unresolved findings\n");
                foreach (HandoffFinding finding in open.Take(MaxFindings)) findings.Append(HandoffRenderer.FindingText(finding)).Append('\n');
                if (open.Count > MaxFindings)
                    findings.Append(open.Count - MaxFindings).Append(" more finding(s) are in ").Append(reference.PriorPath).Append(".\n");
            }

            HandoffRendering rendering = new HandoffRendering();
            rendering.Findings = open;
            rendering.FindingsText = findings.ToString();
            rendering.EvidenceWithoutFindings = header.ToString() + actions.ToString();
            rendering.Evidence = header.ToString() + findings.ToString() + actions.ToString();
            rendering.Diff = ChangesText(reference);
            rendering.Pointer = HandoffPointerKindEnum.File;
            rendering.FilePath = reference.PriorPath;
            rendering.EstimatedTokens = HandoffRenderer.EstimateTokens(rendering.Evidence) + HandoffRenderer.EstimateTokens(rendering.Diff);
            rendering.BudgetTokens = rendering.EstimatedTokens;
            return rendering;
        }

        #endregion

        #region Private-Methods

        private static string ChangesText(HandoffReference reference)
        {
            HandoffArtifact prior = reference.Prior;
            StringBuilder text = new StringBuilder("#### Changes\n");
            List<DiffStatEntry> stat = DiffStatReader.Read(prior.Diff);
            if (stat.Count > 0)
            {
                text.Append(stat.Count).Append(" file(s) changed, +").Append(stat.Sum(e => e.Added)).Append(" -").Append(stat.Sum(e => e.Removed)).Append('\n');
                foreach (DiffStatEntry entry in stat.Take(MaxChangedFiles))
                    text.Append("- ").Append(entry.Path).Append(" (+").Append(entry.Added).Append(" -").Append(entry.Removed).Append(")\n");
                if (stat.Count > MaxChangedFiles) text.Append("- and ").Append(stat.Count - MaxChangedFiles).Append(" more in the diff file\n");
            }
            else if (prior.DiffLength > 0)
            {
                text.Append("The diff (").Append(prior.DiffLength).Append(" characters) was too large to store; run git log and git diff in your worktree.\n");
            }
            else
            {
                text.Append("No diff was recorded for this stage.\n");
            }

            text.Append("#### Relevant tests\n");
            if (reference.RelevantTests.Count > 0)
                foreach (string test in reference.RelevantTests) text.Append("- ").Append(test).Append('\n');
            else
                text.Append("None found by name; look for tests beside the changed files.\n");

            text.Append("#### Stage artifacts\n");
            text.Append("- ").Append(reference.PriorPath).Append(": the complete ").Append(prior.EmployeeName ?? "prior stage")
                .Append(" artifact (every finding, check, the full output and the full diff)\n");
            if (!String.IsNullOrEmpty(reference.DiffPath)) text.Append("- ").Append(reference.DiffPath).Append(": the diff alone\n");
            for (int i = 0; i < reference.Earlier.Count && i < reference.EarlierPaths.Count; i++)
            {
                HandoffArtifact earlier = reference.Earlier[i];
                text.Append("- ").Append(reference.EarlierPaths[i]).Append(": earlier stage, ").Append(earlier.EmployeeName ?? "unknown")
                    .Append(" mission ").Append(earlier.MissionId).Append(" (verdict ").Append(earlier.Verdict ?? "none recorded").Append(")\n");
            }

            return text.ToString();
        }

        #endregion
    }
}
