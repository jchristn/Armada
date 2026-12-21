namespace Armada.Core.Models
{
    /// <summary>
    /// Kinds of <see cref="RecoveryStateEntry"/>.
    /// </summary>
    public static class RecoveryStateKinds
    {
        /// <summary>Circuit breaker of a model endpoint, keyed by the endpoint's capacity key.</summary>
        public const string EndpointBreaker = "EndpointBreaker";

        /// <summary>Launch backoff of a mission, keyed by mission id.</summary>
        public const string LaunchFailure = "LaunchFailure";

        /// <summary>Start of a transient model outage for a mission, keyed by mission id.</summary>
        public const string TransientOutage = "TransientOutage";

        /// <summary>Completion whose checks are not over, keyed by mission id.</summary>
        public const string Completion = "Completion";

        /// <summary>Remote that git cannot reach, keyed by the host and path of the repository.</summary>
        public const string RemoteOutage = "RemoteOutage";

        /// <summary>Decided finding whose review still has to go on, keyed by finding id.</summary>
        public const string DecidedReview = "DecidedReview";

        /// <summary>Finished work that landing mode None left for a person, keyed by mission id.</summary>
        public const string ParkedWork = "ParkedWork";
    }
}
