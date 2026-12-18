namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Whose work something is at the moment it happens: the employee, its revision and the root of its tree. Written once and
    /// never recomputed, so a later move or retune does not rewrite history.
    /// </summary>
    public static class EmployeeAttribution
    {
        #region Public-Methods

        /// <summary>
        /// The attribution of work an employee does now.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="employee">The employee, or null when nobody's.</param>
        /// <param name="triggerKind">What started the work.</param>
        /// <param name="lineageId">Lineage, when known.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The attribution.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<WorkAttribution> OfAsync(DatabaseDriver database, Employee? employee, WorkTriggerKindEnum triggerKind, string? lineageId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            WorkAttribution attribution = new WorkAttribution { TriggerKind = triggerKind, LineageId = lineageId };
            if (employee == null) return attribution;
            attribution.EmployeeId = employee.Id;
            attribution.RevisionId = employee.CurrentRevisionId;
            Employee? root = await new OrganizationTreeService(database).ReadRootAsync(employee.TenantId ?? Constants.DefaultTenantId, employee.Id, token).ConfigureAwait(false);
            attribution.ExecutiveId = root?.Id ?? employee.Id;
            return attribution;
        }

        /// <summary>
        /// What started the work of a lineage, from its root.
        /// </summary>
        /// <param name="root">Root kind, or null when the lineage is not known.</param>
        /// <returns>The kind.</returns>
        public static WorkTriggerKindEnum TriggerOf(LineageRootKindEnum? root)
        {
            switch (root)
            {
                case LineageRootKindEnum.Schedule: return WorkTriggerKindEnum.StandingOrder;
                case LineageRootKindEnum.Trigger: return WorkTriggerKindEnum.Event;
                case LineageRootKindEnum.Peer: return WorkTriggerKindEnum.RemoteTask;
                default: return WorkTriggerKindEnum.Person;
            }
        }

        #endregion
    }
}
