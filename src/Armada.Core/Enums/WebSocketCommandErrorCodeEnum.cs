namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Machine-readable reason carried in the <c>code</c> field of a WebSocket <c>command.error</c> reply. Branch on
    /// this, not on the English <c>error</c> text. A refusal by the route a command maps to carries the category of the REST
    /// reply; <c>InvalidArgument</c>, <c>Unavailable</c> and <c>UnknownAction</c> are the command channel's own.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WebSocketCommandErrorCodeEnum
    {
        /// <summary>
        /// The action is not a command the handler accepts.
        /// </summary>
        UnknownAction,

        /// <summary>
        /// The action was removed. The reply's data names the replacement.
        /// </summary>
        Removed,

        /// <summary>
        /// The entity the command names does not exist.
        /// </summary>
        NotFound,

        /// <summary>
        /// The message does not fill the command's route: a required field is missing or a value is invalid.
        /// </summary>
        InvalidArgument,

        /// <summary>
        /// The entity's current state does not allow the command (for example deleting a working captain), or a value
        /// that must be unique (such as a name) is already taken.
        /// </summary>
        Conflict,

        /// <summary>
        /// The caller is not allowed to run the command.
        /// </summary>
        Forbidden,

        /// <summary>
        /// The command channel cannot run the command on this server.
        /// </summary>
        Unavailable,

        /// <summary>
        /// The command failed unexpectedly.
        /// </summary>
        InternalError,

        /// <summary>
        /// The route refused the request: something is missing or a value is wrong (HTTP 400).
        /// </summary>
        BadRequest,

        /// <summary>
        /// The socket's credential is no longer valid (HTTP 401).
        /// </summary>
        NotAuthorized,

        /// <summary>
        /// The route took longer than the server allows (HTTP 408).
        /// </summary>
        RequestTimeout,

        /// <summary>
        /// The request is well formed and cannot be carried out (HTTP 422).
        /// </summary>
        UnprocessableEntity,

        /// <summary>
        /// Too many requests (HTTP 429).
        /// </summary>
        SlowDown,

        /// <summary>
        /// The operation is not supported here (HTTP 501).
        /// </summary>
        NotImplemented,

        /// <summary>
        /// A service the route needs is not available (HTTP 503).
        /// </summary>
        ServiceUnavailable,

        /// <summary>
        /// The operation timed out waiting for something else (HTTP 504).
        /// </summary>
        GatewayTimeout
    }
}
