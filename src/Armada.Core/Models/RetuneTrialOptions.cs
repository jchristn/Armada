namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How a retune is tried before it is adopted: a trial on a share of real missions, or a shadow run that replays past ones.
    /// </summary>
    public class RetuneTrialOptions
    {
        /// <summary>
        /// Trial or Shadow.
        /// </summary>
        public RetuneTrialKindEnum Kind { get; set; } = RetuneTrialKindEnum.Trial;

        /// <summary>
        /// Trial: share of the employee's missions that run under the new revision, 1 to 100. Default 20.
        /// </summary>
        public int? SharePercent { get; set; } = null;

        /// <summary>
        /// Trial: finished missions under the new revision that end the trial, 1 to 200. Default 10.
        /// </summary>
        public int? WindowMissions { get; set; } = null;

        /// <summary>
        /// Trial: hours after which the trial ends whatever it counted, 1 to 720. Default 168.
        /// </summary>
        public int? MaxHours { get; set; } = null;

        /// <summary>
        /// Shadow: how many of the employee's latest finished missions to replay when MissionIds is empty. Default 10, at most
        /// the ShadowReplays guard (20).
        /// </summary>
        public int? ReplayCount { get; set; } = null;

        /// <summary>
        /// Shadow: the past missions of the employee to replay.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? MissionIds { get; set; } = null;

        /// <summary>
        /// Shadow: a battery pack to replay instead of past missions. A person must have approved it as an evaluation set, and
        /// the employee must not have written it.
        /// </summary>
        public string? PackId { get; set; } = null;
    }
}
