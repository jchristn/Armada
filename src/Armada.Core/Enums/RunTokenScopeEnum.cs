namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a run token belongs to.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RunTokenScopeEnum
    {
        /// <summary>One turn of an employee.</summary>
        Turn,

        /// <summary>One mission, while the captain it was minted for runs it.</summary>
        Mission
    }
}
