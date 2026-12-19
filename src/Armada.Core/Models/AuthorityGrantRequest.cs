namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Enums;

    /// <summary>
    /// A request to give an employee an authority.
    /// </summary>
    public class AuthorityGrantRequest
    {
        /// <summary>
        /// What it allows.
        /// </summary>
        public AuthorityKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Where it reaches. A kind that needs a place takes the value * for any.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> Scopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Whether the employee may pass it down.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// How many pieces of work it may have running at once. For Dispatch.
        /// </summary>
        public int? ParallelLimit { get; set; } = null;

        /// <summary>
        /// How many employees may stand below the employee. For Hire.
        /// </summary>
        public int? HeadcountLimit { get; set; } = null;

        /// <summary>
        /// How many levels may stand below the employee. For Hire.
        /// </summary>
        public int? DepthLimit { get; set; } = null;

        /// <summary>
        /// How many retunes the employee may make under the item in RetunePeriodHours, or null for no limit. For Retune.
        /// </summary>
        public int? RetuneLimit { get; set; } = null;

        /// <summary>
        /// The period RetuneLimit counts over, in hours. Default 24. For Retune.
        /// </summary>
        public int? RetunePeriodHours { get; set; } = null;

        /// <summary>
        /// Whether every retune under the item must be tried (a trial or a shadow run) before it is adopted. For Retune.
        /// </summary>
        public bool TrialRequired { get; set; } = false;

        /// <summary>
        /// Whether a run that has read text from outside may still use it without asking (AG-8.18). For PostOutward. Off, such a
        /// post is proposed to a person first.
        /// </summary>
        public bool AfterUntrusted { get; set; } = false;

        /// <summary>
        /// Most posts to one channel in an hour, or null for the server's own limit alone (AG-8.18). For PostOutward.
        /// </summary>
        public int? RatePerHour { get; set; } = null;

        /// <summary>
        /// When it ends (UTC), or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
