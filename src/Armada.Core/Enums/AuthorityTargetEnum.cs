namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the employee that an act changes stands, seen from the caller.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityTargetEnum
    {
        /// <summary>The act changes no employee.</summary>
        None,

        /// <summary>Below the caller, or a new direct report of it.</summary>
        Below,

        /// <summary>The caller itself, or an employee above it.</summary>
        OwnDefinition,

        /// <summary>Anywhere else.</summary>
        Outside
    }
}
