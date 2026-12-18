namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The two kinds of human act the attention measure adds up.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AttentionClassEnum
    {
        /// <summary>Answered an item that waited for a person.</summary>
        Answer,

        /// <summary>Stepped into work that was open.</summary>
        Intervention
    }
}
