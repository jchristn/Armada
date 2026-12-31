namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The employee that verifies is never the one that built (AG-6.4). A plan slice or a composed stage list in which the
    /// verifying employee is the builder is refused, whoever wrote it: a person, an executive or the built-in architect. When
    /// the verifier is routed, a captain on another login and another model than every author is preferred when one is free
    /// (<see cref="MissionCaptainRouter"/>).
    /// </summary>
    public static class VerifierIndependence
    {
        /// <summary>
        /// Whether a verifier is the builder. Names and ids compare without case; an unnamed side is never the same.
        /// </summary>
        /// <param name="builder">Employee name or id that builds.</param>
        /// <param name="verifier">Employee name or id that verifies.</param>
        /// <returns>True when they are the same employee.</returns>
        public static bool IsSameEmployee(string? builder, string? verifier)
        {
            if (String.IsNullOrWhiteSpace(builder) || String.IsNullOrWhiteSpace(verifier)) return false;
            return String.Equals(builder.Trim(), verifier.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The finding for a plan slice whose verifier is its builder, for the plan validator.
        /// </summary>
        /// <param name="builder">Employee that builds the slice.</param>
        /// <param name="verifier">Employee named to verify it.</param>
        /// <returns>The message, or null when the verifier is independent.</returns>
        public static string? SliceFinding(string? builder, string? verifier)
        {
            if (!IsSameEmployee(builder, verifier)) return null;
            return "the verifier " + verifier!.Trim() + " is the employee that builds the slice; name another employee to verify it";
        }

        /// <summary>
        /// Findings for a stage list in which a verifying stage is held by the employee of a work stage before it.
        /// </summary>
        /// <param name="stages">Stages, in order.</param>
        /// <returns>One finding per verifying stage that is not independent.</returns>
        /// <exception cref="ArgumentNullException">Thrown when stages is null.</exception>
        public static List<PipelineCompositionFinding> CheckStages(IReadOnlyList<PipelineStage> stages)
        {
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            List<PipelineCompositionFinding> findings = new List<PipelineCompositionFinding>();
            List<PipelineStage> ordered = stages.Where(s => s != null).OrderBy(s => s.Order).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                PipelineStage verifier = ordered[i];
                if (!DutyCatalog.For(DutyResolver.Of(verifier)).Verifies) continue;
                PipelineStage? builder = ordered.Take(i).LastOrDefault(s => IsWork(s) && SameStageEmployee(s, verifier));
                if (builder == null) continue;
                findings.Add(Finding(verifier, verifier.EmployeeName, builder));
            }

            return findings;
        }

        internal static PipelineCompositionFinding Finding(PipelineStage verifier, string employeeName, PipelineStage builder)
        {
            return new PipelineCompositionFinding
            {
                StageOrder = verifier.Order,
                Rule = PipelineCompositionRuleEnum.VerifierNotIndependent,
                Message = "Stage " + verifier.Order + " verifies with " + employeeName + ", which also does the work of stage " + builder.Order
                    + ". Give the verifying stage another employee."
            };
        }

        internal static bool IsEmployee(Employee employee, string? reference)
        {
            return IsSameEmployee(employee.Id, reference) || IsSameEmployee(employee.Name, reference);
        }

        internal static bool IsWork(PipelineStage stage)
        {
            return DutyCatalog.For(DutyResolver.Of(stage)).RecoveryKind is RecoveryDutyKindEnum.Work or RecoveryDutyKindEnum.Release or RecoveryDutyKindEnum.Operate;
        }

        private static bool SameStageEmployee(PipelineStage a, PipelineStage b)
        {
            if (!String.IsNullOrEmpty(a.EmployeeId) && !String.IsNullOrEmpty(b.EmployeeId)) return String.Equals(a.EmployeeId, b.EmployeeId, StringComparison.Ordinal);
            return IsSameEmployee(a.EmployeeName, b.EmployeeName);
        }
    }
}
