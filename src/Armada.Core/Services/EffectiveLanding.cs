namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// The one answer to how finished work lands: the voyage decides, then the vessel, then the settings, and at last
    /// <see cref="LandingModeEnum.MergeAndPush"/>. Work whose landing is held lands as if the mode were None. Stateless.
    /// </summary>
    public static class EffectiveLanding
    {
        /// <summary>
        /// The configured landing mode, whether or not the landing is held.
        /// </summary>
        /// <param name="voyage">Voyage, or null.</param>
        /// <param name="vessel">Vessel, or null.</param>
        /// <param name="settings">Settings, or null.</param>
        /// <returns>The mode.</returns>
        public static LandingModeEnum Configured(Voyage? voyage, Vessel? vessel, ArmadaSettings? settings)
        {
            return voyage?.LandingMode ?? vessel?.LandingMode ?? settings?.LandingMode ?? LandingModeEnum.MergeAndPush;
        }

        /// <summary>
        /// The landing mode of a mission now.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="voyage">Its voyage, or null.</param>
        /// <param name="vessel">Its vessel, or null.</param>
        /// <param name="settings">Settings, or null.</param>
        /// <returns>The configured mode, or None while the landing is held.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static LandingModeEnum For(Mission mission, Voyage? voyage, Vessel? vessel, ArmadaSettings? settings)
        {
            return IsHeld(mission) ? LandingModeEnum.None : Configured(voyage, vessel, settings);
        }

        /// <summary>
        /// Whether the landing of a mission waits for someone to allow it. A release counts for the run whose work was seen,
        /// so a mission that started again is held again.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>True while it waits.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static bool IsHeld(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (!mission.LandingHeld) return false;
            return !mission.LandingReleasedUtc.HasValue || mission.StartedUtc.HasValue && mission.LandingReleasedUtc.Value < mission.StartedUtc.Value;
        }
    }
}
