namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Limits a plan grants a tenant. A null limit is unlimited.
    /// </summary>
    public class PlanEntitlements
    {
        /// <summary>
        /// Maximum users, or null for unlimited.
        /// </summary>
        public int? MaxUsers { get; set; } = null;

        /// <summary>
        /// Maximum captains, or null for unlimited.
        /// </summary>
        public int? MaxCaptains { get; set; } = null;

        /// <summary>
        /// Maximum Harbors, or null for unlimited.
        /// </summary>
        public int? MaxHarbors { get; set; } = null;

        /// <summary>
        /// Maximum vessels, or null for unlimited.
        /// </summary>
        public int? MaxVessels { get; set; } = null;

        /// <summary>
        /// Maximum concurrent missions, or null for unlimited.
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Retention in days, or null for the Admiral's setting.
        /// </summary>
        public int? RetentionDays { get; set; } = null;

        /// <summary>
        /// Copy these limits.
        /// </summary>
        /// <returns>A new instance.</returns>
        public PlanEntitlements Clone()
        {
            return new PlanEntitlements
            {
                MaxUsers = MaxUsers,
                MaxCaptains = MaxCaptains,
                MaxHarbors = MaxHarbors,
                MaxVessels = MaxVessels,
                MaxConcurrentMissions = MaxConcurrentMissions,
                RetentionDays = RetentionDays
            };
        }
    }
}
