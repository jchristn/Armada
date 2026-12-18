namespace Armada.Core.Services.Interfaces
{
    using System;

    /// <summary>
    /// The guard limits that escalations and disputes read: the rows Escalation service time and Re-escalation of the guard
    /// table. The guard settings implement it per tenant and per executive; until then <see cref="DefaultEscalationLimits"/>
    /// holds the defaults.
    /// </summary>
    public interface IEscalationLimits
    {
        /// <summary>
        /// How long an agent manager has before an escalation or a dispute goes one level up. Zero turns the guard off.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="holderEmployeeId">The manager that holds it.</param>
        /// <returns>The service time.</returns>
        TimeSpan ServiceTime(string? tenantId, string holderEmployeeId);

        /// <summary>
        /// How many times the same question may be raised again after an answer before it skips a level: the raise with this
        /// number does. Zero turns the guard off.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="raisedByEmployeeId">The employee that raises it.</param>
        /// <returns>The count.</returns>
        int RaisesBeforeSkip(string? tenantId, string raisedByEmployeeId);
    }
}
