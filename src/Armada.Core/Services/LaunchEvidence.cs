namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// What a failed launch proves about the agent. The host that launches agents marks the failure of a launch that provably
    /// started none; a failure without the mark may come from a launch whose agent ran, and a stage that runs once
    /// (<see cref="RecoveryDecisionTable.RunsOnce"/>) is then not started again. Thread safe (stateless).
    /// </summary>
    public static class LaunchEvidence
    {
        private const string _NotStartedKey = "Armada.LaunchEvidence.NotStarted";

        /// <summary>
        /// Record on a launch failure that no agent started.
        /// </summary>
        /// <param name="failure">What the launch threw.</param>
        /// <exception cref="ArgumentNullException">Thrown when failure is null.</exception>
        public static void MarkNotStarted(Exception failure)
        {
            ArgumentNullException.ThrowIfNull(failure);
            failure.Data[_NotStartedKey] = true;
        }

        /// <summary>
        /// Whether a launch failure proves that no agent started.
        /// </summary>
        /// <param name="failure">What the launch threw.</param>
        /// <returns>True when it was marked; false when an agent may have started.</returns>
        /// <exception cref="ArgumentNullException">Thrown when failure is null.</exception>
        public static bool ProvesNotStarted(Exception failure)
        {
            ArgumentNullException.ThrowIfNull(failure);
            return failure.Data[_NotStartedKey] is true;
        }
    }
}
