namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Which standing order a trigger wakes (AG-5.7): the order it names, or, for a trigger aimed at an employee, the
    /// employee's own order that a wake turn follows. Stateless.
    /// </summary>
    public static class WakeTarget
    {
        #region Public-Methods

        /// <summary>
        /// Find the order to wake. An employee with several orders in force is woken through its oldest interval order, since a
        /// wake also brings that order back to its shortest interval, and else through its oldest order.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="standingOrderId">The order a trigger names, or null for the employee.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order, or null when the named order is gone or the employee has no order in force.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or employeeId is null.</exception>
        public static async Task<StandingOrder?> FindAsync(DatabaseDriver database, string tenantId, string? standingOrderId, string employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(employeeId);
            if (!String.IsNullOrEmpty(standingOrderId))
            {
                StandingOrder? named = await database.StandingOrders.ReadAsync(standingOrderId, token).ConfigureAwait(false);
                return named != null && String.Equals(named.TenantId, tenantId, StringComparison.Ordinal) ? named : null;
            }

            StandingOrderCriteria criteria = new StandingOrderCriteria { EmployeeId = employeeId, Action = StandingOrderActionEnum.Wake };
            EnumerationResult<StandingOrder> orders = await database.StandingOrders.EnumeratePageAsync(new EnumerationQuery { MaxResults = 100, Order = EnumerationOrderEnum.CreatedAscending },
                ScopedEnumerationFilter.ForTenant(tenantId), criteria, token).ConfigureAwait(false);
            return orders.Objects.Where(o => o.State == StandingOrderStateEnum.Active || o.State == StandingOrderStateEnum.Frozen)
                .OrderBy(o => o.Definition.Schedule == StandingOrderScheduleEnum.Interval ? 0 : 1).FirstOrDefault();
        }

        #endregion
    }
}
