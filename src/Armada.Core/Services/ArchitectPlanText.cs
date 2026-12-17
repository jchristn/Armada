namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Text rules around Architect plans: the Sizing block of the prompt, and recognizing agent telemetry lines. Pure functions with no state.
    /// </summary>
    internal static class ArchitectPlanText
    {
        private static readonly Regex _TelemetryNumberRegex = new Regex(@"^[\d,]+$", RegexOptions.Compiled);

        /// <summary>
        /// What the Architect must declare when a plan may have more than one slice (R17-5.12).
        /// </summary>
        internal const string OwnershipText = "Ownership: give every implementation slice ownedPaths (the files or dir/ prefixes it may change) and readsPaths (what it reads but must not change), relative to the repository root. Armada runs sibling slices at the same time only when their ownedPaths do not overlap, neither owns a path the other reads, and neither is the other's parent; a slice without ownedPaths runs alone. A plan with more than one implementation slice and a slice without ownedPaths is sent back.\n";

        /// <summary>
        /// The Sizing block of an Architect's instructions (R17-5.3): what the size probe measured and the slice cap.
        /// Empty when there is no probe.
        /// </summary>
        internal static string SizingBlock(Armada.Core.Models.SizeProbeResult? probe)
        {
            if (probe == null) return "";
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            text.Append("## Sizing\n");
            text.Append("Armada measured this request before you planned it (no model call): size ").Append(probe.SizeClass)
                .Append(". It names ").Append(probe.NamedFiles).Append(probe.NamedFiles == 1 ? " existing file" : " existing files")
                .Append(" (").Append(probe.CoveredLines).Append(" lines) and ").Append(probe.NewFiles).Append(probe.NewFiles == 1 ? " new path" : " new paths")
                .Append("; the repository tracks ").Append(probe.RepositoryFiles).Append(" files.");
            if (probe.RecentDiffLines.HasValue)
                text.Append(" Recent completed Worker missions on this vessel changed a median of ").Append(probe.RecentDiffLines.Value)
                    .Append(" lines (").Append(probe.RecentDiffSamples).Append(probe.RecentDiffSamples == 1 ? " mission)." : " missions).");
            text.Append('\n');
            if (probe.Evidence.Count > 0) text.Append("Named: ").Append(String.Join(", ", probe.Evidence)).Append('\n');
            if (probe.SliceCap.HasValue)
            {
                int cap = probe.SliceCap.Value;
                text.Append("Slice cap: plan at most ").Append(cap).Append(cap == 1 ? " slice" : " slices")
                    .Append(probe.CapSource == Armada.Core.Enums.SliceCapSourceEnum.Pipeline ? " (set by the pipeline)." : " (for a " + probe.SizeClass + " request).")
                    .Append(" The integration slice counts toward the cap. Fewer is better: every slice adds a Worker, Test Engineer and Judge round, so use one slice for a change one Worker can make and test, and split only where slices own disjoint files.");
                text.Append(" A plan over the cap is sent back once.\n");
            }
            else
            {
                text.Append("Slice cap: none (the pipeline allows any number of slices). Fewer is still better: every slice adds a Worker, Test Engineer and Judge round.\n");
            }
            if (!probe.SliceCap.HasValue || probe.SliceCap.Value > 1) text.Append(OwnershipText);
            return text.ToString();
        }

        /// <summary>True for a line of agent telemetry (token counts and similar) rather than plan text.</summary>
        internal static bool IsAgentTelemetryLine(string? line)
        {
            if (String.IsNullOrWhiteSpace(line)) return true;

            string trimmed = line.Trim();
            if (ProgressParser.TryParse(trimmed) != null) return true;

            return trimmed.Equals("tokens used", StringComparison.OrdinalIgnoreCase) ||
                _TelemetryNumberRegex.IsMatch(trimmed);
        }
    }
}
