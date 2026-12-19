namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Measures of an employee before and after a revision of its definition.
    /// </summary>
    public class RevisionEffect
    {
        /// <summary>Employee.</summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>Its name.</summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>The revision.</summary>
        public int Number { get; set; } = 0;

        /// <summary>Its id.</summary>
        public string RevisionId { get; set; } = "";

        /// <summary>Who made it.</summary>
        public EmployeeRevisionOriginEnum Origin { get; set; } = EmployeeRevisionOriginEnum.Person;

        /// <summary>When it was made.</summary>
        public DateTime AppliedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>The revision before it that did work. Null for the first.</summary>
        public int? PreviousNumber { get; set; } = null;

        /// <summary>Its id.</summary>
        public string? PreviousRevisionId { get; set; } = null;

        /// <summary>Time zone of the days.</summary>
        public string TimeZone { get; set; } = "UTC";

        /// <summary>The measures, each with its interval and sample size on both sides.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<InsightComparison> Measures { get; set; } = new List<InsightComparison>();

        /// <summary>Trials of the revision.</summary>
        [CollectionBound(CollectionLimits.MaxPageSize)]
        public List<RetuneTrial> Trials { get; set; } = new List<RetuneTrial>();

        /// <summary>What it comes to, in a sentence.</summary>
        public string Summary { get; set; } = "";
    }
}
