namespace Armada.Tui.Screens.Kit
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The choices of the captain target selector (<see cref="CaptainTargetSelector"/>): default routing or one of the
    /// four target modes of the dashboard's target picker.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CaptainTargetModeEnum
    {
        /// <summary>No target: default routing, exactly as in 1.5.0 (nothing is sent).</summary>
        Default,

        /// <summary>This captain (<c>Kind=Captain</c>).</summary>
        Captain,

        /// <summary>Any captain on one runtime login (<c>Kind=Login</c>).</summary>
        Login,

        /// <summary>Any captain of one runtime, optionally one model (<c>Kind=Runtime</c>).</summary>
        Runtime,

        /// <summary>The captain of one runtime whose login has the most remaining allowance (<c>Kind=Runtime</c>, <c>MostRemainingAllowance</c>).</summary>
        LowestUsage
    }
}
