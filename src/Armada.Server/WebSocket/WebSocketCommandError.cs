namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;

    /// <summary>
    /// A <c>command.error</c> reply on the WebSocket command route. <see cref="Code"/> is the machine-readable reason
    /// (added in 1.0 alongside the existing English <see cref="Error"/> text).
    /// </summary>
    public class WebSocketCommandError
    {
        #region Public-Members

        /// <summary>
        /// Message type, always <c>command.error</c>.
        /// </summary>
        public string Type { get; } = "command.error";

        /// <summary>
        /// The command action that failed, or null when it could not be read.
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// Human-readable error message.
        /// </summary>
        public string Error { get; set; } = "";

        /// <summary>
        /// Machine-readable reason.
        /// </summary>
        public WebSocketCommandErrorCodeEnum Code { get; set; } = WebSocketCommandErrorCodeEnum.InternalError;

        /// <summary>
        /// The client's request id, when it sent one.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RequestId { get; set; } = null;

        /// <summary>
        /// HTTP status of the route's reply; absent when no route was called.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// Details: the Data of the REST reply, whose <c>code</c> names the refusal, or the removal notice of a removed
        /// action.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? Data { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build a command error reply.
        /// </summary>
        /// <param name="action">Command action, or null.</param>
        /// <param name="code">Machine-readable reason.</param>
        /// <param name="error">Human-readable message.</param>
        /// <returns>The reply.</returns>
        public static WebSocketCommandError Create(string? action, WebSocketCommandErrorCodeEnum code, string error)
        {
            WebSocketCommandError reply = new WebSocketCommandError();
            reply.Action = action;
            reply.Code = code;
            reply.Error = error ?? "";
            return reply;
        }

        /// <summary>
        /// The reply to an action no handler accepts: a removal notice when the action was removed, UnknownAction
        /// otherwise.
        /// </summary>
        /// <param name="action">Command action, or null.</param>
        /// <param name="retired">The action's entry on the removal list, or null when it has none.</param>
        /// <returns>The reply.</returns>
        public static WebSocketCommandError Unhandled(string? action, RetiredSurfaceEntry? retired)
        {
            if (retired == null)
            {
                string? near = NearestName.Of(action, WebSocketSurface.Commands.Select(c => c.Name));
                return Create(action, WebSocketCommandErrorCodeEnum.UnknownAction, String.IsNullOrWhiteSpace(action)
                    ? "action is required: the name of the command, such as status. docs/WEBSOCKET_API.md lists the commands."
                    : "Unknown action: " + action + ". " + (near == null ? "docs/WEBSOCKET_API.md lists the commands." : "Did you mean " + near + "?"));
            }

            RemovedNotice notice = RemovedNotice.FromEntry(retired);
            WebSocketCommandError reply = Create(action, WebSocketCommandErrorCodeEnum.Removed, notice.ToMessage());
            reply.Data = notice;
            return reply;
        }

        /// <summary>
        /// Build a command error reply for an exception, choosing the code by exception type.
        /// </summary>
        /// <param name="action">Command action, or null.</param>
        /// <param name="ex">Exception.</param>
        /// <returns>The reply.</returns>
        public static WebSocketCommandError FromException(string? action, Exception ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            // A provider unique-constraint violation that escaped the database layer is reported as a duplicate, never
            // with the provider's own text.
            Exception effective = (Exception?)UniqueConstraintViolation.Translate(ex) ?? ex;
            return Create(action, CodeFor(effective), effective is JsonException json ? Routes.JsonValueErrorTranslator.Describe(json).Message : effective.Message);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Machine-readable code for an exception type.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Code.</returns>
        public static WebSocketCommandErrorCodeEnum CodeFor(Exception ex)
        {
            if (ex is KeyNotFoundException) return WebSocketCommandErrorCodeEnum.NotFound;
            if (ex is ArgumentException) return WebSocketCommandErrorCodeEnum.InvalidArgument;
            // A command body that is not valid JSON or does not match the target model is bad input, not a server fault.
            if (ex is JsonException) return WebSocketCommandErrorCodeEnum.InvalidArgument;
            if (ex is UnauthorizedAccessException) return WebSocketCommandErrorCodeEnum.Forbidden;
            if (ex is NotSupportedException) return WebSocketCommandErrorCodeEnum.Unavailable;
            if (ex is InvalidOperationException) return WebSocketCommandErrorCodeEnum.Conflict;
            return WebSocketCommandErrorCodeEnum.InternalError;
        }

        #endregion
    }
}
