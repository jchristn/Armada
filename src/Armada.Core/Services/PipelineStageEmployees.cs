namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Ties the stages of a pipeline to employee records when the pipeline is saved. A stage that only carries a name
    /// loses its employee when the employee is renamed; one that carries an id follows it. Stateless and thread safe.
    /// </summary>
    public static class PipelineStageEmployees
    {
        #region Public-Methods

        /// <summary>
        /// Set the employee id of each stage from its name. The name decides: a client that knows only names may send back
        /// the id of the employee the stage had before. A name no employee has (it was renamed since the client read the
        /// pipeline) falls back to the id. A stage that matches nobody keeps its name and has no id. A stage that names no duty
        /// takes that of its employee.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="pipeline">Pipeline the stages belong to; its tenant and owner decide which employees are visible.</param>
        /// <param name="stages">Stages, changed in place; null does nothing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or pipeline is null.</exception>
        public static async Task BindAsync(DatabaseDriver database, Pipeline pipeline, List<PipelineStage>? stages, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(pipeline);
            if (stages == null) return;
            foreach (PipelineStage stage in stages)
            {
                Employee? employee = await EmployeeScopeLookup.ReadAsync(database, pipeline.TenantId, stage.EmployeeName, pipeline.UserId, token).ConfigureAwait(false);
                if (employee == null && EmployeeScopeLookup.IsId(stage.EmployeeId))
                    employee = await EmployeeScopeLookup.ReadAsync(database, pipeline.TenantId, stage.EmployeeId, pipeline.UserId, token).ConfigureAwait(false);
                stage.EmployeeId = employee?.Id;
                if (employee == null) continue;
                stage.EmployeeName = employee.Name;
                // Without this a stage of a reviewer with a name of its own is stored as General, and its verdict counts for nothing.
                stage.Duty ??= StageEmployeeResolver.DutyOf(employee.Name, employee);
            }
        }

        #endregion
    }
}
