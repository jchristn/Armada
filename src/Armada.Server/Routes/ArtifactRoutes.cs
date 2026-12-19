namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of artifacts (AG-6.9): outputs that are not commits. A run uploads and downloads with its run token
    /// (<see cref="RunTokenRoutes"/>), also from a Harbor, so no file crosses the Harbor link.
    /// </summary>
    public sealed class ArtifactRoutes
    {
        #region Private-Members

        private const string _Tag = "Artifacts";
        private readonly ArtifactService _Artifacts;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="artifacts">Artifact service.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ArtifactRoutes(ArtifactService artifacts, JsonSerializerOptions json)
        {
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object?>>, Task<object?>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                    return caller.IsAuthenticated
                        ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                        : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
                try
                {
                    return await handler(caller).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            };

            app.Get("/api/v1/artifacts", req => authorized(req, async caller => await _Artifacts.EnumerateAsync(caller, PageOf(req), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("List artifacts").WithDescription("One page of artifacts without their bytes, newest first. Filters: missionId (made by or attached to the mission), employee (an employee id), lineageId, conversationId (stored by or given to one of its turns), createdAfter, createdBefore. A run sees its own mission's and lineage's.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<Artifact>>("One page")));

            app.Post("/api/v1/artifacts/enumerate", req => authorized(req, async caller => await _Artifacts.EnumerateAsync(caller, EnumerationRequestReader.Read(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate artifacts").WithDescription("The list as a POST: paging and the same filters come from the JSON body (EnumerationQuery) or the querystring.").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Artifact>>("One page")));

            app.Post("/api/v1/artifacts", req => authorized(req, async caller =>
                {
                    Artifact artifact = await _Artifacts.PutAsync(caller, ReadUpload(req), req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return artifact;
                }),
                api => api.WithTag(_Tag).WithSummary("Upload an artifact").WithDescription("Stores a file. Send multipart/form-data with the part file (its file name and content type are used) and the optional fields Name, MediaType, MissionId, AttachTo, AttachToId and RetentionDays, or the same fields as JSON with Text or ContentBase64. The content is scanned by the redactor: a hit is 400 SecretInContent with the rule. A size limit (artifact, lineage, or the tenant's storage entitlement) is 409 StorageLimitExceeded. A run uploads with its run token, for its own mission.")
                    .WithRequestBody(UploadBody())
                    .WithResponse(201, OpenApiJson.For<Artifact>("The stored artifact")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/artifacts/{id}", req => authorized(req, async caller =>
                    (object?)await _Artifacts.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? NotFound(req)),
                api => api.WithTag(_Tag).WithSummary("Get an artifact").WithDescription("The artifact's record and what it is attached to, without its bytes.").WithParameter(OpenApiParameterMetadata.Path("id", "Artifact ID (atf_ prefix)")).WithResponse(200, OpenApiJson.For<Artifact>("The artifact")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/artifacts/{id}/content", req => authorized(req, async caller =>
                {
                    ArtifactContent? content = await _Artifacts.ReadContentAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                    if (content == null) return NotFound(req);

                    // Content an agent wrote is never shown as a page of this origin: it downloads, and its type is not guessed.
                    req.Http.Response.StatusCode = 200;
                    req.Http.Response.ContentType = content.Artifact.MediaType;
                    req.Http.Response.Headers.Add("Content-Disposition", "attachment; filename=\"" + SafeFileName(content.Artifact.Name) + "\"; filename*=UTF-8''" + Uri.EscapeDataString(content.Artifact.Name));
                    req.Http.Response.Headers.Add("X-Content-Type-Options", "nosniff");
                    req.Http.Response.Headers.Add("Content-Security-Policy", "sandbox; default-src 'none'");
                    await req.Http.Response.Send(content.Data).ConfigureAwait(false);
                    return null;
                }),
                api => api.WithTag(_Tag).WithSummary("Download an artifact").WithDescription("The bytes, as an attachment with the artifact's media type.").WithParameter(OpenApiParameterMetadata.Path("id", "Artifact ID (atf_ prefix)")).WithResponse(200, OpenApiResponses.File("The bytes, with the artifact's media type", "*/*")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/artifacts/{id}/attachments", req => authorized(req, async caller =>
                {
                    ArtifactAttachRequest? body = ReadJson<ArtifactAttachRequest>(req);
                    if (body == null || !body.Kind.HasValue || String.IsNullOrWhiteSpace(body.TargetId)) return Error(req, 400, ApiResultEnum.BadRequest, "Kind and TargetId are required");
                    return await _Artifacts.AttachAsync(caller, RouteParameters.Get(req, "id"), body.Kind.Value, body.TargetId, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Attach an artifact").WithDescription("Attaches the artifact to a Mission, Turn, Report, Finding or A2AFilePart. Attaching it again changes nothing. A mission receives its artifacts by reference in its instructions.").WithParameter(OpenApiParameterMetadata.Path("id", "Artifact ID (atf_ prefix)")).WithRequestBody(OpenApiJson.BodyFor<ArtifactAttachRequest>("What to attach it to", true)).WithResponse(200, OpenApiJson.For<Artifact>("The artifact with its attachments")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/artifacts/{id}", req => authorized(req, async caller =>
                {
                    if (!await _Artifacts.DeleteAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)) return NotFound(req);
                    req.Http.Response.StatusCode = 204;
                    return null;
                }),
                api => api.WithTag(_Tag).WithSummary("Delete an artifact").WithDescription("Deletes the record and the bytes. The person who stored it or an administrator; never a run.").WithParameter(OpenApiParameterMetadata.Path("id", "Artifact ID (atf_ prefix)")).WithResponse(204, OpenApiResponseMetadata.NoContent()).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private ArtifactPutRequest ReadUpload(ApiRequest req)
        {
            string? contentType = req.Http.Request.ContentType;
            if (!MultipartFormReader.IsMultipart(contentType))
                return ReadJson<ArtifactPutRequest>(req) ?? throw new ArgumentException("Send multipart/form-data with a file part, or a JSON body with Name and Text or ContentBase64.");

            List<MultipartFormPart> parts = MultipartFormReader.Read(contentType!, req.Http.Request.DataAsBytes);
            MultipartFormPart file = parts.FirstOrDefault(p => String.Equals(p.Name, "file", StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("The multipart body has no part named file.");
            Func<string, string?> field = name =>
            {
                MultipartFormPart? part = parts.FirstOrDefault(p => p.FileName == null && String.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
                string? value = part == null ? null : Encoding.UTF8.GetString(part.Data).Trim();
                return String.IsNullOrEmpty(value) ? null : value;
            };
            ArtifactPutRequest upload = new ArtifactPutRequest
            {
                Name = field("Name") ?? file.FileName,
                MediaType = field("MediaType") ?? (String.Equals(file.ContentType, "application/octet-stream", StringComparison.OrdinalIgnoreCase) ? null : file.ContentType),
                ContentBase64 = Convert.ToBase64String(file.Data),
                MissionId = field("MissionId"),
                AttachToId = field("AttachToId")
            };
            if (file.Data.Length == 0)
            {
                upload.ContentBase64 = null;
                upload.Text = "";
            }

            string? attachTo = field("AttachTo");
            if (attachTo != null)
            {
                if (!EnumNames.TryParse(attachTo, true, out ArtifactAttachmentKindEnum kind)) throw new ArgumentException("Invalid AttachTo: " + attachTo);
                upload.AttachTo = kind;
            }

            string? retention = field("RetentionDays");
            if (retention != null)
            {
                if (!Int32.TryParse(retention, NumberStyles.Integer, CultureInfo.InvariantCulture, out int days)) throw new ArgumentException("RetentionDays must be an integer.");
                upload.RetentionDays = days;
            }

            return upload;
        }

        private static OpenApiRequestBodyMetadata UploadBody()
        {
            OpenApiRequestBodyMetadata body = OpenApiJson.BodyFor<ArtifactPutRequest>("The artifact", true);
            foreach (KeyValuePair<string, OpenApiMediaTypeMetadata> form in OpenApiResponses.FileForm("The artifact", "file", "Name", "MediaType", "MissionId", "AttachTo", "AttachToId", "RetentionDays").Content)
                body.Content[form.Key] = form.Value;
            return body;
        }

        private static string SafeFileName(string name)
        {
            StringBuilder safe = new StringBuilder();
            foreach (char c in name) safe.Append(c < ' ' || c > '~' || c == '"' || c == '\\' || c == '/' ? '_' : c);
            return safe.ToString();
        }

        private static ApiErrorResponse NotFound(ApiRequest req)
        {
            return Error(req, 404, ApiResultEnum.NotFound, "Artifact not found");
        }

        private T? ReadJson<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(body, _Json);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("The JSON body is not valid: " + ex.Message, ex);
            }
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private static EnumerationQuery PageOf(ApiRequest req)
        {
            EnumerationQuery query = new EnumerationQuery();
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        #endregion
    }
}
