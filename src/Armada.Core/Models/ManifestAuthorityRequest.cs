namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An authority an employee of a manifest asks for. It is a request: only a person grants it.
    /// </summary>
    public class ManifestAuthorityRequest
    {
        /// <summary>
        /// Kind of authority.
        /// </summary>
        public AuthorityKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// What it reaches. None reaches everything the person who grants it may give.
        /// </summary>
        [CollectionBound(16)]
        public List<AuthorityScope> Scopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Whether the employee may pass it down.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// Most acts under it at once.
        /// </summary>
        public int? ParallelLimit { get; set; } = null;

        /// <summary>
        /// Most employees below it, for Hire.
        /// </summary>
        public int? HeadcountLimit { get; set; } = null;

        /// <summary>
        /// Most levels below it, for Hire.
        /// </summary>
        public int? DepthLimit { get; set; } = null;

        /// <summary>
        /// Most retunes per period in its whole team, for Retune.
        /// </summary>
        public int? RetuneLimit { get; set; } = null;

        /// <summary>
        /// The period RetuneLimit counts over, in hours, for Retune.
        /// </summary>
        public int? RetunePeriodHours { get; set; } = null;

        /// <summary>
        /// Whether every retune must be tried first, for Retune.
        /// </summary>
        public bool TrialRequired { get; set; } = false;

        /// <summary>
        /// Whether a run that has read text from outside may still post without asking, for PostOutward.
        /// </summary>
        public bool AfterUntrusted { get; set; } = false;

        /// <summary>
        /// Most posts to one channel in an hour, for PostOutward.
        /// </summary>
        public int? RatePerHour { get; set; } = null;

        /// <summary>
        /// Why the employee needs it.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
