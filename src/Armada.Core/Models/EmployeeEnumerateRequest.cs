namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters for a list of employees. Status is an employee status.
    /// </summary>
    public class EmployeeEnumerateRequest : EnumerationQuery
    {
        #region Public-Members

        /// <summary>
        /// Only the direct reports of this employee.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// Only employees with this duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Whether retired employees are left out.
        /// </summary>
        public bool ExcludeRetired { get; set; } = false;

        /// <summary>
        /// Only shared (true) or only unshared (false) employees.
        /// </summary>
        public bool? Shared { get; set; } = null;

        /// <summary>
        /// Only employees with (true) or without (false) an office.
        /// </summary>
        public bool? HasOffice { get; set; } = null;

        /// <summary>
        /// Only built-in (true) or only other (false) employees.
        /// </summary>
        public bool? IsBuiltIn { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Apply the query string over the body.
        /// </summary>
        /// <param name="queryGetter">Reads a query string value, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is not valid.</exception>
        public void ApplyEmployeeQuerystring(Func<string, string?> queryGetter)
        {
            if (queryGetter == null) throw new ArgumentNullException(nameof(queryGetter));
            ApplyQuerystringOverrides(queryGetter);
            string? value = queryGetter("parentEmployeeId");
            if (!String.IsNullOrEmpty(value)) ParentEmployeeId = value;
            value = queryGetter("duty");
            if (!String.IsNullOrEmpty(value)) Duty = ParseDuty(value);
            ExcludeRetired = Flag(queryGetter, "excludeRetired") ?? ExcludeRetired;
            Shared = Flag(queryGetter, "shared") ?? Shared;
            HasOffice = Flag(queryGetter, "hasOffice") ?? HasOffice;
            IsBuiltIn = Flag(queryGetter, "isBuiltIn") ?? IsBuiltIn;
        }

        /// <summary>
        /// The filters, as the database takes them.
        /// </summary>
        /// <returns>The criteria.</returns>
        /// <exception cref="ArgumentException">Thrown when Status is no employee status.</exception>
        public EmployeeCriteria ToCriteria()
        {
            EmployeeStatusEnum? status = null;
            if (!String.IsNullOrWhiteSpace(Status))
                status = EnumNames.TryParse(Status.Trim(), true, out EmployeeStatusEnum parsed) ? parsed
                    : throw new ArgumentException("status must be one of " + String.Join(", ", Enum.GetNames<EmployeeStatusEnum>()) + ".");
            return new EmployeeCriteria
            {
                ParentEmployeeId = String.IsNullOrEmpty(ParentEmployeeId) ? null : ParentEmployeeId,
                Duty = Duty,
                Status = status,
                ExcludeRetired = ExcludeRetired,
                Shared = Shared,
                HasOffice = HasOffice,
                IsBuiltIn = IsBuiltIn
            };
        }

        /// <summary>
        /// Read a duty by name.
        /// </summary>
        /// <param name="value">Name, in any case.</param>
        /// <returns>The duty.</returns>
        /// <exception cref="ArgumentException">Thrown when there is no such duty.</exception>
        public static DutyEnum ParseDuty(string value)
        {
            return EnumNames.TryParse(value, true, out DutyEnum duty) ? duty
                : throw new ArgumentException("duty must be one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".");
        }

        #endregion

        #region Private-Methods

        private static bool? Flag(Func<string, string?> queryGetter, string name)
        {
            string? value = queryGetter(name);
            if (String.IsNullOrEmpty(value)) return null;
            return Boolean.TryParse(value, out bool flag) ? flag : throw new ArgumentException(name + " must be true or false.");
        }

        #endregion
    }
}
