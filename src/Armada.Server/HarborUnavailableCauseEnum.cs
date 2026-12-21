namespace Armada.Server
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why no Harbor could take an interactive launch.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborUnavailableCauseEnum
    {
        /// <summary>
        /// Routing itself failed, or Harbor delegation is not wired; the decision's reason says more.
        /// </summary>
        Unknown,

        /// <summary>
        /// The launching user has no Harbor paired.
        /// </summary>
        NotPaired,

        /// <summary>
        /// The Harbor the launch must run on is not registered to the launching user.
        /// </summary>
        NeededHarborNotPaired,

        /// <summary>
        /// A Harbor that could run the launch is paired but not connected.
        /// </summary>
        Disconnected,

        /// <summary>
        /// Harbors are paired, but every one that matters is disabled, reserved, or lacks what the launch needs.
        /// </summary>
        Ineligible,

        /// <summary>
        /// Every connected Harbor that could run the launch is at its job limit.
        /// </summary>
        AtCapacity
    }
}
