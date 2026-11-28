namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a captain cannot be bound to a runtime login.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginMismatchReasonEnum
    {
        /// <summary>The login does not exist in the captain's tenant.</summary>
        LoginNotFound,
        /// <summary>The login authenticates a different runtime than the captain runs.</summary>
        Runtime,
        /// <summary>The login lives on a different host (the Admiral or another Harbor) than the captain's launch host.</summary>
        Host
    }
}
