namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// An employee's envelopes (AG-6.1): what is configured, and beside it what the Admiral measured.
    /// </summary>
    public class EmployeeEnvelopeView
    {
        /// <summary>
        /// Employee (emp_ prefix).
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// The envelopes a person or the employee's manager set, most specific first.
        /// </summary>
        [CollectionBound(EmployeeEnvelope.MaxPerEmployee, Reason = "EmployeeEnvelopeService refuses more")]
        public List<EmployeeEnvelope> Configured { get; set; } = new List<EmployeeEnvelope>();

        /// <summary>
        /// What the track record shows, one entry per duty and tier the employee has attempts at. Advice.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One per duty and tier that has evidence")]
        public List<EnvelopeMeasurement> Measured { get; set; } = new List<EnvelopeMeasurement>();
    }
}
