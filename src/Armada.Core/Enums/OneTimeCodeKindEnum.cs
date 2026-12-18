namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a one-time code can be exchanged for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum OneTimeCodeKindEnum
    {
        /// <summary>
        /// A session of its user, who has no password yet.
        /// </summary>
        SignIn,

        /// <summary>
        /// A personal token or a Harbor credential, for a machine nobody signs in to by hand.
        /// </summary>
        Enrollment
    }
}
