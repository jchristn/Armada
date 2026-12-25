namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Core.Services.Peers;
    using Armada.Server.Ask;
    using SyslogLogging;
    using Voltaic.A2A;
    using Voltaic.Core;
    using WatsonWebserver.Core;
    using VoltaicCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// The A2A binding of the Admiral (AG-4.4): Voltaic's <see cref="A2AEndpoint"/> served beside Watson at
    /// <c>/a2a/{tenant}/{handle}</c>, with JSON-RPC at the address itself and HTTP+JSON below it. The host answers what Voltaic
    /// does not know about: who the caller is, which employees it may reach (AG-4.5), the tenant's directory
    /// (<c>GET /a2a/{tenant}</c>) and key set (<c>GET /a2a/{tenant}/.well-known/jwks.json</c>). Nothing here goes through the
    /// REST route table: a request under <c>/a2a/</c> is answered in PreRouting. Thread safe.
    /// </summary>
    internal sealed class A2AHost : IDisposable
    {
        /// <summary>
        /// Where a tenant's key set is served, below <c>/a2a/{tenant}</c>.
        /// </summary>
        internal const string KeySetPath = "/.well-known/jwks.json";

        /// <summary>
        /// The prefix of every A2A address.
        /// </summary>
        internal const string Prefix = "/a2a";

        private const string _Header = "[A2AHost] ";
        private const int _DefaultPageSize = 50;
        private const int _MaxPageSize = 100;
        private static readonly JsonSerializerOptions _Plain = new JsonSerializerOptions();
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly Func<HttpContextBase, Task<AuthContext>> _Authenticate;
        private readonly Action<HttpContextBase>? _RecordRefusal;
        private readonly A2AServices _Services;
        private readonly EmployeeAgentResolver _Resolver;
        private readonly A2ACardBuilder _Cards;
        private readonly A2ACardSigning _Signing;
        private readonly A2AEndpoint _Endpoint;
        private readonly A2AResumer _Resumer;
        private readonly A2APushSender _Push;

        internal A2AHost(
            ArmadaSettings settings,
            DatabaseDriver database,
            AgentTaskService tasks,
            AgentCardService cards,
            ISecretStore secrets,
            ProposalDecisions? decisions,
            IA2APeerAuthenticator peers,
            Func<HttpContextBase, Task<AuthContext>> authenticate,
            ArtifactService? artifacts,
            LoggingModule logging,
            Action<HttpContextBase>? recordRefusal = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Authenticate = authenticate ?? throw new ArgumentNullException(nameof(authenticate));
            _RecordRefusal = recordRefusal;
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(tasks);
            ArgumentNullException.ThrowIfNull(cards);
            ArgumentNullException.ThrowIfNull(secrets);
            if (!String.IsNullOrEmpty(settings.A2A.PublicBaseUrl)) cards.BaseUrl = settings.A2A.PublicBaseUrl;

            A2AFollowers followers = new A2AFollowers();
            ArmadaA2ATaskStore store = new ArmadaA2ATaskStore(database, tasks, followers, logging);
            _Services = new A2AServices(database, tasks, store, new A2ACallers(), followers, decisions, peers, new A2AFileParts(artifacts, settings.A2A.MaxMessageBytes), logging);
            _Signing = new A2ACardSigning(database, secrets, settings, logging);
            _Cards = new A2ACardBuilder(cards, _Signing, settings);
            _Resolver = new EmployeeAgentResolver(_Services, _Cards, new ArmadaA2APushConfigStore(database, secrets, _Services.Callers));
            _Push = new A2APushSender(database, logging);
            _Endpoint = new A2AEndpoint(_Resolver)
            {
                RpcPath = "/",
                DeduplicateMessages = true,
                MaxRequestBodySize = settings.A2A.MaxMessageBytes,
                AgentCardMaxAge = TimeSpan.FromMinutes(5),
                PushNotificationRequestHook = _Push.SignAsync
            };
            _Endpoint.PushNotificationAttempted += _Push.OnAttempted;
            _Endpoint.Log += (sender, message) => _Logging.Debug(_Header + message);

            _Resumer = new A2AResumer(_Services, logging);
            _Resumer.Attach(_Endpoint);
            tasks.TaskChanged += followers.OnChanged;
            tasks.TaskChanged += _Resumer.OnChanged;
            _Tasks = tasks;
        }

        private readonly AgentTaskService _Tasks;

        /// <summary>
        /// The keys that sign the cards.
        /// </summary>
        internal A2ACardSigning Signing => _Signing;

        /// <summary>
        /// The resumer, for the sweep and the tests.
        /// </summary>
        internal A2AResumer Resumer => _Resumer;

        /// <summary>
        /// The services the handlers share, for the tests.
        /// </summary>
        internal A2AServices Services => _Services;

        /// <summary>
        /// Use an outbound address policy for push notifications. The Admiral uses the vault's policy for no tenant
        /// (<see cref="Armada.Core.Services.Interfaces.IOutboundAddressPolicy.PolicyForAsync"/>): Voltaic's endpoint takes one policy for every agent, so a
        /// tenant's allowed private networks do not reach a push. Tests allow loopback.
        /// </summary>
        internal void UsePushPolicy(Voltaic.Core.OutboundAddressPolicy policy)
        {
            ArgumentNullException.ThrowIfNull(policy);
            _Endpoint.PushNotificationAddressPolicy = policy;
        }

        /// <summary>
        /// Whether a path is an A2A address.
        /// </summary>
        internal static bool Matches(string? path)
        {
            if (String.IsNullOrEmpty(path)) return false;
            return path.StartsWith(Prefix + "/", StringComparison.Ordinal) && path.Length > Prefix.Length + 1;
        }

        /// <summary>
        /// Answer a request under <c>/a2a/</c>. Returns false when the path is not an A2A address.
        /// </summary>
        internal async Task<bool> TryHandleAsync(HttpContextBase ctx)
        {
            string path = ctx.Request.Url.RawWithoutQuery ?? String.Empty;
            if (!Matches(path)) return false;
            CancellationToken token = ctx.Token;
            try
            {
                if (!_Settings.A2A.Enabled)
                {
                    await ErrorAsync(ctx, 404, "NotFound", "A2A is turned off on this Admiral (a2a.enabled).").ConfigureAwait(false);
                    return true;
                }

                string[] parts = path.Substring(Prefix.Length + 1).Split('/', 3);
                string tenantId = Uri.UnescapeDataString(parts[0]);
                string method = ctx.Request.Method.ToString().ToUpperInvariant();
                if (parts.Length == 1 || (parts.Length == 2 && parts[1].Length == 0))
                {
                    await DirectoryAsync(ctx, method, tenantId, token).ConfigureAwait(false);
                    return true;
                }

                if (parts[1] == ".well-known" && parts.Length == 3 && parts[2] == "jwks.json")
                {
                    await KeySetAsync(ctx, method, tenantId, token).ConfigureAwait(false);
                    return true;
                }

                await AgentAsync(ctx, method, tenantId, parts[1], parts.Length == 3 ? "/" + parts[2] : "/", token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "request " + path + " failed: " + ex.Message);
                if (!ctx.Response.ResponseSent && !ctx.Response.ChunkedTransfer) await ErrorAsync(ctx, 500, "InternalError", "The A2A request failed on the Admiral.").ConfigureAwait(false);
            }

            return true;
        }

        public void Dispose()
        {
            _Tasks.TaskChanged -= _Services.Followers.OnChanged;
            _Tasks.TaskChanged -= _Resumer.OnChanged;
            _Endpoint.Dispose();
        }

        private async Task AgentAsync(HttpContextBase ctx, string method, string tenantId, string handle, string rest, CancellationToken token)
        {
            Employee? employee = await _Resolver.FindAsync(tenantId, handle, token).ConfigureAwait(false);
            CallerResult found = await CallerAsync(ctx, tenantId, token).ConfigureAwait(false);
            A2ACaller? caller = found.Caller;
            bool cardRequest = _Endpoint.IsPublicCardRequest(method, rest);
            bool open = cardRequest && !found.Refused && employee?.Exposure == EmployeeExposureEnum.Public;
            if (!found.Foreign && caller == null && !open)
            {
                // Before the address is looked at, so that a stranger cannot tell a handle that exists from one that does not.
                await UnauthorizedAsync(ctx).ConfigureAwait(false);
                return;
            }

            if (employee == null || found.Foreign)
            {
                await NotFoundAsync(ctx).ConfigureAwait(false);
                return;
            }

            if (caller != null && caller.Kind == AgentTaskCallerKindEnum.Peer && !await _Services.Peers.MayAskAsync(caller, employee, token).ConfigureAwait(false))
            {
                await NotFoundAsync(ctx).ConfigureAwait(false);
                return;
            }

            if (cardRequest) PeerTelemetry.CardRead(PeerTelemetry.Inbound, caller == null ? "public" : "tenant");
            long length = ctx.Request.ContentLength;
            if (length > _Settings.A2A.MaxMessageBytes)
            {
                await ErrorAsync(ctx, 413, "BadRequest", "The request is over a2a.maxMessageBytes (" + _Settings.A2A.MaxMessageBytes + " bytes).").ConfigureAwait(false);
                return;
            }

            byte[] body = method == "GET" || method == "DELETE" ? Array.Empty<byte>() : (ctx.Request.DataAsBytes ?? Array.Empty<byte>());
            if (caller != null)
                caller.ReadsPushConfigs = rest == "/" ? A2ARpcMethod.Of(body).Contains("PushNotificationConfig", StringComparison.Ordinal) : rest.Contains("/pushNotificationConfigs", StringComparison.Ordinal);
            A2AEndpointRequest request = new A2AEndpointRequest
            {
                Method = method,
                Path = rest,
                Query = ctx.Request.Query?.Querystring ?? String.Empty,
                Body = new MemoryStream(body, false),
                Caller = caller == null ? null : _Services.Callers.Register(caller),
                AgentId = A2AAgentIds.Of(employee.TenantId ?? Constants.DefaultTenantId, handle)
            };
            foreach (string? name in ctx.Request.Headers.AllKeys)
            {
                if (name == null || String.Equals(name, "Authorization", StringComparison.OrdinalIgnoreCase) || String.Equals(name, "X-Token", StringComparison.OrdinalIgnoreCase)) continue;
                string? value = ctx.Request.Headers.Get(name);
                if (value != null) request.Headers[name] = value;
            }

            using Activity? span = A2ATrace.Accept(ctx.Request.Headers.Get("traceparent"), ctx.Request.Headers.Get("tracestate"));
            span?.SetTag("armada.employee.id", employee.Id);
            long started = Stopwatch.GetTimestamp();
            string rpc = A2ATelemetry.MethodOf(method, rest, body);
            string binding = rest == "/" ? "JSONRPC" : "HTTP+JSON";
            await using A2AEndpointResponse response = await _Endpoint.HandleAsync(request, token).ConfigureAwait(false);
            ctx.Response.StatusCode = response.StatusCode;
            foreach (KeyValuePair<string, string> header in response.Headers)
            {
                if (String.Equals(header.Key, "Content-Type", StringComparison.OrdinalIgnoreCase)) ctx.Response.ContentType = header.Value;
                else ctx.Response.Headers[header.Key] = header.Value;
            }

            if (response.Events == null && (response.StatusCode == 404 || response.StatusCode == 405) && ctx.Response.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) != true)
            {
                // Voltaic answers a path or a verb it does not know with plain text.
                ctx.Response.ContentType = "application/json";
                await ctx.Response.Send(A2AErrors.NoOperation(response.StatusCode, method, rest, Prefix + "/" + tenantId + "/" + handle).ToArray(), token).ConfigureAwait(false);
                return;
            }

            if (response.Events == null)
            {
                PeerTelemetry.Request(PeerTelemetry.Inbound, binding, rpc, response.StatusCode >= 500 ? "failed" : response.StatusCode >= 400 || caller?.Refusal != null ? "refused" : "ok", Stopwatch.GetElapsedTime(started).TotalSeconds);
                await ctx.Response.Send(A2AErrors.Complete(response.Body, rest == "/", caller?.Refusal).ToArray(), token).ConfigureAwait(false);
                return;
            }

            await using IAsyncEnumerator<ReadOnlyMemory<byte>> events = response.Events.GetAsyncEnumerator(token);
            bool more = await events.MoveNextAsync().ConfigureAwait(false);
            ReadOnlyMemory<byte> opening = ReadOnlyMemory<byte>.Empty;
            if (more && rest == "/" && events.Current.Length > 0 && events.Current.Span[0] == (byte)':')
            {
                // Voltaic opens a stream with a comment, before it knows whether the call is refused. The task follows at once.
                opening = events.Current.ToArray();
                more = await events.MoveNextAsync().ConfigureAwait(false);
            }

            if (more && rest == "/" && A2AErrors.OfEvent(events.Current) is ReadOnlyMemory<byte> refused)
            {
                // Nothing was streamed, so the error is a plain answer, as it is over HTTP+JSON.
                PeerTelemetry.Request(PeerTelemetry.Inbound, binding, rpc, "refused", Stopwatch.GetElapsedTime(started).TotalSeconds);
                ctx.Response.ContentType = "application/json";
                await ctx.Response.Send(A2AErrors.Complete(refused, true, caller?.Refusal).ToArray(), token).ConfigureAwait(false);
                return;
            }

            PeerTelemetry.Request(PeerTelemetry.Inbound, binding, rpc, "ok", Stopwatch.GetElapsedTime(started).TotalSeconds);
            ctx.Response.ChunkedTransfer = true;
            ctx.Response.Headers["Cache-Control"] = "no-cache";
            // A stream lasts as long as its task, which may wait for a person. The span covers the request up to its first event.
            span?.SetTag("armada.a2a.streamed", true);
            span?.Stop();
            if (opening.Length > 0) await ctx.Response.SendChunk(opening.ToArray(), false, token).ConfigureAwait(false);
            while (more)
            {
                await ctx.Response.SendChunk(events.Current.ToArray(), false, token).ConfigureAwait(false);
                more = await events.MoveNextAsync().ConfigureAwait(false);
            }

            await ctx.Response.SendChunk(Array.Empty<byte>(), true, token).ConfigureAwait(false);
        }

        private async Task DirectoryAsync(HttpContextBase ctx, string method, string tenantId, CancellationToken token)
        {
            if (method != "GET")
            {
                await ErrorAsync(ctx, 405, "BadRequest", "The directory is read with GET.").ConfigureAwait(false);
                return;
            }

            PeerTelemetry.Request(PeerTelemetry.Inbound, "HTTP+JSON", "Directory", "ok", 0);
            CallerResult found = await CallerAsync(ctx, tenantId, token).ConfigureAwait(false);
            if (found.Foreign)
            {
                await NotFoundAsync(ctx).ConfigureAwait(false);
                return;
            }

            if (found.Refused || found.Caller == null)
            {
                await UnauthorizedAsync(ctx).ConfigureAwait(false);
                return;
            }

            int offset = 0;
            int size = _DefaultPageSize;
            string? pageToken = ctx.Request.RetrieveQueryValue("continuationToken");
            string? pageSize = ctx.Request.RetrieveQueryValue("maxResults");
            if ((!String.IsNullOrEmpty(pageToken) && (!Int32.TryParse(pageToken, NumberStyles.None, CultureInfo.InvariantCulture, out offset) || offset < 0))
                || (!String.IsNullOrEmpty(pageSize) && (!Int32.TryParse(pageSize, NumberStyles.None, CultureInfo.InvariantCulture, out size) || size < 1 || size > _MaxPageSize)))
            {
                await ErrorAsync(ctx, 400, "InvalidArgument", "maxResults is 1 to " + _MaxPageSize + ", and continuationToken is one this server gave out.").ConfigureAwait(false);
                return;
            }

            List<Employee> visible = new List<Employee>();
            foreach (Employee employee in (await _Services.Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false))
                .Where(e => e.Status != EmployeeStatusEnum.Retired && e.Exposure != EmployeeExposureEnum.None && !String.IsNullOrEmpty(e.Handle))
                .OrderBy(e => e.Handle, StringComparer.Ordinal))
            {
                if (found.Caller.Kind == AgentTaskCallerKindEnum.Peer && !await _Services.Peers.MayAskAsync(found.Caller, employee, token).ConfigureAwait(false)) continue;
                visible.Add(employee);
            }

            A2ADirectoryPage page = new A2ADirectoryPage { TotalSize = visible.Count };
            foreach (Employee employee in visible.Skip(offset).Take(size))
                page.Agents.Add(await _Cards.BuildAsync(employee, false, token).ConfigureAwait(false));
            page.ContinuationToken = offset + size < visible.Count ? (offset + size).ToString(CultureInfo.InvariantCulture) : String.Empty;
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/json";
            ctx.Response.Headers["Cache-Control"] = "private, no-cache";
            await ctx.Response.Send(JsonSerializer.Serialize(page, A2AJson.DefaultOptions), token).ConfigureAwait(false);
        }

        private async Task KeySetAsync(HttpContextBase ctx, string method, string tenantId, CancellationToken token)
        {
            if (method != "GET")
            {
                await ErrorAsync(ctx, 405, "BadRequest", "The key set is read with GET.").ConfigureAwait(false);
                return;
            }

            PeerTelemetry.Request(PeerTelemetry.Inbound, "HTTP+JSON", "KeySet", "ok", 0);
            if (await _Services.Database.Tenants.ReadAsync(tenantId, token).ConfigureAwait(false) == null)
            {
                await NotFoundAsync(ctx).ConfigureAwait(false);
                return;
            }

            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/jwk-set+json";
            ctx.Response.Headers["Cache-Control"] = "public, max-age=300";
            await ctx.Response.Send(await _Signing.KeySetJsonAsync(tenantId, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        // Who calls: a person or token of the tenant, or a peer. Refused when a credential was sent and is not good here.
        private async Task<CallerResult> CallerAsync(HttpContextBase ctx, string tenantId, CancellationToken token)
        {
            string? authorization = ctx.Request.Headers.Get("Authorization");
            string? tokenHeader = ctx.Request.Headers.Get("X-Token");
            if (String.IsNullOrEmpty(authorization) && String.IsNullOrEmpty(tokenHeader)) return new CallerResult(null, false);

            AuthContext auth = await _Authenticate(ctx).ConfigureAwait(false);
            if (auth.IsAuthenticated && String.IsNullOrEmpty(auth.RunTokenId))
            {
                bool sameTenant = String.Equals(auth.TenantId ?? Constants.DefaultTenantId, tenantId, StringComparison.Ordinal) || auth.IsAdmin;
                if (!sameTenant) return new CallerResult(null, false) { Foreign = true };
                string principal = "user:" + (auth.UserId ?? auth.CredentialId ?? "unknown");
                return new CallerResult(new A2ACaller(auth, AgentTaskCallerKindEnum.Person, principal), false);
            }

            A2ACaller? peer = await _Services.Peers.AuthenticateAsync(tenantId, authorization, token).ConfigureAwait(false);
            if (peer != null) return new CallerResult(peer, false);
            // Only a credential that is neither a person's nor a peer's counts against the address: a busy peer locks nobody out.
            if (!auth.IsAuthenticated && !String.IsNullOrEmpty(authorization)) _RecordRefusal?.Invoke(ctx);
            return new CallerResult(null, true);
        }

        private static async Task UnauthorizedAsync(HttpContextBase ctx)
        {
            ctx.Response.Headers["WWW-Authenticate"] = "Bearer";
            await ErrorAsync(ctx, 401, "NotAuthorized", "Send a credential of this tenant (Authorization: Bearer ...): a session, a personal token, or a peer's credential.").ConfigureAwait(false);
        }

        private static Task NotFoundAsync(HttpContextBase ctx)
        {
            return ErrorAsync(ctx, 404, "NotFound", "No agent answers at this address.");
        }

        private static async Task ErrorAsync(HttpContextBase ctx, int status, string code, string message)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(JsonSerializer.Serialize(new A2AHostError { Code = code, Message = message }, _Plain)).ConfigureAwait(false);
        }

        private sealed class CallerResult
        {
            internal CallerResult(A2ACaller? caller, bool refused)
            {
                Caller = caller;
                Refused = refused;
            }

            internal A2ACaller? Caller { get; }

            internal bool Refused { get; }

            internal bool Foreign { get; init; }
        }
    }
}
