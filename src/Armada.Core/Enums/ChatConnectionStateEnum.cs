namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a chat connection is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ChatConnectionStateEnum
    {
        /// <summary>
        /// A person turned it off.
        /// </summary>
        Off,

        /// <summary>
        /// No Admiral holds it yet, or it is being opened.
        /// </summary>
        Connecting,

        /// <summary>
        /// It receives and sends.
        /// </summary>
        Connected,

        /// <summary>
        /// It could not be opened, or it broke. LastError says why, and it is tried again.
        /// </summary>
        Failed
    }
}
