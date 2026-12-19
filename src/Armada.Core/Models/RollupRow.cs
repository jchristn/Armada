namespace Armada.Core.Models
{
    /// <summary>
    /// One number of one day: a measure, the key it is kept by and its amount.
    /// </summary>
    internal sealed class RollupRow
    {
        /// <summary>Executive at the root of the chain, "direct" for work that concerns no employee.</summary>
        public string ExecutiveId { get; set; } = "";

        /// <summary>Employee, "direct" when there is none.</summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>Duty, or empty.</summary>
        public string Duty { get; set; } = "";

        /// <summary>Captain, or empty.</summary>
        public string CaptainId { get; set; } = "";

        /// <summary>Runtime login, or empty.</summary>
        public string LoginId { get; set; } = "";

        /// <summary>Vessel, or empty.</summary>
        public string VesselId { get; set; } = "";

        /// <summary>Revision of the employee's definition, or empty.</summary>
        public string RevisionId { get; set; } = "";

        /// <summary>Measure.</summary>
        public string Measure { get; set; } = "";

        /// <summary>Part of the measure, such as an outcome, or empty.</summary>
        public string Breakdown { get; set; } = "";

        /// <summary>Amount.</summary>
        public long Amount { get; set; } = 0;

        /// <summary>True when the amount was estimated.</summary>
        public bool Estimated { get; set; } = false;

        /// <summary>Managers from the root to the employee itself on that day, as "/emp_root/emp_self/".</summary>
        public string ManagerChain { get; set; } = "";

        // Names the row within its day.
        internal string Key => string.Join("\n", Measure, Breakdown, ExecutiveId, EmployeeId, Duty, CaptainId, LoginId, VesselId, RevisionId, Estimated ? "1" : "0");
    }
}
