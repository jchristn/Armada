namespace Armada.Harbor
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// State of Harbor's link to the Admiral, as the window, tray, and menus show it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum HarborLinkStateEnum
    {
        /// <summary>
        /// Not connecting: never started, or disconnected by the operator.
        /// </summary>
        Idle,

        /// <summary>
        /// Dialing the Admiral or waiting for the handshake.
        /// </summary>
        Connecting,

        /// <summary>
        /// Linked and accepting work.
        /// </summary>
        Connected,

        /// <summary>
        /// The link closed; the loop retries on its own.
        /// </summary>
        Disconnected,

        /// <summary>
        /// The link could not be made (the Admiral is unreachable); the loop retries on its own.
        /// </summary>
        Error,

        /// <summary>
        /// The Admiral refused this Harbor, or this Harbor refused the Admiral. Someone has to change something; the loop
        /// retries with growing waits.
        /// </summary>
        Refused
    }
}
