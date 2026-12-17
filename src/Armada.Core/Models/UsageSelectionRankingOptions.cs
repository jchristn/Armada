namespace Armada.Core.Models
{
    /// <summary>
    /// How <see cref="Armada.Core.Services.UsageSelectionPolicy"/> ranks when a mission, voyage, stage or employee sets
    /// the strategy explicitly (ML-0.9, ML-5.7). With no options the policy ranks exactly as in 1.5.0. Not thread safe.
    /// </summary>
    public sealed class UsageSelectionRankingOptions
    {
        /// <summary>
        /// Whether the strategy was set explicitly. When true, remaining allowance is measured per login by its binding
        /// window (the highest percent used across windows), captains that share a login share its load, unknown usage
        /// ranks after known headroom, and API-key logins rank after subscription logins with known headroom (or by token
        /// spend when a bucket holds only API-key logins). Default false.
        /// </summary>
        public bool ExplicitStrategy { get; set; } = false;

        /// <summary>
        /// Whether the hard usage gates (protected reserve and provider cooldown) block a candidate. False ranks an
        /// explicit strategy in Observe mode without them (ML-0.9: gates apply only in Enforce). Default true.
        /// </summary>
        public bool GatesApply { get; set; } = true;
    }
}
