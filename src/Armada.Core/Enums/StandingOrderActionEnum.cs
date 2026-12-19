namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a standing order does when it is due.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum StandingOrderActionEnum
    {
        /// <summary>
        /// A wake turn: the employee reads its order and what changed, decides, and reports an outcome.
        /// </summary>
        Wake,

        /// <summary>
        /// A fixed dispatch of one pipeline on one vessel, for work that needs no judgement. No model decides whether to run it.
        /// </summary>
        Dispatch
    }
}
