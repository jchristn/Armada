namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Says who would do each stage of a pipeline if it were dispatched now, by the rules of <see cref="StageEmployeeResolver"/>
    /// (AG-3.14). Writes nothing.
    /// </summary>
    public sealed class StageResolutionPreviewService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly Armada.Core.Services.Routing.DispatchRouter _Router;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings, or null for the defaults.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public StageResolutionPreviewService(DatabaseDriver database, Armada.Core.Settings.ArmadaSettings? settings = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Router = new Armada.Core.Services.Routing.DispatchRouter(database, settings ?? new Armada.Core.Settings.ArmadaSettings());
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Preview the stages of a pipeline.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="pipeline">Pipeline name or id.</param>
        /// <param name="request">Whose dispatch, or null for the caller's.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Who would do each stage, and why.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the pipeline or the dispatching employee is not one the caller may see.</exception>
        /// <exception cref="ArgumentException">Thrown when the employee assigned cannot take the work.</exception>
        public async Task<StageResolutionPreview> PreviewAsync(AuthContext caller, string pipeline, StageResolutionPreviewRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            request ??= new StageResolutionPreviewRequest();
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            Pipeline? found = String.IsNullOrWhiteSpace(pipeline) ? null
                : await _Database.Pipelines.ReadByNameAsync(pipeline.Trim(), token).ConfigureAwait(false) ?? await _Database.Pipelines.ReadAsync(pipeline.Trim(), token).ConfigureAwait(false);
            if (found == null || !ScopedVisibility.CanView(caller, found.Scope, found.TenantId, found.UserId)) throw new KeyNotFoundException("Pipeline not found: " + pipeline + ".");

            string? dispatcherId = null;
            if (!String.IsNullOrWhiteSpace(request.DispatchingEmployee))
            {
                Employee? dispatcher = await EmployeeScopeLookup.ReadAsync(_Database, tenantId, request.DispatchingEmployee.Trim(), caller.UserId, token).ConfigureAwait(false);
                if (dispatcher == null || !ScopedVisibility.CanView(caller, dispatcher.Scope, dispatcher.TenantId, dispatcher.UserId))
                    throw new KeyNotFoundException("Employee not found: " + request.DispatchingEmployee + ". List the employees to see their names and ids.");
                dispatcherId = dispatcher.Id;
            }
            else if (CallerKinds.IsRun(caller))
            {
                dispatcherId = caller.EmployeeId;
            }

            StageEmployeeResolver resolver = new StageEmployeeResolver(_Database);
            StageResolutionPreview preview = new StageResolutionPreview { PipelineId = found.Id, PipelineName = found.Name, DispatchingEmployeeId = dispatcherId };
            List<PipelineStage> stages = found.Stages.OrderBy(s => s.Order).ToList();
            string? employee = String.IsNullOrWhiteSpace(request.Employee) ? null : request.Employee.Trim();
            DutyEnum? duty = request.Duty;
            // As VoyageCreationService does: a default pipeline is skipped when the mission says who does it, and the stages of a pipeline
            // of more than a Build stage decide their own employees.
            bool named = employee != null || duty.HasValue;
            bool skipped = request.PipelineIsDefault && named;
            if (skipped) stages = new List<PipelineStage> { new PipelineStage { Order = 1 } };
            bool staged = !skipped && (stages.Count > 1 || (stages.Count == 1 && DutyResolver.Of(stages[0]) != DutyEnum.Build));
            await resolver.RequireTakesMissionsAsync(tenantId, caller.UserId, employee, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(request.Title) || !String.IsNullOrWhiteSpace(request.Description))
            {
                Armada.Core.Services.Routing.DispatchRoute route = await _Router.DecideAsync(new Armada.Core.Services.Routing.DispatchRoutingRequest
                {
                    TenantId = tenantId, UserId = caller.UserId, DispatchingEmployeeId = dispatcherId, Title = request.Title, Description = request.Description, Mode = request.Mode,
                    OwnedPaths = request.OwnedPaths, WorkspaceKind = request.WorkspaceKind, Employee = employee, Duty = duty, Pipeline = skipped ? null : found, PipelineNamed = !request.PipelineIsDefault
                }, token).ConfigureAwait(false);
                preview.RoutingAdvice = route.Advice;
                if (route.Duty.HasValue)
                {
                    // The work leaves the pipeline: one stage, or the work and its review.
                    stages = route.Stages.Count > 0 ? route.Stages : new List<PipelineStage> { new PipelineStage { Order = 1, Duty = route.Duty } };
                    staged = route.Stages.Count > 0;
                    duty = route.Stages.Count > 0 ? null : route.Duty;
                }
            }

            foreach (PipelineStage stage in stages)
            {
                StageEmployeeResolution resolution;
                try
                {
                    resolution = await resolver.ResolveAsync(new StageEmployeeRequest
                    {
                        TenantId = tenantId,
                        UserId = caller.UserId,
                        Employee = staged ? null : employee,
                        Duty = staged ? null : duty,
                        Stage = stage,
                        DispatchingEmployeeId = dispatcherId
                    }, token).ConfigureAwait(false);
                }
                catch (NoEmployeeForDutyException ex)
                {
                    // The preview says which stage nobody would do; the dispatch is what is refused.
                    preview.Stages.Add(new StageResolutionLine { Order = stage.Order, Duty = ex.Duty, EmployeeName = null, Source = StageEmployeeSourceEnum.None, Explanation = ex.Message });
                    continue;
                }

                preview.Stages.Add(new StageResolutionLine
                {
                    Order = stage.Order,
                    Duty = resolution.Duty,
                    EmployeeId = resolution.Employee?.Id,
                    // A name that belongs to nobody would read as if somebody did the stage.
                    EmployeeName = resolution.Employee?.Name,
                    Source = resolution.Source,
                    Explanation = resolution.Employee == null && resolution.EmployeeName != null ? "Nobody" + resolution.Explanation.Substring(resolution.EmployeeName.Length) : resolution.Explanation
                });
            }

            return preview;
        }

        #endregion
    }
}
