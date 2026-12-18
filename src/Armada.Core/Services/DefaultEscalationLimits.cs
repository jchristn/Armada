namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The confirmed defaults: 30 minutes for an agent manager, and the second raise after an answer skips a level.
    /// </summary>
    public sealed class DefaultEscalationLimits : IEscalationLimits
    {
        /// <inheritdoc />
        public TimeSpan ServiceTime(string? tenantId, string holderEmployeeId)
        {
            return TimeSpan.FromMinutes(30);
        }

        /// <inheritdoc />
        public int RaisesBeforeSkip(string? tenantId, string raisedByEmployeeId)
        {
            return 2;
        }
    }
}
