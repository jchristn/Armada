namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of the task list. <see cref="EnumerationQuery.Status"/> is the task's state.
    /// </summary>
    public class AgentTaskEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Tasks of this kind: Objective, Voyage, Mission or Question.
        /// </summary>
        public AgentTaskKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Tasks this employee was given or gave (emp_).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Tasks of this lineage (lin_).
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Tasks about this objective (obj_).
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when kind is not a kind.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("kind");
            if (!String.IsNullOrEmpty(value)) Kind = Parse<AgentTaskKindEnum>("kind", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(value)) LineageId = value;
            value = queryGetter("objectiveId");
            if (!String.IsNullOrEmpty(value)) ObjectiveId = value;
        }

        /// <summary>
        /// The filters as criteria.
        /// </summary>
        /// <returns>Criteria.</returns>
        /// <exception cref="ArgumentException">Thrown when status is not a state.</exception>
        public AgentTaskCriteria ToCriteria()
        {
            return new AgentTaskCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<AgentTaskStateEnum>("status", Status),
                Kind = Kind,
                EmployeeId = Trimmed(EmployeeId),
                LineageId = Trimmed(LineageId),
                VoyageId = Trimmed(VoyageId),
                MissionId = Trimmed(MissionId),
                ObjectiveId = Trimmed(ObjectiveId)
            };
        }

        #endregion

        #region Private-Methods

        private static string? Trimmed(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static T Parse<T>(string name, string value) where T : struct, Enum
        {
            return EnumNames.TryParse(value.Trim(), true, out T parsed) ? parsed
                : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        #endregion
    }
}
