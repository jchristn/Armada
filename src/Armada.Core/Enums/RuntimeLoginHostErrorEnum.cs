namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a runtime login operation failed on the login's host. The Admiral maps it to an exception type so it never
    /// decides by message text.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginHostErrorEnum
    {
        /// <summary>No error.</summary>
        None,
        /// <summary>The request was invalid on this host (a bad path, mode or source).</summary>
        InvalidRequest,
        /// <summary>The login is in use on this host (a launch or usage check holds its lease).</summary>
        Busy,
        /// <summary>A file or credential the operation needs does not exist on this host.</summary>
        NotFound,
        /// <summary>The operation is not available for this harness or host (for example a credential kept only in an OS store).</summary>
        Unsupported,
        /// <summary>The host could not carry out the operation for another reason.</summary>
        Failed
    }
}
