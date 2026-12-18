namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Paging and filters of the agent audit.
    /// </summary>
    public class AgentActQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Acts of this employee (emp_).
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Acts done for this person (usr_).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Acts of this turn (trn_).
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Acts of this mission's runs (msn_).
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Acts of this lineage (lin_).
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Calls of this tool.
        /// </summary>
        public string? Tool { get; set; } = null;

        /// <summary>
        /// Calls with this decision.
        /// </summary>
        public AgentActDecisionEnum? Decision { get; set; } = null;

        /// <summary>
        /// Calls that ended this way.
        /// </summary>
        public AgentActResultEnum? Result { get; set; } = null;

        /// <summary>
        /// Whether calls that only read are included. Default false.
        /// </summary>
        public bool IncludeReads { get; set; } = false;

        /// <summary>
        /// Calls that arrived after this time (UTC).
        /// </summary>
        public DateTime? CreatedAfter { get; set; } = null;

        /// <summary>
        /// Calls that arrived before this time (UTC).
        /// </summary>
        public DateTime? CreatedBefore { get; set; } = null;

        /// <summary>
        /// Order by arrival. Default newest first.
        /// </summary>
        public EnumerationOrderEnum Order { get; set; } = EnumerationOrderEnum.CreatedDescending;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take the filters and the paging of a query string over those set.
        /// </summary>
        /// <param name="queryGetter">Reads a query parameter, or null when it is not there.</param>
        /// <exception cref="ArgumentNullException"><paramref name="queryGetter"/> is null.</exception>
        /// <exception cref="ArgumentException">A value is not one the parameter takes.</exception>
        public void ApplyQuerystring(Func<string, string?> queryGetter)
        {
            ArgumentNullException.ThrowIfNull(queryGetter);
            ApplyPagingQuerystring(queryGetter);
            EmployeeId = Text(queryGetter, "employeeId") ?? EmployeeId;
            UserId = Text(queryGetter, "userId") ?? UserId;
            TurnId = Text(queryGetter, "turnId") ?? TurnId;
            MissionId = Text(queryGetter, "missionId") ?? MissionId;
            LineageId = Text(queryGetter, "lineageId") ?? LineageId;
            Tool = Text(queryGetter, "tool") ?? Tool;
            Decision = Value<AgentActDecisionEnum>(queryGetter, "decision") ?? Decision;
            Result = Value<AgentActResultEnum>(queryGetter, "result") ?? Result;
            Order = Value<EnumerationOrderEnum>(queryGetter, "order") ?? Order;
            CreatedAfter = Time(queryGetter, "createdAfter") ?? CreatedAfter;
            CreatedBefore = Time(queryGetter, "createdBefore") ?? CreatedBefore;
            string? reads = Text(queryGetter, "includeReads");
            if (reads != null) IncludeReads = Boolean.TryParse(reads, out bool include) ? include : throw new ArgumentException("includeReads must be true or false.");
        }

        #endregion

        #region Private-Methods

        private static string? Text(Func<string, string?> queryGetter, string name)
        {
            string? value = queryGetter(name);
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static T? Value<T>(Func<string, string?> queryGetter, string name) where T : struct, Enum
        {
            string? value = Text(queryGetter, name);
            if (value == null) return null;
            return EnumNames.TryParse(value, true, out T parsed) ? parsed : throw new ArgumentException(name + " must be one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
        }

        private static DateTime? Time(Func<string, string?> queryGetter, string name)
        {
            string? value = Text(queryGetter, name);
            if (value == null) return null;
            return DateTime.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out DateTime parsed)
                ? parsed : throw new ArgumentException(name + " must be a date and time.");
        }

        #endregion
    }
}
