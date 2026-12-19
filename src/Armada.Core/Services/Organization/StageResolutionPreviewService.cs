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

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public StageResolutionPreviewService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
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
            foreach (PipelineStage stage in found.Stages.OrderBy(s => s.Order))
            {
                StageEmployeeResolution resolution;
                try
                {
                    resolution = await resolver.ResolveAsync(new StageEmployeeRequest
                    {
                        TenantId = tenantId,
                        UserId = caller.UserId,
                        Employee = String.IsNullOrWhiteSpace(request.Employee) ? null : request.Employee.Trim(),
                        Duty = request.Duty,
                        Stage = stage,
                        DispatchingEmployeeId = dispatcherId
                    }, token).ConfigureAwait(false);
                }
                catch (NoEmployeeForDutyException ex)
                {
                    // The preview says which stage nobody would do; the dispatch is what is refused.
                    preview.Stages.Add(new StageResolutionLine { Order = stage.Order, Duty = ex.Duty, EmployeeName = stage.EmployeeName, Source = StageEmployeeSourceEnum.None, Explanation = ex.Message });
                    continue;
                }

                preview.Stages.Add(new StageResolutionLine
                {
                    Order = stage.Order,
                    Duty = resolution.Duty,
                    EmployeeId = resolution.Employee?.Id,
                    EmployeeName = resolution.EmployeeName,
                    Source = resolution.Source,
                    Explanation = resolution.Explanation
                });
            }

            return preview;
        }

        #endregion
    }
}
