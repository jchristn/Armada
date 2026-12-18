namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What was settled when work was dispatched: who asked for it, which captains may do it and whether it may land. The
    /// default is work of a person, without a limit and free to land.
    /// </summary>
    public sealed class DispatchTerms
    {
        /// <summary>
        /// Employee that asked for the work, or null.
        /// </summary>
        public string? RequestedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Set of allowed captains, or null for no limit.
        /// </summary>
        public string? AllowedCaptainSetId { get; set; } = null;

        /// <summary>
        /// Whether finished work waits for someone to allow its landing.
        /// </summary>
        public bool LandingHeld { get; set; } = false;

        /// <summary>
        /// Write the terms on a voyage that is about to be stored.
        /// </summary>
        /// <param name="voyage">Voyage.</param>
        /// <exception cref="ArgumentNullException">voyage is null.</exception>
        public void ApplyTo(Voyage voyage)
        {
            ArgumentNullException.ThrowIfNull(voyage);
            voyage.RequestedByEmployeeId = RequestedByEmployeeId;
            voyage.AllowedCaptainSetId = AllowedCaptainSetId;
            voyage.LandingHeld = LandingHeld;
        }

        /// <summary>
        /// Write the terms on a mission that is about to be stored.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public void ApplyTo(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            mission.RequestedByEmployeeId = RequestedByEmployeeId;
            mission.AllowedCaptainSetId = AllowedCaptainSetId;
            mission.LandingHeld = LandingHeld;
            mission.LandingReleasedUtc = null;
            mission.LandingReleasedBy = null;
            mission.LandingProposedUtc = null;
        }

        /// <summary>
        /// The terms of a mission, for work that derives from it. A release is not part of them.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>The terms.</returns>
        /// <exception cref="ArgumentNullException">mission is null.</exception>
        public static DispatchTerms Of(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return new DispatchTerms { RequestedByEmployeeId = mission.RequestedByEmployeeId, AllowedCaptainSetId = mission.AllowedCaptainSetId, LandingHeld = mission.LandingHeld };
        }
    }
}
