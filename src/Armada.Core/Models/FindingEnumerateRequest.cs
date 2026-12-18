namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of the finding list. The inherited Status filters by state; VoyageId, MissionId and VesselId apply.
    /// </summary>
    public class FindingEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// What the finding is about.
        /// </summary>
        public FindingSubjectKindEnum? SubjectKind { get; set; } = null;

        /// <summary>
        /// Blocking or NonBlocking.
        /// </summary>
        public HandoffFindingSeverityEnum? Severity { get; set; } = null;

        /// <summary>
        /// How it was answered.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// Employee that raised it or must answer it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage it belongs to.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Leave out the closed findings.
        /// </summary>
        public bool UnsettledOnly { get; set; } = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the filters from a query string. They override the body.
        /// </summary>
        /// <param name="queryGetter">Reads one query string value.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is not one of its enum.</exception>
        public void ApplyFilterQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("subjectKind");
            if (!String.IsNullOrEmpty(value)) SubjectKind = Parse<FindingSubjectKindEnum>("subjectKind", value);
            value = queryGetter("severity");
            if (!String.IsNullOrEmpty(value)) Severity = Parse<HandoffFindingSeverityEnum>("severity", value);
            value = queryGetter("disposition");
            if (!String.IsNullOrEmpty(value)) Disposition = Parse<FindingDispositionEnum>("disposition", value);
            value = queryGetter("employeeId");
            if (!String.IsNullOrEmpty(value)) EmployeeId = value;
            value = queryGetter("lineageId");
            if (!String.IsNullOrEmpty(value)) LineageId = value;
            value = queryGetter("unsettledOnly");
            if (!String.IsNullOrEmpty(value)) UnsettledOnly = Boolean.TryParse(value, out bool only) ? only : throw new ArgumentException("unsettledOnly must be true or false.");
        }

        /// <summary>
        /// The filters.
        /// </summary>
        /// <returns>Criteria.</returns>
        /// <exception cref="ArgumentException">Thrown when Status is no state.</exception>
        public FindingCriteria ToCriteria()
        {
            return new FindingCriteria
            {
                State = String.IsNullOrWhiteSpace(Status) ? null : Parse<FindingStateEnum>("status", Status),
                UnsettledOnly = UnsettledOnly,
                SubjectKind = SubjectKind,
                Severity = Severity,
                Disposition = Disposition,
                EmployeeId = Trimmed(EmployeeId),
                LineageId = Trimmed(LineageId),
                VoyageId = Trimmed(VoyageId),
                MissionId = Trimmed(MissionId),
                VesselId = Trimmed(VesselId)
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
