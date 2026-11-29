namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics.CodeAnalysis;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Whether a mission's parent voyage still lets it run. A settled voyage (Complete, Failed or Cancelled) stops its
    /// missions, except a rescue: recovery keeps a rescue linked to the original's voyage without re-opening it, and the
    /// rescue holds no voyage slot there (UT-03).
    /// </summary>
    public static class MissionVoyageRunnability
    {
        /// <summary>Whether a voyage status is settled.</summary>
        /// <param name="status">Voyage status.</param>
        /// <returns>True for Complete, Failed and Cancelled.</returns>
        public static bool IsSettled(VoyageStatusEnum status)
        {
            return status == VoyageStatusEnum.Complete || status == VoyageStatusEnum.Failed || status == VoyageStatusEnum.Cancelled;
        }

        /// <summary>Whether the voyage stops the mission from running.</summary>
        /// <param name="mission">Mission.</param>
        /// <param name="voyage">The mission's voyage, or null.</param>
        /// <returns>True when the voyage is settled and the mission is not a rescue.</returns>
        /// <exception cref="ArgumentNullException">The mission is null.</exception>
        public static bool StopsMission(Mission mission, [NotNullWhen(true)] Voyage? voyage)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (voyage == null || !IsSettled(voyage.Status)) return false;
            return !mission.IsRescue;
        }
    }
}
