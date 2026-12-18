namespace Armada.Server.WebSocket
{
    using System;
    using System.Buffers;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using SyslogLogging;
    using Armada.Core.ApiSurface;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;

    /// <summary>
    /// Runs a WebSocket command as a request to the Admiral's own listener with the socket's credential. The route
    /// authorizes, limits, records and answers it like any other request, so a command can do what its caller can do over
    /// REST and nothing else. Only backup and restore, which have no route for a path on the Admiral's host, run here.
    /// </summary>
    public sealed class WebSocketCommandDispatcher : IDisposable
    {
        #region Private-Members

        private readonly string _Header = "[WebSocketCommands] ";
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;
        private readonly DatabaseDriver _Database;
        private readonly WebSocketCommandOrigin _Origin;
        private readonly RelayedTrafficGuard _Relayed;
        private readonly HttpClient _Client;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <param name="settings">Settings; they name the listener.</param>
        /// <param name="database">Database, for backup and restore.</param>
        /// <param name="origin">Mark of dispatched requests.</param>
        /// <param name="relayed">Marks the commands of a socket that came through the Proxy, so the routes blocked there refuse them.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public WebSocketCommandDispatcher(LoggingModule logging, ArmadaSettings settings, DatabaseDriver database, WebSocketCommandOrigin origin, RelayedTrafficGuard relayed)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Origin = origin ?? throw new ArgumentNullException(nameof(origin));
            _Relayed = relayed ?? throw new ArgumentNullException(nameof(relayed));

            SocketsHttpHandler handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false,
                UseProxy = false,
                PooledConnectionIdleTimeout = TimeSpan.FromSeconds(15)
            };
            // The listener is this process: its certificate is the operator's, often self-signed.
            if (settings.Rest.Ssl) handler.SslOptions.RemoteCertificateValidationCallback = (sender, certificate, chain, errors) => true;
            // A command takes as long as its route does; it ends early when the socket closes.
            _Client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run a command.
        /// </summary>
        /// <param name="client">Socket that sent it.</param>
        /// <param name="body">The client message.</param>
        /// <param name="token">Cancellation token; cancelled when the socket closes.</param>
        /// <returns>The reply frame: command.result or command.error.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public async Task<string> DispatchAsync(WebSocketClientState client, string body, CancellationToken token = default)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            WebSocketCommandMeasurement measurement = new WebSocketCommandMeasurement();
            try
            {
                WebSocketCommandReply reply = await RunAsync(client, body, measurement, token).ConfigureAwait(false);
                measurement.Record(WebSocketCommandMeasurement.OutcomeOf(reply.Code));
                return reply.Frame;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                measurement.Record(WebSocketCommandOutcomeEnum.Cancelled);
                throw;
            }
        }

        /// <summary>
        /// Dispose.
        /// </summary>
        public void Dispose()
        {
            _Client.Dispose();
        }

        #endregion

        #region Private-Methods

        private async Task<WebSocketCommandReply> RunAsync(WebSocketClientState client, string body, WebSocketCommandMeasurement measurement, CancellationToken token)
        {
            WebSocketCommand message = new WebSocketCommand();
            try
            {
                message = JsonSerializer.Deserialize<WebSocketCommand>(body, WebSocketJson.Options) ?? message;
                WebSocketCommandDescriptor? command = WebSocketSurface.FindCommand(message.Action);
                measurement.Command = command;
                if (command == null)
                    return ErrorFrame(message, WebSocketCommandError.Unhandled(message.Action, RetiredSurface.Find(RetiredSurfaceKindEnum.WebSocketCommand, message.Action ?? String.Empty)));

                if (command.NoRouteReason != null && command.Name != WebSocketCommandCatalog.EnumerateCommand)
                    return await RunWithoutRouteAsync(client, command, message).ConfigureAwait(false);

                return await CallRouteAsync(client, message, WebSocketCommandRequest.Build(command, message), token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (HttpRequestException ex)
            {
                _Logging.Warn(_Header + "command " + message.Action + " did not reach the REST listener: " + ex.Message);
                return ErrorFrame(message, WebSocketCommandError.Create(message.Action, WebSocketCommandErrorCodeEnum.Unavailable, "The Admiral could not call its own REST listener."));
            }
            catch (Exception ex)
            {
                WebSocketCommandError error = WebSocketCommandError.FromException(message.Action, ex);
                if (error.Code == WebSocketCommandErrorCodeEnum.InternalError) _Logging.Warn(_Header + "command " + message.Action + " failed: " + ex.ToString());
                return ErrorFrame(message, error);
            }
        }

        private async Task<WebSocketCommandReply> CallRouteAsync(WebSocketClientState client, WebSocketCommand message, WebSocketCommandRequest call, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(call.Method), LocalListener.BuildUri(_Settings, call.Path, call.Query));
            if (client.Credential != null) request.Headers.TryAddWithoutValidation(client.Credential.HeaderName, client.Credential.HeaderValue);
            if (!String.IsNullOrWhiteSpace(message.Elevation)) request.Headers.TryAddWithoutValidation(ElevationService.HeaderName, message.Elevation.Trim());
            request.Headers.TryAddWithoutValidation(WebSocketCommandOrigin.HeaderName, _Origin.ValueFor(client.ClientAddress));
            if (client.IsRelayed) _Relayed.Mark(request);
            if (call.Body != null)
            {
                request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(call.Body));
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            }

            using HttpResponseMessage response = await _Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            byte[] payload = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            int status = (int)response.StatusCode;
            if (status >= 200 && status < 300) return ResultFrame(message, status, payload, IsJson(response));
            return ErrorFrame(message, status, payload);
        }

        private async Task<WebSocketCommandReply> RunWithoutRouteAsync(WebSocketClientState client, WebSocketCommandDescriptor command, WebSocketCommand message)
        {
            string? relayRefusal = client.IsRelayed ? RelayedTrafficGuard.RefuseCommand(command.Name) : null;
            if (relayRefusal != null) return ErrorFrame(message, WebSocketCommandError.Create(message.Action, WebSocketCommandErrorCodeEnum.Forbidden, relayRefusal));
            if (!WebSocketCredentialPolicy.MayRunWithoutRoute(client.Auth))
                return ErrorFrame(message, WebSocketCommandError.Create(message.Action, WebSocketCommandErrorCodeEnum.Forbidden, "The command " + command.Name + " needs a global administrator signed in with a session."));

            AuthorityAct act = AuthorityAct.ForCommand(command.Name, new AuthorizationRequirement("Backup", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly), null);
            AuthorityDecision decision = await new AuthorityService(_Database).EvaluateAsync(client.Auth, act).ConfigureAwait(false);
            if (!decision.IsAllowed)
            {
                WebSocketCommandError refused = WebSocketCommandError.Create(message.Action, WebSocketCommandErrorCodeEnum.Forbidden, decision.Message);
                refused.Data = AuthorityErrorDetail.From(decision);
                return ErrorFrame(message, refused);
            }

            object data;
            if (command.Name == WebSocketCommandCatalog.BackupCommand)
            {
                data = await Mcp.Tools.McpToolHelpers.PerformBackupAsync(_Database, _Settings, message.OutputPath).ConfigureAwait(false);
            }
            else
            {
                if (String.IsNullOrEmpty(message.FilePath)) throw new ArgumentException("filePath is required");
                data = await Mcp.Tools.McpToolHelpers.PerformRestoreAsync(_Database, _Settings, message.FilePath).ConfigureAwait(false);
            }

            return ResultFrame(message, 200, JsonSerializer.SerializeToUtf8Bytes(data, WebSocketJson.Options), true);
        }

        private static bool IsJson(HttpResponseMessage response)
        {
            string? type = response.Content.Headers.ContentType?.MediaType;
            return type == null || type.EndsWith("json", StringComparison.OrdinalIgnoreCase);
        }

        private static WebSocketCommandReply ResultFrame(WebSocketCommand message, int status, byte[] payload, bool isJson)
        {
            ArrayBufferWriter<byte> buffer = new ArrayBufferWriter<byte>(payload.Length + 256);
            using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteString("type", "command.result");
                writer.WriteString("action", message.Action);
                if (message.RequestId != null) writer.WriteString("requestId", message.RequestId);
                writer.WriteNumber("statusCode", status);
                writer.WritePropertyName("data");
                if (payload.Length == 0) writer.WriteNullValue();
                else if (isJson) writer.WriteRawValue(payload);
                else writer.WriteStringValue(payload);
                writer.WriteEndObject();
            }

            return new WebSocketCommandReply(Encoding.UTF8.GetString(buffer.WrittenSpan));
        }

        private static WebSocketCommandReply ErrorFrame(WebSocketCommand message, int status, byte[] payload)
        {
            WebSocketRouteError? routeError = null;
            try
            {
                if (payload.Length > 0) routeError = JsonSerializer.Deserialize<WebSocketRouteError>(payload, WebSocketJson.Options);
            }
            catch (JsonException)
            {
                // A reply that is not an error envelope keeps its status only.
            }

            WebSocketCommandErrorCodeEnum code = CodeFor(routeError?.Error, status);
            WebSocketCommandError error = WebSocketCommandError.Create(message.Action, code, routeError?.Message ?? routeError?.Description ?? "The request failed with status " + status + ".");
            error.StatusCode = status;
            error.Data = CamelCase(routeError?.Data);
            return ErrorFrame(message, error);
        }

        private static WebSocketCommandReply ErrorFrame(WebSocketCommand message, WebSocketCommandError error)
        {
            error.RequestId = message.RequestId;
            return new WebSocketCommandReply(JsonSerializer.Serialize(error, WebSocketJson.Options), error.Code);
        }

        private static WebSocketCommandErrorCodeEnum CodeFor(string? category, int status)
        {
            if (Enum.TryParse(category, true, out WebSocketCommandErrorCodeEnum named) && Enum.IsDefined(named)) return named;
            switch (status)
            {
                case 400: return WebSocketCommandErrorCodeEnum.BadRequest;
                case 401: return WebSocketCommandErrorCodeEnum.NotAuthorized;
                case 403: return WebSocketCommandErrorCodeEnum.Forbidden;
                case 404: return WebSocketCommandErrorCodeEnum.NotFound;
                case 408: return WebSocketCommandErrorCodeEnum.RequestTimeout;
                case 409: return WebSocketCommandErrorCodeEnum.Conflict;
                case 410: return WebSocketCommandErrorCodeEnum.Removed;
                case 422: return WebSocketCommandErrorCodeEnum.UnprocessableEntity;
                case 429: return WebSocketCommandErrorCodeEnum.SlowDown;
                case 501: return WebSocketCommandErrorCodeEnum.NotImplemented;
                case 503: return WebSocketCommandErrorCodeEnum.ServiceUnavailable;
                case 504: return WebSocketCommandErrorCodeEnum.GatewayTimeout;
                default: return WebSocketCommandErrorCodeEnum.InternalError;
            }
        }

        private static JsonNode? CamelCase(JsonNode? data)
        {
            // A refusal sent before the route runs (authorization, a removed route) has REST's PascalCase names.
            if (data is not JsonObject members) return data;
            JsonObject result = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> member in members)
                result[JsonNamingPolicy.CamelCase.ConvertName(member.Key)] = member.Value?.DeepClone();
            return result;
        }

        #endregion
    }
}
