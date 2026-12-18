namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The skills of an employee (AG-3.8): those attached to it, and those whose reach takes them to it.
    /// </summary>
    public class EmployeeSkills
    {
        /// <summary>
        /// Employee ID.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Skills attached to the employee.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<Skill> Attached { get; set; } = new List<Skill>();

        /// <summary>
        /// Skills that reach it by themselves: for its subtree or for it alone.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<Skill> Reaching { get; set; } = new List<Skill>();
    }
}
