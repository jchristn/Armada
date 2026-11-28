namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What happened to a runtime login, carried on a <c>login.changed</c> event.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginChangeKindEnum
    {
        /// <summary>The login was created.</summary>
        Created,
        /// <summary>The login's configuration was edited.</summary>
        Updated,
        /// <summary>The login's observed status or account details changed.</summary>
        StatusChanged,
        /// <summary>A captain was bound to the login.</summary>
        CaptainBound,
        /// <summary>A captain was unbound from the login.</summary>
        CaptainUnbound,
        /// <summary>The login was deleted.</summary>
        Deleted
    }
}
