namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Lock an employee, or some fields of its definition, against retuning. Locking and unlocking are a person's acts.
    /// </summary>
    public class EmployeeLockRequest
    {
        /// <summary>
        /// Fields of the definition to lock, as EmployeeLocks.LockableFields names them. Empty or null locks the whole
        /// definition.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Fields { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
