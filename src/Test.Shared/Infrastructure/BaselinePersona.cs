namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a 1.x Admiral answers for a persona, as far as the upgrade test reads it.
    /// </summary>
    public sealed class BaselinePersona
    {
        /// <summary>Name.</summary>
        public string Name { get; set; } = "";

        /// <summary>Default captain.</summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>Availability policy.</summary>
        public EmployeePriorityAvailabilityEnum PriorityAvailability { get; set; } = EmployeePriorityAvailabilityEnum.FallThrough;

        /// <summary>Exhaustion policy.</summary>
        public EmployeePriorityExhaustionEnum PriorityExhaustion { get; set; } = EmployeePriorityExhaustionEnum.Wait;

        /// <summary>Priorities in order.</summary>
        public List<EmployeeCaptainPriority> CaptainPriorities { get; set; } = new List<EmployeeCaptainPriority>();
    }
}
