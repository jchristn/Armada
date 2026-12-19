namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The state of a standing order (AG-5.5).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StandingOrderStateEnum
    {
        /// <summary>
        /// Written and not yet in force: nothing wakes for it.
        /// </summary>
        Draft,

        /// <summary>
        /// In force: the wake scheduler wakes the employee on its schedule.
        /// </summary>
        Active,

        /// <summary>
        /// Held by a person, by its owner, or by the Admiral after three Failed or Unreported wakes in a row. Resume starts it again.
        /// </summary>
        Paused,

        /// <summary>
        /// A freeze holds its employee or organization. The scheduler records each due wake as Skipped and makes it Active again when the freeze is released.
        /// </summary>
        Frozen
    }
}
