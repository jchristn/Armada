namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What an operation does with an idempotency key.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum IdempotencyModeEnum
    {
        /// <summary>It takes a key and stores its answer for a repeat.</summary>
        StoresAnswer,

        /// <summary>It takes a key. An answer that carries a credential is not stored: a repeat gets the id alone.</summary>
        CredentialAnswer,

        /// <summary>It takes no key, for the reason the declaration gives.</summary>
        None
    }
}
