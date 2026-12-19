namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Composes a stage list for one voyage (AG-6.6). The list is checked by <see cref="PipelineCompositionPolicy"/> and stored
    /// as a pipeline marked composed: it is not in the catalog, it runs the one voyage dispatched with its id, and the policy runs
    /// again when that voyage is created. A person saves it into the catalog by updating it.
    /// </summary>
    public sealed class PipelineComposer
    {
        private static readonly string _DefaultStageEmployee = new PipelineStage().EmployeeName;
        private readonly DatabaseDriver _Database;
        private readonly StageEmployeeResolver _Employees;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public PipelineComposer(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = new StageEmployeeResolver(database);
        }

        /// <summary>
        /// Check a stage list and say what composing it would store. Nothing is written.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Stages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The objections and the pipeline as it would be stored.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a stage names a captain outside the caller's tenant.</exception>
        public async Task<PipelineComposition> PreviewAsync(AuthContext caller, PipelineComposeRequest request, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);
            Pipeline pipeline = Build(caller, request);
            foreach (PipelineStage stage in pipeline.Stages.Where(s => s.Duty == null))
            {
                // An employee with a name of its own brings its duty. Judged as General, its stage would be refused.
                Employee? employee = await EmployeeScopeLookup.ReadAsync(_Database, caller.TenantId, EmployeeScopeLookup.IsId(stage.EmployeeId) ? stage.EmployeeId : stage.EmployeeName, caller.UserId, token).ConfigureAwait(false);
                if (employee != null) stage.Duty = StageEmployeeResolver.DutyOf(employee.Name, employee);
            }

            string? targetError = await new CaptainReferenceValidator(_Database).CheckStagesAsync(caller.IsAdmin ? null : caller.TenantId, pipeline.Stages, token).ConfigureAwait(false);
            if (targetError != null) throw new ArgumentException(targetError, nameof(request));
            List<PipelineCompositionFinding> findings = await PipelineCompositionPolicy.CheckAsync(_Employees, pipeline.Stages, caller.TenantId, caller.UserId, caller.EmployeeId, token).ConfigureAwait(false);
            if (!findings.Any(f => f.Rule == PipelineCompositionRuleEnum.DutyNotAStage))
                foreach (PipelineStage stage in pipeline.Stages.Where(s => !findings.Any(f => f.StageOrder == s.Order)).ToList())
                    if (!await IsKnownAsync(caller, stage, token).ConfigureAwait(false))
                        findings.Add(new PipelineCompositionFinding
                        {
                            StageOrder = stage.Order, Rule = PipelineCompositionRuleEnum.DutyUnreachable,
                            Message = "Stage " + stage.Order + ": no employee is named " + stage.EmployeeName + ". Hire it first, or name another one. A stage that names only its duty is done by the built-in employee of the duty."
                        });
            return new PipelineComposition { Valid = findings.Count == 0, Findings = findings, Pipeline = pipeline };
        }

        /// <summary>
        /// Check a stage list and store it as a composed pipeline for one voyage.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Stages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored pipeline; dispatch the voyage with its id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the policy objects, with every objection.</exception>
        public async Task<PipelineComposition> ComposeAsync(AuthContext caller, PipelineComposeRequest request, CancellationToken token = default)
        {
            PipelineComposition composition = await PreviewAsync(caller, request, token).ConfigureAwait(false);
            if (!composition.Valid) throw new ArgumentException(Describe(composition.Findings), nameof(request));
            Pipeline pipeline = composition.Pipeline!;
            await PipelineStageEmployees.BindAsync(_Database, pipeline, pipeline.Stages, token).ConfigureAwait(false);
            composition.Pipeline = await _Database.Pipelines.CreateAsync(pipeline, token).ConfigureAwait(false);
            composition.Stored = true;
            return composition;
        }

        /// <summary>
        /// Refuse to start a voyage with a composed pipeline that already ran one, or whose stages the policy now objects to: an
        /// employee may have been retired or given another duty since it was composed.
        /// </summary>
        /// <param name="employees">Resolves the employee of each stage.</param>
        /// <param name="pipeline">Composed pipeline.</param>
        /// <param name="tenantId">Tenant of the voyage.</param>
        /// <param name="userId">User of the voyage.</param>
        /// <param name="dispatchingEmployeeId">Employee that dispatches, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees or pipeline is null.</exception>
        /// <exception cref="ArgumentException">Thrown when it may not run.</exception>
        public static async Task RequireRunnableAsync(StageEmployeeResolver employees, Pipeline pipeline, string? tenantId, string? userId, string? dispatchingEmployeeId, CancellationToken token = default)
        {
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            if (!pipeline.IsComposed) return;
            if (!String.IsNullOrEmpty(pipeline.ComposedForVoyageId))
                throw AlreadyRan(pipeline);
            List<PipelineCompositionFinding> findings = await PipelineCompositionPolicy.CheckAsync(employees, pipeline.Stages, tenantId, userId, dispatchingEmployeeId, token).ConfigureAwait(false);
            if (findings.Count > 0) throw new ArgumentException(Describe(findings), nameof(pipeline));
        }

        /// <summary>
        /// Give a composed pipeline to the one voyage it runs, before the voyage is written. Any other pipeline is left as it is.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="pipeline">Pipeline, changed in place.</param>
        /// <param name="voyageId">Voyage about to be written.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or pipeline is null.</exception>
        /// <exception cref="ArgumentException">Thrown when another voyage has it.</exception>
        public static async Task ClaimAsync(DatabaseDriver database, Pipeline pipeline, string voyageId, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            if (!pipeline.IsComposed) return;
            if (await database.Pipelines.ClaimComposedAsync(pipeline.Id, voyageId, token).ConfigureAwait(false))
            {
                pipeline.ComposedForVoyageId = voyageId;
                return;
            }

            Pipeline? now = await database.Pipelines.ReadAsync(pipeline.Id, token).ConfigureAwait(false);
            if (now != null && !now.IsComposed) return; // A person saved it into the catalog meanwhile.
            throw AlreadyRan(now ?? pipeline);
        }

        /// <summary>
        /// Save a composed pipeline into the catalog when a person updates it. An employee's run never does, and any other pipeline
        /// is left as it is.
        /// </summary>
        /// <param name="caller">Who updates it.</param>
        /// <param name="pipeline">Pipeline, changed in place.</param>
        /// <param name="name">Name for the catalog, or null to keep the composed one.</param>
        /// <returns>True when it was saved into the catalog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or pipeline is null.</exception>
        public static bool SaveIntoCatalog(AuthContext caller, Pipeline pipeline, string? name = null)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (pipeline == null) throw new ArgumentNullException(nameof(pipeline));
            if (!pipeline.IsComposed || !String.IsNullOrEmpty(caller.EmployeeId)) return false;
            pipeline.IsComposed = false;
            pipeline.ComposedForVoyageId = null;
            if (!String.IsNullOrWhiteSpace(name)) pipeline.Name = name.Trim();
            return true;
        }

        /// <summary>
        /// The objections as one message.
        /// </summary>
        /// <param name="findings">Objections.</param>
        /// <returns>The message.</returns>
        public static string Describe(IReadOnlyList<PipelineCompositionFinding> findings)
        {
            if (findings == null || findings.Count == 0) return "The composition policy has no objection.";
            return "The composition policy refuses the stage list: " + String.Join(" ", findings.Select(f => f.Message));
        }

        // A stage whose employee does not exist would run as the built-in employee of its duty, and nobody would notice.
        private async Task<bool> IsKnownAsync(AuthContext caller, PipelineStage stage, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(stage.EmployeeName) || stage.EmployeeName == DutyCatalog.For(DutyResolver.Of(stage)).BuiltInEmployeeName) return true;
            if (await EmployeeScopeLookup.ReadAsync(_Database, caller.TenantId, stage.EmployeeName, caller.UserId, token).ConfigureAwait(false) != null) return true;
            return EmployeeScopeLookup.IsId(stage.EmployeeId) && await EmployeeScopeLookup.ReadAsync(_Database, caller.TenantId, stage.EmployeeId, caller.UserId, token).ConfigureAwait(false) != null;
        }

        private static ArgumentException AlreadyRan(Pipeline pipeline)
        {
            return new ArgumentException("The composed pipeline " + pipeline.Name + " already ran voyage " + pipeline.ComposedForVoyageId
                + ". A composed pipeline runs one voyage: compose the stages again, or save it into the catalog first.", nameof(pipeline));
        }

        private static Pipeline Build(AuthContext caller, PipelineComposeRequest request)
        {
            Pipeline pipeline = new Pipeline();
            pipeline.Name = "composed-" + pipeline.Id.Substring(Math.Max(0, pipeline.Id.Length - 12)).ToLowerInvariant();
            pipeline.Description = String.IsNullOrWhiteSpace(request.Description) ? "Composed for one voyage." : request.Description.Trim();
            pipeline.TenantId = caller.TenantId;
            pipeline.UserId = caller.UserId;
            pipeline.Scope = ScopedVisibility.ResolveCreateScope(caller, ScopeEnum.TenantWide);
            pipeline.JudgeStrength = request.JudgeStrength ?? JudgeStrengthPolicyEnum.Wait;
            pipeline.IsComposed = true;
            pipeline.ComposedByEmployeeId = caller.EmployeeId;
            int order = 1;
            foreach (PipelineStage stage in (request.Stages ?? new List<PipelineStage>()).Where(s => s != null).OrderBy(s => s.Order))
            {
                stage.Order = order++;
                // A stage that names only its duty carries the default name; the duty's own built-in employee stands for it.
                if (stage.Duty.HasValue && String.IsNullOrEmpty(stage.EmployeeId) && stage.EmployeeName == _DefaultStageEmployee && Enum.IsDefined(stage.Duty.Value))
                    stage.EmployeeName = DutyCatalog.For(stage.Duty.Value).BuiltInEmployeeName ?? stage.EmployeeName;
                stage.PipelineId = pipeline.Id;
                pipeline.Stages.Add(stage);
            }

            return pipeline;
        }
    }
}
