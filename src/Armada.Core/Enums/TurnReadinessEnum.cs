namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Whether a captain can answer what a person is about to send to an employee.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TurnReadinessEnum
    {
        /// <summary>
        /// A captain is free.
        /// </summary>
        Ready,

        /// <summary>
        /// Every captain that may answer is at its limit. A message is answered when one is free.
        /// </summary>
        Busy,

        /// <summary>
        /// The captains that may answer are held for a time, by a quarantine or a vendor's limit.
        /// </summary>
        Paused,

        /// <summary>
        /// The captains that may answer run on a login that is signed out or turned off. Somebody has to act.
        /// </summary>
        SignedOut,

        /// <summary>
        /// No captain may answer this person. Somebody has to act.
        /// </summary>
        NoCaptain
    }
}
