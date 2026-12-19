namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a standing order does about the due instants it missed while the Admiral was stopped or the host slept.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WakeCatchUpEnum
    {
        /// <summary>
        /// Run nothing for the missed instants and wait for the next one.
        /// </summary>
        Skip,

        /// <summary>
        /// Run one wake for all of the missed instants, then go on from now.
        /// </summary>
        RunOnce
    }
}
