namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The locks on an employee.
    /// </summary>
    public class EmployeeLocks
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// The locks. A lock on the field * holds the whole definition.
        /// </summary>
        [CollectionBound(64, Reason = "One per lockable field and one for the whole employee")]
        public List<EmployeeLock> Locks { get; set; } = new List<EmployeeLock>();

        /// <summary>
        /// The fields a lock may name.
        /// </summary>
        [CollectionBound(64, Reason = "One per field of a definition")]
        public List<string> LockableFields { get; set; } = new List<string>();
    }
}
