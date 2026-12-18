namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Checks a composed stage list before it runs (AG-6.6): at most twelve stages; every stage a duty that runs as a stage; no
    /// duty twice without a work stage between; when work lands, a verifying stage after the last work stage, held by an
    /// employee independent of the builder (<see cref="VerifierIndependence"/>); and every stage's duty held by an employee the
    /// caller can reach. Landing follows the last stage, so "before any Land or Release stage" is "after the last work stage".
    /// </summary>
    public static class PipelineCompositionPolicy
    {
        /// <summary>
        /// Most stages a composed list may have.
        /// </summary>
        public const int MaxStages = 12;

        /// <summary>
        /// The rules that need no database.
        /// </summary>
        /// <param name="stages">Stages, in order.</param>
        /// <returns>Findings, empty when the list may run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when stages is null.</exception>
        public static List<PipelineCompositionFinding> Check(IReadOnlyList<PipelineStage> stages)
        {
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            List<PipelineCompositionFinding> findings = new List<PipelineCompositionFinding>();
            List<PipelineStage> ordered = stages.Where(s => s != null).OrderBy(s => s.Order).ToList();
            if (ordered.Count == 0)
            {
                findings.Add(new PipelineCompositionFinding { Rule = PipelineCompositionRuleEnum.Empty, Message = "The list has no stages. Add at least one work stage and a verifying stage." });
                return findings;
            }

            if (ordered.Count > MaxStages)
                findings.Add(new PipelineCompositionFinding
                {
                    Rule = PipelineCompositionRuleEnum.TooManyStages,
                    Message = "The list has " + ordered.Count + " stages and at most " + MaxStages + " are allowed. Split the work into more than one voyage."
                });

            bool stagesOk = true;
            foreach (PipelineStage stage in ordered)
            {
                DutyEnum duty = DutyResolver.Of(stage);
                if (DutyCatalog.For(duty).RunsAs == DutyRunKindEnum.Mission) continue;
                stagesOk = false;
                findings.Add(new PipelineCompositionFinding
                {
                    StageOrder = stage.Order,
                    Rule = PipelineCompositionRuleEnum.DutyNotAStage,
                    Message = "Stage " + stage.Order + " has the duty " + duty + ", which runs as turns of its employee and never as a stage. Remove the stage."
                });
            }

            if (!stagesOk) return findings;

            for (int i = 0; i < ordered.Count; i++)
            {
                DutyEnum duty = DutyResolver.Of(ordered[i]);
                for (int j = i - 1; j >= 0; j--)
                {
                    if (DutyResolver.Of(ordered[j]) != duty)
                    {
                        if (VerifierIndependence.IsWork(ordered[j])) break;
                        continue;
                    }

                    findings.Add(new PipelineCompositionFinding
                    {
                        StageOrder = ordered[i].Order,
                        Rule = PipelineCompositionRuleEnum.DutyRepeats,
                        Message = "Stage " + ordered[i].Order + " repeats the duty " + duty + " of stage " + ordered[j].Order
                            + " with no work stage between them. Remove one, or put a work stage between."
                    });
                    break;
                }
            }

            int lastWork = ordered.FindLastIndex(VerifierIndependence.IsWork);
            if (lastWork >= 0 && !ordered.Skip(lastWork + 1).Any(s => DutyCatalog.For(DutyResolver.Of(s)).Verifies))
                findings.Add(new PipelineCompositionFinding
                {
                    StageOrder = ordered[lastWork].Order,
                    Rule = PipelineCompositionRuleEnum.NoVerifierBeforeLanding,
                    Message = "The work of stage " + ordered[lastWork].Order + " would land with nothing verifying it. Add a verifying stage (" + DutyEnum.Judge
                        + ") after it, held by another employee."
                });

            findings.AddRange(VerifierIndependence.CheckStages(ordered));
            return findings;
        }

        /// <summary>
        /// Every rule, the reach of the caller included.
        /// </summary>
        /// <param name="resolver">Stage employee resolver.</param>
        /// <param name="stages">Stages, in order.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Person the work runs for.</param>
        /// <param name="dispatchingEmployeeId">Employee that composes the list, or null for a person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Findings, empty when the list may run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when resolver or stages is null.</exception>
        public static async Task<List<PipelineCompositionFinding>> CheckAsync(StageEmployeeResolver resolver, IReadOnlyList<PipelineStage> stages,
            string? tenantId, string? userId, string? dispatchingEmployeeId, CancellationToken token = default)
        {
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            List<PipelineCompositionFinding> findings = Check(stages);
            if (findings.Any(f => f.Rule == PipelineCompositionRuleEnum.Empty || f.Rule == PipelineCompositionRuleEnum.DutyNotAStage)) return findings;
            List<KeyValuePair<PipelineStage, Employee>> builders = new List<KeyValuePair<PipelineStage, Employee>>();
            foreach (PipelineStage stage in stages.Where(s => s != null).OrderBy(s => s.Order))
            {
                StageEmployeeResolution resolution;
                try
                {
                    resolution = await resolver.ResolveAsync(new StageEmployeeRequest
                    {
                        TenantId = tenantId, UserId = userId, Stage = stage, DispatchingEmployeeId = dispatchingEmployeeId
                    }, token).ConfigureAwait(false);
                }
                catch (ArgumentException ex)
                {
                    findings.Add(Unreachable(stage, ex.Message));
                    continue;
                }

                if (resolution.Employee == null)
                    findings.Add(Unreachable(stage, "Stage " + stage.Order + ": no employee you can reach holds the duty " + DutyResolver.Of(stage)
                        + " (" + resolution.Explanation + ") Hire one, or name an employee that holds it."));
                if (resolution.Employee == null) continue;

                // Two stages may name a duty each and still resolve to one employee that holds both.
                if (VerifierIndependence.IsWork(stage)) builders.Add(new KeyValuePair<PipelineStage, Employee>(stage, resolution.Employee));
                if (!DutyCatalog.For(DutyResolver.Of(stage)).Verifies || findings.Any(f => f.Rule == PipelineCompositionRuleEnum.VerifierNotIndependent && f.StageOrder == stage.Order)) continue;
                PipelineStage? built = builders.Where(b => String.Equals(b.Value.Id, resolution.Employee.Id, StringComparison.Ordinal)).Select(b => b.Key).LastOrDefault();
                if (built != null) findings.Add(VerifierIndependence.Finding(stage, resolution.Employee.Name, built));
            }

            return findings;
        }

        private static PipelineCompositionFinding Unreachable(PipelineStage stage, string message)
        {
            return new PipelineCompositionFinding { StageOrder = stage.Order, Rule = PipelineCompositionRuleEnum.DutyUnreachable, Message = message };
        }
    }
}
