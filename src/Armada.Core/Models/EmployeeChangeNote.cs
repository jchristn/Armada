namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a caller says about a change to an employee's definition. The server derives who made the change and how.
    /// </summary>
    public class EmployeeChangeNote
    {
        /// <summary>
        /// Why the definition changes.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Ids of the records that support the change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Evidence { get; set; } = null;

        /// <summary>
        /// Set by an organization manifest apply, so that the revision it writes has the origin Manifest. Never read from a request.
        /// </summary>
        internal bool FromManifest { get; set; } = false;
    }
}
