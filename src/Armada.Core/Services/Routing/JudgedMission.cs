namespace Armada.Core.Services.Routing
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One mission of work as its attempts and reviews judge it (AG-6.5).
    /// </summary>
    internal sealed class JudgedMission
    {
        /// <summary>The outcome of the first attempt.</summary>
        internal StageOutcome First { get; }

        /// <summary>Whether a check or a review passed judgment on it.</summary>
        internal bool Verified { get; init; } = false;

        /// <summary>Whether the last attempt succeeded.</summary>
        internal bool Succeeded { get; init; } = false;

        /// <summary>Whether the first attempt succeeded and no review sent it back.</summary>
        internal bool FirstPass { get; init; } = false;

        /// <summary>Size band, or null when unknown.</summary>
        internal SizeBandEnum? SizeBand { get; init; } = null;

        /// <summary>When the last attempt ended.</summary>
        internal DateTime EndedUtc { get; init; } = DateTime.UtcNow;

        internal JudgedMission(StageOutcome first)
        {
            First = first ?? throw new ArgumentNullException(nameof(first));
        }
    }
}
