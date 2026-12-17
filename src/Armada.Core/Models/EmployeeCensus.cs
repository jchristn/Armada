namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The employees of every tenant in numbers, with no name or id. Its size depends on the number of distinct groups and
    /// spans and not on the number of employees.
    /// </summary>
    public class EmployeeCensus
    {
        /// <summary>
        /// Employees by status, office, runtime kind and whether they manage anyone. Never null.
        /// </summary>
        [CollectionBound(24, Reason = "Three statuses, two runtime kinds and two flags: the query groups by these alone")]
        public List<EmployeeCensusGroup> Groups
        {
            get => _Groups;
            set => _Groups = value ?? new List<EmployeeCensusGroup>();
        }

        /// <summary>
        /// Managers by their number of direct reports. Never null.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxDirectReports, Reason = "One entry per distinct number of direct reports, which the hire or move that would exceed the limit refuses")]
        public List<ManagerSpan> Spans
        {
            get => _Spans;
            set => _Spans = value ?? new List<ManagerSpan>();
        }

        /// <summary>
        /// Levels below the root in the deepest tree: 0 when nobody has a manager. Retired employees are left out.
        /// </summary>
        public long Depth { get; set; } = 0;

        private List<EmployeeCensusGroup> _Groups = new List<EmployeeCensusGroup>();
        private List<ManagerSpan> _Spans = new List<ManagerSpan>();
    }
}
