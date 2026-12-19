namespace Test.Shared.Infrastructure.Scenarios
{
    using Armada.Core.Enums;

    /// <summary>
    /// Which missions have nothing left to run by themselves.
    /// </summary>
    internal static class MissionEnds
    {
        /// <summary>
        /// Whether a mission ended or waits for a person.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>True when it is at rest.</returns>
        internal static bool IsAtRest(MissionStatusEnum status)
        {
            return status != MissionStatusEnum.Pending && status != MissionStatusEnum.Assigned && status != MissionStatusEnum.InProgress
                && status != MissionStatusEnum.Testing && status != MissionStatusEnum.Verifying;
        }
    }
}
