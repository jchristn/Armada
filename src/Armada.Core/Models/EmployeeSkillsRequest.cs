namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The skills to attach to an employee, by ID or name. It replaces the attached list.
    /// </summary>
    public class EmployeeSkillsRequest
    {
        /// <summary>
        /// Skill IDs (skl_ prefix) or names.
        /// </summary>
        [CollectionBound(EmployeeSkillsRequest.MaxSkills)]
        public List<string> Skills { get; set; } = new List<string>();

        /// <summary>
        /// The most skills attached to one employee.
        /// </summary>
        public const int MaxSkills = 64;
    }
}
