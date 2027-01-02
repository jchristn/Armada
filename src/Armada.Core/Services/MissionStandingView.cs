namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What <see cref="MissionStandingRules"/> may use beside the mission itself: the neighbors the caller may read, and what
    /// the caller may do. The defaults are those of a client that sees one mission and leaves the refusal to the server.
    /// </summary>
    public sealed class MissionStandingView
    {
        /// <summary>
        /// Missions of the same voyage that the caller may read. One that the caller may not read must be left out.
        /// </summary>
        public IReadOnlyList<Mission> Stages { get; init; } = new List<Mission>();

        /// <summary>Whether the caller may restart a mission.</summary>
        public bool CanRestart { get; init; } = true;

        /// <summary>Whether the caller may land the work of a mission.</summary>
        public bool CanRetryLanding { get; init; } = true;

        /// <summary>Whether the caller may approve or deny a review.</summary>
        public bool CanReview { get; init; } = true;

        /// <summary>Whether the caller may read the mission that this one depends on.</summary>
        public bool CanReadDependency { get; init; } = true;
    }
}
