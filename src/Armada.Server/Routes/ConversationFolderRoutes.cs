namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for the folders of a person's conversations (/api/v1/conversation-folders/...) and for moving
    /// conversations between them (/api/v1/conversations/move). A caller sees and changes only their own; any other is 404.
    /// </summary>
    public class ConversationFolderRoutes
    {
        private static readonly JsonSerializerOptions _BodyJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly ConversationFolderService _Folders;
        private readonly IConversationRemover _Remover;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="folders">Folder service.</param>
        /// <param name="remover">Deletes the conversations of a deleted folder.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationFolderRoutes(ConversationFolderService folders, IConversationRemover remover)
        {
            _Folders = folders ?? throw new ArgumentNullException(nameof(folders));
            _Remover = remover ?? throw new ArgumentNullException(nameof(remover));
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Request authenticator.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            app.Post("/api/v1/conversation-folders/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return await _Folders.EnumerateAsync(ctx, Body<ConversationFolderEnumerateRequest>(req)).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Enumerate conversation folders")
                .WithDescription("Returns the caller's folders in tree order: each folder is followed by everything below it. EmployeeId keeps those of one executive. A folder tells its level (Depth), the conversations directly in it (ConversationCount) and totals of its whole branch. A folder is seen only by the person who made it.")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationFolderEnumerateRequest>("Paging and the executive", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ConversationFolder>>("A page of folders"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/conversation-folders", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    ConversationFolder folder = await _Folders.CreateAsync(ctx, Body<ConversationFolderCreateRequest>(req)).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return folder;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Create a conversation folder")
                .WithDescription("Creates a folder for the caller's conversations with one executive, at the top of its parent. Name is trimmed, 1 to 100 characters, and may repeat. EmployeeId is the executive of the parent, or the built-in one, when absent. Folders nest at most 5 levels deep, and one executive has at most 200 (409).")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationFolderCreateRequest>("Name, executive and parent folder", true))
                .WithResponse(201, OpenApiJson.For<ConversationFolder>("The created folder"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("FolderTooDeep or TooManyFolders")));

            app.Get("/api/v1/conversation-folders/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    ConversationFolder? folder = await _Folders.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                    if (folder == null) return NotFound(req);
                    return folder;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Read a conversation folder")
                .WithDescription("Returns one of the caller's folders with its counts.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Folder ID (cfl_ prefix)"))
                .WithResponse(200, OpenApiJson.For<ConversationFolder>("The folder"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/conversation-folders/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    ConversationFolder? folder = await _Folders.UpdateAsync(ctx, req.Parameters["id"], Body<ConversationFolderUpdateRequest>(req)).ConfigureAwait(false);
                    if (folder == null) return NotFound(req);
                    return folder;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Update a conversation folder")
                .WithDescription("Renames, collapses or expands, and moves a folder. Absent or null fields are unchanged. An empty ParentFolderId moves it to the top level. BeforeFolderId puts it in front of a folder with the same parent, and an empty one last; a new parent without it means the top. A folder cannot move into itself or its own branch, or deeper than 5 levels (409).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Folder ID (cfl_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<ConversationFolderUpdateRequest>("Fields to change", true))
                .WithResponse(200, OpenApiJson.For<ConversationFolder>("The updated folder"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("FolderCycle or FolderTooDeep")));

            app.Delete("/api/v1/conversation-folders/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    string? keep = QueryValueReader.Read(req.Query, "keepConversations");
                    bool keepConversations = false;
                    // A value that cannot be read must not fall back to deleting.
                    if (!String.IsNullOrEmpty(keep) && !Boolean.TryParse(keep, out keepConversations)) throw new ArgumentException("keepConversations must be true or false.");
                    ConversationFolderDeleteResult? result = await _Folders.DeleteAsync(ctx, req.Parameters["id"], keepConversations, _Remover).ConfigureAwait(false);
                    if (result == null) return NotFound(req);
                    return result;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Delete a conversation folder")
                .WithDescription("Deletes a folder with every folder below it and all conversations in them, pinned and archived ones included. Running turns are cancelled first; the work a conversation started is untouched. One request deletes at most 1000 conversations: send it again until Complete is true, or until it deletes nothing more. With keepConversations=true only this folder goes, and its conversations and subfolders move up one level (409 when the folder above would be too full).")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Folder ID (cfl_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("keepConversations", "true to delete only the folder and move what it holds up one level (default false)", false))
                .WithResponse(200, OpenApiJson.For<ConversationFolderDeleteResult>("What was deleted and what remains"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("FolderFull")));

            app.Post("/api/v1/conversations/move", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return await _Folders.MoveConversationsAsync(ctx, Body<ConversationMoveRequest>(req)).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Conversation folders")
                .WithSummary("Move conversations")
                .WithDescription("Puts up to 1000 of the caller's conversations in a folder of the same executive, changes their order in it, or takes them out. FolderId must be present; null or empty takes them out. They go to the top in the order given, in front of BeforeConversationId, or last when that is empty. All of them move, or none.")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationMoveRequest>("Conversations, folder and place", true))
                .WithResponse(200, OpenApiJson.For<ConversationMoveResult>("What moved"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("FolderFull")));
        }

        private static ApiErrorResponse? Deny(ApiRequest req, AuthContext ctx, IAuthorizationService authz)
        {
            if (authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return null;
            req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
            return new ApiErrorResponse
            {
                Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
            };
        }

        private static ApiErrorResponse NotFound(ApiRequest req)
        {
            req.Http.Response.StatusCode = 404;
            return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Folder not found" };
        }

        private static T? Body<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(body) ? null : JsonSerializer.Deserialize<T>(body, _BodyJsonOptions);
        }
    }
}
