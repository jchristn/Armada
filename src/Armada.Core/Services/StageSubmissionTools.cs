namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Names of the submit tools and which employee submits what (archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-6.2). The same names are
    /// used by the MCP tools and by the native tools of the API endpoint runtime.
    /// </summary>
    public static class StageSubmissionTools
    {
        /// <summary>
        /// Tool an Architect submits its plan with.
        /// </summary>
        public const string SubmitPlan = "armada_submit_plan";

        /// <summary>
        /// Tool a Judge submits its verdict with.
        /// </summary>
        public const string SubmitVerdict = "armada_submit_verdict";

        /// <summary>
        /// Tool every other contract employee submits its result with.
        /// </summary>
        public const string SubmitResult = "armada_submit_result";

        /// <summary>
        /// Tool a Research employee submits its report with (AG-6.13).
        /// </summary>
        public const string SubmitReport = "armada_submit_report";

        /// <summary>
        /// Tool a Triage employee submits its decision with (AG-6.13).
        /// </summary>
        public const string SubmitTriage = "armada_submit_triage";

        /// <summary>
        /// Tool a Release employee submits its release with (AG-8.10).
        /// </summary>
        public const string SubmitRelease = "armada_submit_release";

        /// <summary>
        /// Environment variable the Admiral sets on a mission launch to name the submit tool the stage must call, so a runtime
        /// knows which native tool to offer without reading the prompt.
        /// </summary>
        public const string ToolEnvironmentVariable = "ARMADA_SUBMIT_TOOL";

        /// <summary>
        /// Environment variable that carries the stage's duty (<see cref="DutyEnum"/>) next to <see cref="ToolEnvironmentVariable"/>, so a native
        /// submit tool checks the same contract the Admiral does.
        /// </summary>
        public const string DutyEnvironmentVariable = "ARMADA_SUBMIT_DUTY";

        /// <summary>
        /// What a duty submits (<see cref="DutyDefinition.OutputContract"/>), or null for a duty without a contract.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>The kind, or null.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static StageSubmissionKindEnum? KindFor(DutyEnum duty)
        {
            return DutyCatalog.For(duty).OutputContract;
        }

        /// <summary>
        /// The tool name for a submission kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Tool name.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined kind.</exception>
        public static string ToolFor(StageSubmissionKindEnum kind)
        {
            switch (kind)
            {
                case StageSubmissionKindEnum.Plan: return SubmitPlan;
                case StageSubmissionKindEnum.Verdict: return SubmitVerdict;
                case StageSubmissionKindEnum.Result: return SubmitResult;
                case StageSubmissionKindEnum.Report: return SubmitReport;
                case StageSubmissionKindEnum.Triage: return SubmitTriage;
                case StageSubmissionKindEnum.Release: return SubmitRelease;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// The submit tool a duty calls, or null for a duty without one.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>Tool name, or null.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static string? ToolForDuty(DutyEnum duty)
        {
            StageSubmissionKindEnum? kind = KindFor(duty);
            return kind.HasValue ? ToolFor(kind.Value) : null;
        }

        /// <summary>
        /// The kind a submit tool name submits, or null for any other name.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>The kind, or null.</returns>
        public static StageSubmissionKindEnum? KindForTool(string? toolName)
        {
            if (String.Equals(toolName, SubmitPlan, StringComparison.Ordinal)) return StageSubmissionKindEnum.Plan;
            if (String.Equals(toolName, SubmitVerdict, StringComparison.Ordinal)) return StageSubmissionKindEnum.Verdict;
            if (String.Equals(toolName, SubmitResult, StringComparison.Ordinal)) return StageSubmissionKindEnum.Result;
            if (String.Equals(toolName, SubmitReport, StringComparison.Ordinal)) return StageSubmissionKindEnum.Report;
            if (String.Equals(toolName, SubmitTriage, StringComparison.Ordinal)) return StageSubmissionKindEnum.Triage;
            if (String.Equals(toolName, SubmitRelease, StringComparison.Ordinal)) return StageSubmissionKindEnum.Release;
            return null;
        }

        /// <summary>
        /// The tool description shown to the model.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Description.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown for an undefined kind.</exception>
        public static string DescriptionFor(StageSubmissionKindEnum kind)
        {
            const string tail = " The submission is checked at once; on errors nothing is stored and the errors are returned so you can fix them and call again. The last accepted submission is your result and replaces any marker lines in your reply.";
            switch (kind)
            {
                case StageSubmissionKindEnum.Plan:
                    return "Submit your plan (contract version " + StageOutputContract.PlanContractVersion + ") for this mission. Only the mission of a Plan stage may call it." + tail;
                case StageSubmissionKindEnum.Verdict:
                    return "Submit your Judge verdict, the three review lenses, structured findings and the evidence you checked for this mission. Only the Judge of the mission may call it." + tail;
                case StageSubmissionKindEnum.Result:
                    return "Submit your stage result (complete, or blocked for a verifier), the report sections your contract lists, structured findings and the evidence you checked. Only the captain of the mission may call it." + tail;
                case StageSubmissionKindEnum.Report:
                    return "Submit your Research report: a summary, the full report as body (or bodyArtifactId for an artifact that holds it), every source with its link, and your confidence. Only a Research stage may call it." + tail;
                case StageSubmissionKindEnum.Triage:
                    return "Submit your Triage decision for the item: its classification, its priority, the earlier items it repeats, and where it goes (route, close, escalate or defer) with the reason. Only a Triage stage may call it." + tail;
                case StageSubmissionKindEnum.Release:
                    return "Submit your release: the version with the reason for it, every artifact with its SHA-256 and where it went, the tag, the notes and your evidence. Only a Release stage can submit one. Armada asks each registry itself, so report exactly what happened. Never include a key.";
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }
}
