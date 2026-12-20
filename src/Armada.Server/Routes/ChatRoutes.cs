namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Teams;
    using Armada.Core.Services.Inbound;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of Slack and Microsoft Teams (AG-16): an admin connects a workspace or bot and links its channels, a person
    /// links their own chat account, and Microsoft calls the connection of a Teams bot.
    /// </summary>
    internal sealed class ChatRoutes
    {
        private const string _Tag = "Chat";
        private readonly ChatComponents _Chat;
        private readonly JsonSerializerOptions _JsonOptions;
        private readonly Func<string?> _PublicAddress;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="chat">Chat services.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <param name="publicAddress">Reads the configured public address of the Admiral, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal ChatRoutes(ChatComponents chat, JsonSerializerOptions jsonOptions, Func<string?> publicAddress)
        {
            _Chat = chat ?? throw new ArgumentNullException(nameof(chat));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
            _PublicAddress = publicAddress ?? throw new ArgumentNullException(nameof(publicAddress));
        }

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Authentication delegate.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);
            RegisterConnections(app, authenticate, authz);
            RegisterLinks(app, authenticate, authz);

            app.Post("/api/v1/chat/people/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatPersonEnumerateRequest query = ReadBody<ChatPersonEnumerateRequest>(req) ?? new ChatPersonEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Chat.People.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate linked chat accounts")
                .WithDescription("Which chat account acts as which Armada user, newest first. A person sees their own accounts, and an admin those of the tenant. Filters: ConnectionId, and UserId for an admin.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatPersonEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ChatPerson>>("One page")));

            app.Delete("/api/v1/chat/people/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                await _Chat.People.UnlinkAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                return new SuccessResult { Success = true };
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Unlink a chat account").WithDescription("The account counts as somebody from outside at once. A person unlinks their own, and an admin any of the tenant."), "Linked account ID (chp_ prefix)"))
                .WithResponse(200, OpenApiJson.For<SuccessResult>("Unlinked")));

            app.Post("/api/v1/chat/posts/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatPostEnumerateRequest query = ReadBody<ChatPostEnumerateRequest>(req) ?? new ChatPostEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Chat.Posts.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate chat posts")
                .WithDescription("What Armada posted or tried to, newest first: its State (Waiting, Sending, Sent, Undelivered), and why a post waits or was not delivered (ErrorCode, Error). Filters: ConnectionId and State. Tenant admins.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatPostEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ChatPost>>("One page")));
        }

        private void RegisterConnections(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            app.Post("/api/v1/chat/connections/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatConnectionEnumerateRequest query = ReadBody<ChatConnectionEnumerateRequest>(req) ?? new ChatConnectionEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Chat.Connections.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate chat connections").WithDescription("One page of the tenant's Slack workspaces and Teams bots, newest first, never with a credential. Filter: Provider (Slack, Teams).")
                .WithRequestBody(OpenApiJson.BodyFor<ChatConnectionEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ChatConnection>>("One page")));

            app.Post("/api/v1/chat/connections", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatConnectionRequest body = ReadBody<ChatConnectionRequest>(req) ?? throw new ArgumentException("A JSON body with Name and Provider is required.");
                ChatConnection created = await _Chat.Connections.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Connect Slack or Teams")
                .WithDescription("A tenant admin's act from a signed-in session. Slack takes BotToken (xoxb-) and AppToken (xapp-) and opens a socket. Teams takes WorkspaceId (the Microsoft tenant), AppId, ClientSecret and SecretExpiresUtc, the day the secret runs out, before which Armada warns; Delivery is Https (Microsoft calls InboundPath at the Admiral's public address) or Socket, a public preview of Microsoft for newly created bots only, which needs no public address. The credentials go into the vault and are never returned. State and LastError say whether it works. See docs/CHAT.md.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatConnectionRequest>("The connection", true)))
                .WithResponse(201, OpenApiJson.For<ChatConnection>("The connection"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A connection of that name exists")));

            app.Get("/api/v1/chat/connections/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Chat.Connections.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a chat connection").WithDescription("A connection by id (chc_) or name, with its State (Off, Connecting, Connected, Failed) and, when it failed, LastError with what to do."), "Connection ID (chc_ prefix) or name"))
                .WithResponse(200, OpenApiJson.For<ChatConnection>("The connection")));

            app.Put("/api/v1/chat/connections/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatConnectionRequest body = ReadBody<ChatConnectionRequest>(req) ?? throw new ArgumentException("A JSON body is required.");
                return await _Chat.Connections.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Change a chat connection")
                .WithDescription("A tenant admin's act from a signed-in session. A field left out is kept, the Provider does not change, and a credential given replaces the stored one. The connection is opened again.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatConnectionRequest>("What changes", true)), "Connection ID (chc_ prefix) or name"))
                .WithResponse(200, OpenApiJson.For<ChatConnection>("The connection"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A connection of that name exists")));

            app.Delete("/api/v1/chat/connections/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                await _Chat.Connections.DeleteAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                return new SuccessResult { Success = true };
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Delete a chat connection").WithDescription("A tenant admin's act from a signed-in session. Deletes its credentials, links, linked accounts, events and posts. Conversations in Armada stay."), "Connection ID (chc_ prefix) or name"))
                .WithResponse(200, OpenApiJson.For<SuccessResult>("Deleted")));

            app.Post("/api/v1/chat/connections/{id}/check-channel", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatChannelCheckRequest body = ReadBody<ChatChannelCheckRequest>(req) ?? throw new ArgumentException("A JSON body with ChannelId is required.");
                return await _Chat.Links.CheckAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Check a channel before it is linked")
                .WithDescription("Asks the service whether the channel exists and the app is in it, and for its name. Takes the channel's id, the link to it, or the #name of a Slack channel (looked up in the workspace), and answers the id. Stores nothing. Ready says whether it can be linked now, Code and Message what is in the way. Teams tells a bot no name. Tenant admins.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatChannelCheckRequest>("The channel", true)), "Connection ID (chc_ prefix) or name"))
                .WithResponse(200, OpenApiJson.For<ChatChannelCheck>("What the service says")));

            app.Get("/api/v1/chat/manifests/{provider}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                if (!Armada.Core.EnumNames.TryParse(RouteParameters.Get(req, "provider") ?? "", true, out ChatProviderEnum provider)) throw new KeyNotFoundException("There are manifests for Slack and Teams.");
                string? connectionId = QueryValueReader.Read(req.Query, "connectionId");
                string? name = QueryValueReader.Read(req.Query, "name");
                if (provider == ChatProviderEnum.Slack) return ChatManifests.Slack(name);
                ChatConnection? connection = String.IsNullOrWhiteSpace(connectionId) ? null : await _Chat.Connections.ReadAsync(ctx, connectionId, req.Http.Token).ConfigureAwait(false);
                if (connection != null && connection.Provider != ChatProviderEnum.Teams) throw new ArgumentException("This connection is not one of Teams.");
                return ChatManifests.Teams(name, QueryValueReader.Read(req.Query, "appId"), QueryValueReader.Read(req.Query, "address") ?? _PublicAddress(), connection);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Get the app manifest for Slack or Teams")
                .WithDescription("What creates Armada's app at the service: Content to copy, and CreateUrl, where it goes (for Slack it opens with the manifest filled in). For Teams also Package, the zip to upload in base64, and MessagingEndpoint, the address to enter for the bot. Holds no secret.")
                .WithParameter(OpenApiParameterMetadata.Path("provider", "Slack or Teams"))
                .WithParameter(OpenApiParameterMetadata.Query("name", "Name of the app, at most 30 characters (default Armada)", false))
                .WithParameter(OpenApiParameterMetadata.Query("connectionId", "Teams: the connection (id or name), which gives the app id and the messaging endpoint", false))
                .WithParameter(OpenApiParameterMetadata.Query("appId", "Teams, without a connection: the application (client) id", false))
                .WithParameter(OpenApiParameterMetadata.Query("address", "Teams: the public https address of this Admiral (default a2a.publicBaseUrl)", false)))
                .WithResponse(200, OpenApiJson.For<ChatAppManifest>("The manifest")));

            app.Post("/api/v1/chat/connections/{id}/link-code", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatLinkCodeResult code = await _Chat.People.CreateCodeAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.Headers["Cache-Control"] = "no-store";
                return code;
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Link your chat account")
                .WithDescription("A signed-in person's act. Answers a code that works once and for ten minutes. Sent to the app in a direct message, it links that chat account to the caller; from then on what the account writes counts as theirs. A new code replaces an older one."), "Connection ID (chc_ prefix)"))
                .WithResponse(200, OpenApiJson.For<ChatLinkCodeResult>("The code, and what to write")));

            app.Post("/api/v1/chat/connections/{id}/teams", async req =>
            {
                BoundedBody read = await InboundBody.ReadAsync(req.Http.Request, TeamsInbound.MaxBodyBytes, req.Http.Token).ConfigureAwait(false);
                byte[] body = read.TooLarge ? new byte[TeamsInbound.MaxBodyBytes + 1] : read.Body;
                int status = await _Chat.Teams.ReceiveAsync(RouteParameters.Get(req, "id"), req.Http.Request.Headers.Get("Authorization"), body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = status;
                if (status == 200) return new SuccessResult { Success = true };
                if (status == 501) return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.NotImplemented, "Armada does not take buttons from Teams yet.");
                if (status == 503) return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "The call could not be checked now. Try again.");
                return new ApiErrorResponse { Error = RouteErrorMapper.ResultFor(status), Message = status == 401 ? "The call is not signed by Microsoft for this bot." : "The call was not taken." };
            }, api => api.WithTag(_Tag).WithSummary("Deliver to a Teams connection")
                .WithDescription("The messaging endpoint of a Teams bot, which only Microsoft calls. No Armada credential: the token of the call must be signed by a key that Microsoft publishes and endorses for Teams, for this bot and this service address, and the activity must be of the connection's tenant. A repeat stores nothing new. At most 256 KiB.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Connection ID (chc_ prefix)"))
                .WithResponse(200, OpenApiJson.For<SuccessResult>("Taken"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Not signed by Microsoft for this bot"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Another tenant, bot or channel"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(413, OpenApiJson.For<ApiErrorResponse>("Too large"))
                .WithResponse(501, OpenApiJson.For<ApiStatusErrorResponse>("A button, which nothing takes yet"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Microsoft's keys could not be read; Microsoft tries again")));
        }

        private void RegisterLinks(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            const string id = "Link ID (chl_ prefix)";
            app.Post("/api/v1/chat/links/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatLinkEnumerateRequest query = ReadBody<ChatLinkEnumerateRequest>(req) ?? new ChatLinkEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Chat.Links.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate chat links").WithDescription("One page of the tenant's linked channels, newest first. Filters: ConnectionId and EmployeeId.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatLinkEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ChatLink>>("One page")));

            app.Post("/api/v1/chat/links", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatLinkRequest body = ReadBody<ChatLinkRequest>(req) ?? throw new ArgumentException("A JSON body with ConnectionId, ChannelId and Kind is required.");
                ChatLink created = await _Chat.Links.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Link a chat channel")
                .WithDescription("A tenant admin's act from a signed-in session. ChannelId is the provider's id, the link that the service copies for the channel, the #name of a Slack channel, or direct for direct messages to the app; the link stores the id. Kind is Office (what people write is said to Employee, an executive), TeamFeed (the team below Employee), Lineage (LineageId) or NeedsYou. Posters is LinkedPeople, or NamedPeople with UserIds. Listen is Mentions or Everything: with Mentions only what mentions the app counts; with Everything an Office also hears the other messages, which wait and wake Employee once per channel after 10 seconds of quiet or 60 seconds at most, while only a mention or a reply in its own thread is said to it. Show is Summaries or Full. OutsidersMayWake, for an Office, lets people who have not linked an account wake Employee; it reads what they write as information, never as an order. HasOutsidePeople warns that people from outside read the channel; it is set by itself when the provider says so. AnswerKinds, for NeedsYou, names the inbox kinds that linked people may answer with a button: " + String.Join(", ", InboxKindCatalog.All.Where(k => InboxKindCatalog.ForChat(k).Count > 0).Select(k => k.Name)) + ". None at first.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatLinkRequest>("The link", true)))
                .WithResponse(201, OpenApiJson.For<ChatLink>("The link")));

            app.Get("/api/v1/chat/links/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Chat.Links.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a chat link").WithDescription("One linked channel and its settings."), id)).WithResponse(200, OpenApiJson.For<ChatLink>("The link")));

            app.Put("/api/v1/chat/links/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatLinkRequest body = ReadBody<ChatLinkRequest>(req) ?? throw new ArgumentException("A JSON body is required.");
                return await _Chat.Links.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Change a chat link").WithDescription("A tenant admin's act from a signed-in session. A field left out is kept; the connection, the channel and the Kind do not change.")
                .WithRequestBody(OpenApiJson.BodyFor<ChatLinkRequest>("What changes", true)), id)).WithResponse(200, OpenApiJson.For<ChatLink>("The link")));

            app.Delete("/api/v1/chat/links/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                await _Chat.Links.DeleteAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                return new SuccessResult { Success = true };
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Delete a chat link").WithDescription("A tenant admin's act from a signed-in session. The channel is neither read nor posted in from then on. Conversations in Armada stay."), id))
                .WithResponse(200, OpenApiJson.For<SuccessResult>("Deleted")));

            app.Post("/api/v1/chat/links/{id}/test", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ChatPost post = await _Chat.Posts.TestAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 202;
                return post;
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Test a chat link").WithDescription("Posts a short test in the channel. Read the post with POST /api/v1/chat/posts/enumerate to see whether it arrived. A link for direct messages has no channel to post in. A tenant admin's act from a signed-in session."), id))
                .WithResponse(202, OpenApiJson.For<ChatPost>("The post, which waits to be sent")));
        }

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
            {
                req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                return new ApiErrorResponse
                {
                    Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                    Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                };
            }

            try
            {
                return await body(ctx).ConfigureAwait(false);
            }
            catch (JsonException ex)
            {
                req.Http.Response.StatusCode = 400;
                return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "The body is not valid JSON: " + ex.Message };
            }
            catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
            {
                return RouteErrorMapper.ToResponse(req, ex, 409);
            }
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api, string description)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", description));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly for a token or an employee's run"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }
    }
}
