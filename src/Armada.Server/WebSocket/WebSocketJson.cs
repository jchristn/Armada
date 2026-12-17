namespace Armada.Server.WebSocket
{
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;

    /// <summary>
    /// The JSON of the dashboard socket: camelCase names, enums as strings. A route that serves a command writes its reply
    /// with the same options, so a command's data reads like an event's.
    /// </summary>
    internal static class WebSocketJson
    {
        #region Internal-Members

        /// <summary>
        /// Serializer options of every frame.
        /// </summary>
        internal static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Whether the current request serves a command, so its reply is written with <see cref="Options"/>.
        /// </summary>
        internal static bool ServesCommand
        {
            get { return _ServesCommand.Value; }
            set { _ServesCommand.Value = value; }
        }

        /// <summary>
        /// Name of the surface the caller of the current route used: a WebSocket command runs through its REST route.
        /// </summary>
        internal static string CallerSurface
        {
            get { return ServesCommand ? "WebSocket" : "REST"; }
        }

        #endregion

        #region Private-Members

        private static readonly AsyncLocal<bool> _ServesCommand = new AsyncLocal<bool>();

        #endregion
    }
}
