namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// What a captain launch needs routed: the captain, whose launch it is (tenant and user, for Harbor ownership), the
    /// vessel it works on (preferred Harbor and required capabilities), and the Harbor its dock is pinned to, if any.
    /// Used by <see cref="CaptainLaunchRouter"/> for missions and for every interactive launch (chat, conversation turns,
    /// planning, refinement, vessel context).
    /// </summary>
    public class CaptainLaunchContext
    {
        #region Public-Members

        /// <summary>
        /// Captain to launch.
        /// </summary>
        public Captain Captain
        {
            get => _Captain;
            set => _Captain = value ?? throw new ArgumentNullException(nameof(Captain));
        }

        /// <summary>
        /// Tenant the launch belongs to (Harbors are chosen within it), or null.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Lineage the launch belongs to, or null. A job that a person started directly names what to open one for instead.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// What a lineage for this job is opened for when it has none: a planning session, an objective, a probe run or a
        /// vessel's context. The open lineage of the same thing is reused.
        /// </summary>
        public LineageRootKindEnum LineageRootKind { get; set; } = LineageRootKindEnum.Person;

        /// <summary>
        /// Id of the thing the lineage is opened for, or null to open none.
        /// </summary>
        public string? LineageRootReference { get; set; } = null;

        /// <summary>
        /// User the launch belongs to. With requireHarborForLaunch only that user's Harbors are eligible.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Vessel the launch works on, or null (its preferred Harbor and required capabilities apply).
        /// </summary>
        public Vessel? Vessel { get; set; } = null;

        /// <summary>
        /// Harbor the launch's dock is pinned to, or null. A pinned launch goes to that Harbor or nowhere else.
        /// </summary>
        public string? PinnedHarborId { get; set; } = null;

        /// <summary>
        /// Harbors routing must not choose (already asked, and unable to serve the launch).
        /// </summary>
        public List<string> ExcludedHarborIds { get; set; } = new List<string>();

        /// <summary>
        /// Whether a launch routed to a Harbor may run in a Harbor-owned scratch directory when its working directory is
        /// empty or does not exist on the Harbor host. Default true (interactive launches); a launch that needs its
        /// repository checkout (vessel context) sets false so a missing directory fails instead.
        /// </summary>
        public bool AllowScratchWorkingDirectory { get; set; } = true;

        /// <summary>
        /// What the launch is for. Sent to a Harbor that runs it, for its job list and logs.
        /// </summary>
        public HarborJobKindEnum Kind { get; set; } = HarborJobKindEnum.Other;

        /// <summary>
        /// The mission the launch runs, for a mission. Sent to a Harbor that runs it.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// What the launch is about (for a conversation turn, the conversation and the question), sent to a Harbor that runs it
        /// for its Running now list; null for none.
        /// </summary>
        public HarborLaunchDisplay? Display { get; set; } = null;

        /// <summary>
        /// Short name of the launch for logs and messages (for example "chat", "planning").
        /// </summary>
        public string Purpose
        {
            get => _Purpose;
            set => _Purpose = String.IsNullOrWhiteSpace(value) ? "launch" : value;
        }

        #endregion

        #region Private-Members

        private Captain _Captain = new Captain();
        private string _Purpose = "launch";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CaptainLaunchContext()
        {
        }

        /// <summary>
        /// Instantiate for a captain.
        /// </summary>
        /// <param name="captain">Captain to launch.</param>
        /// <param name="purpose">Short name of the launch for logs and messages.</param>
        public CaptainLaunchContext(Captain captain, string purpose)
        {
            Captain = captain;
            Purpose = purpose;
        }

        #endregion
    }
}
