namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What made a command run.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum CommandActorEnum
    {
        /// <summary>A person.</summary>
        Person,

        /// <summary>An employee.</summary>
        Employee,

        /// <summary>The Admiral by itself, for example on a schedule.</summary>
        System
    }
}
