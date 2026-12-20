namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;

    /// <summary>
    /// REST routes for the fixture battery: GET /api/v1/battery/packs, POST /api/v1/battery/runs,
    /// GET /api/v1/battery/runs (list), POST /api/v1/battery/runs/{id}/cancel, GET /api/v1/battery/runs/{id} and its paged results (GET .../results, POST .../results/enumerate). Rules live in <see cref="BatteryAccessService"/>, shared with MCP.
    /// </summary>
    public class BatteryRoutes
    {
        #region Private-Members

        private readonly BatteryAccessService _Service;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">Battery access service.</param>
        /// <param name="jsonOptions">JSON options for request bodies.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BatteryRoutes(BatteryAccessService service, JsonSerializerOptions jsonOptions)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            app.Get("/api/v1/battery/packs", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    PagedQuery query = new PagedQuery(100);
                    query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));
                    return _Service.ListPacks(ctx, query);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("List battery packs")
                .WithDescription("One page of fixture battery packs (each a fixture repository plus its tasks, defined as data in battery/<pack>/battery-pack.json), ordered by pack directory name (only the page's manifests are read), with each task's employee, grader and toolchain. Malformed packs are listed with valid false and their validation errors; only valid packs can run.")
                .WithPaging(100)
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryPackInfo>>("One page of packs"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/battery/packs/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    EnumerationQuery page = EnumerationRequestReader.Read(req, _JsonOptions);
                    return _Service.ListPacks(ctx, page);
                }
                catch (JsonException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = JsonValueErrorTranslator.Describe(ex).Message };
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Enumerate fixture battery packs")
                .WithDescription("One page of the fixture battery packs the Admiral found. The JSON body (EnumerationQuery) carries MaxResults (1-1000), Skip and ContinuationToken.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryPackInfo>>("One page"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/battery/packs/{packId}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)_Service.Packs.GetPack(ctx, req.Parameters["packId"]);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Get battery pack")
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithResponse(200, OpenApiJson.For<BatteryPackDetail>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Get("/api/v1/battery/packs/{packId}/files", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)_Service.Packs.ReadPackFile(ctx, req.Parameters["packId"], ReadPackPath(req));
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Read battery pack file")
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithParameter(OpenApiParameterMetadata.Query("path", "Relative path inside the pack", true, OpenApiSchemaMetadata.String()))
                .WithResponse(200, OpenApiJson.For<BatteryPackTextFile>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Post("/api/v1/battery/packs", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)await _Service.Packs.CreatePackAsync(ctx, ReadPackBody<BatteryPackEditRequest>(req), req.Http.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Create battery pack").WithDescription("Creates a server-wide pack with its manifest. Global admins. The toolchain probes, stage checks and grader commands of a manifest are stored commands." + HostCommandRule.StoreNote)
                .WithRequestBody(OpenApiJson.BodyFor<BatteryPackEditRequest>("Pack edit", true))
                .WithResponse(200, OpenApiJson.For<BatteryPackDetail>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes, PersonOnly, ElevationRequired or AccountHeld"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Put("/api/v1/battery/packs/{packId}/manifest", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)await _Service.Packs.UpdatePackManifestAsync(ctx, req.Parameters["packId"], ReadPackBody<BatteryPackEditRequest>(req).ManifestJson, req.Http.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Update battery pack manifest").WithDescription("Saves the manifest, even with validation errors. Global admins. The toolchain probes, stage checks and grader commands of a manifest are stored commands." + HostCommandRule.StoreNote)
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithRequestBody(OpenApiJson.BodyFor<BatteryPackEditRequest>("Pack edit", true))
                .WithResponse(200, OpenApiJson.For<BatteryPackDetail>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes, PersonOnly, ElevationRequired or AccountHeld"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Put("/api/v1/battery/packs/{packId}/files", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)await _Service.Packs.WritePackFileAsync(ctx, req.Parameters["packId"], ReadPackPath(req), ReadPackBody<BatteryPackTextFile>(req).Content, req.Http.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Write battery pack file").WithDescription("Creates or replaces a text file under fixture/ or tasks/. Global admins. In a pack whose manifest names a command, a file is held like a stored command, since that command may run it." + HostCommandRule.StoreNote)
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithParameter(OpenApiParameterMetadata.Query("path", "Relative path inside the pack", true, OpenApiSchemaMetadata.String()))
                .WithRequestBody(OpenApiJson.BodyFor<BatteryPackTextFile>("Pack edit", true))
                .WithResponse(200, OpenApiJson.For<BatteryPackDetail>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes, PersonOnly, ElevationRequired or AccountHeld"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Delete("/api/v1/battery/packs/{packId}/files", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)_Service.Packs.DeletePackFile(ctx, req.Parameters["packId"], ReadPackPath(req));
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Delete battery pack file")
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithParameter(OpenApiParameterMetadata.Query("path", "Relative path inside the pack", true, OpenApiSchemaMetadata.String()))
                .WithResponse(200, OpenApiJson.For<BatteryPackDetail>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Delete("/api/v1/battery/packs/{packId}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)_Service.Packs.DeletePack(ctx, req.Parameters["packId"]);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Delete battery pack")
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithResponse(200, OpenApiJson.For<BatteryPackDeleteResult>("The pack was deleted"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Post("/api/v1/battery/packs/{packId}/validate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return (object)_Service.Packs.ValidatePack(ctx, req.Parameters["packId"]);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag("Battery").WithSummary("Validate battery pack")
                .WithParameter(OpenApiParameterMetadata.Path("packId", "Pack directory slug"))
                .WithResponse(200, OpenApiJson.For<BatteryPackInfo>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Global admin required for writes"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Pack conflict")));

            app.Post("/api/v1/battery/runs", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    BatteryRunRequest? body = ReadBody(req);
                    BatteryRun run = await _Service.RunAsync(ctx, body).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return run;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Run the fixture battery")
                .WithDescription("Runs the named packs against a captain: before each task the fixture is reset, then the task is dispatched as a mission on the pack's fixture vessel under the built-in ModelEvaluation pipeline (pinned to the captain, landing mode None) and graded per its manifest. Returns the queued run at once; poll GET /api/v1/battery/runs/{id}. runCount defaults to 3 (1-10). With Pipeline (a pipeline name) and CaptainOverrides (a captain per employee, applied strictly), only Worker tasks run, each as a voyage through every stage of that pipeline graded on the final branch, which measures a mixed pipeline of models. A task whose toolchain the Harbor lacks is CouldNotRun, never Failed; rubric-graded tasks are PendingEvaluation with the raw output stored. The seed, sampling settings, battery version and configuration revision are recorded; battery missions never count in production stage outcomes. Global admins and tenant admins of the captain's tenant only (403 otherwise). 400 for no packs, an unknown or malformed pack, or a missing fixture vessel without createFixtureVessel.")
                .WithRequestBody(OpenApiJson.BodyFor<BatteryRunRequest>("Packs, captain, run count, seed, createFixtureVessel, and optionally a pipeline with per-employee captains", true))
                .WithResponse(201, OpenApiJson.For<BatteryRun>("The queued run"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not an admin"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/battery/reviewer-runs", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    string text = req.Http.Request.DataAsString;
                    ReviewerBatteryRequest? body = String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<ReviewerBatteryRequest>(text, _JsonOptions);
                    ReviewerBatteryResult result = await _Service.RunReviewersAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = result.Preview ? 200 : 201;
                    return result;
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Measure whether the reviewers catch defects")
                .WithDescription("Queues one battery run for each verifying employee on each captain it uses: its default captain, the captains its priorities name, and the captains in its track record. Each run reviews changes with seeded defects mixed with clean ones, and only the review tasks of the packs run. What each review found enters the employee's track record as its detection rate and false positive rate. Employees, CaptainIds and Packs narrow it; with none named it takes every verifying employee, the captains they use and the pack review. Preview true starts nothing and says which runs it would start. An employee that uses no captain by name is listed with SkippedReason. The runs use real captains and their model allowance, so nothing starts them but this call. Needs a global admin or a tenant admin.")
                .WithRequestBody(OpenApiJson.BodyFor<ReviewerBatteryRequest>("Employees, captains, packs, run count, createFixtureVessel and preview", false))
                .WithResponse(200, OpenApiJson.For<ReviewerBatteryResult>("What it would start"))
                .WithResponse(201, OpenApiJson.For<ReviewerBatteryResult>("The queued runs"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not an admin"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/battery/runs", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return await _Service.EnumerateRunsAsync(ctx, ReadRunQuery(req)).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("List battery runs")
                .WithDescription("One page of battery runs, newest first, without their per-task results. A global admin sees every tenant (tenantId filters); everyone else sees their own tenant. Captain sessions are refused. 400 for an unknown status or a non-numeric page value.")
                .WithParameter(OpenApiParameterMetadata.Query("tenantId", "Tenant filter (global admins only; ignored otherwise)", false))
                .WithParameter(OpenApiParameterMetadata.Query("captainId", "Captain filter (cpt_ prefix)", false))
                .WithParameter(OpenApiParameterMetadata.Query("status", "Queued, Running, Completed, Failed or Cancelled", false))
                .WithPaging(25)
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryRun>>("One page of runs"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/battery/runs/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return await _Service.EnumerateRunsAsync(ctx, ReadOptionalBody<BatteryRunQuery>(req) ?? new BatteryRunQuery()).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Enumerate battery runs")
                .WithDescription("The POST form of GET /api/v1/battery/runs: one page of battery runs, newest first, without their per-task results. The JSON body (BatteryRunQuery) carries TenantId (global admins only), CaptainId, Status, MaxResults (1-1000, default 25), Skip and ContinuationToken; an empty body returns the first page. Captain sessions are refused.")
                .WithRequestBody(OpenApiJson.BodyFor<BatteryRunQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryRun>>("One page of runs"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Post("/api/v1/battery/runs/{id}/cancel", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    BatteryRunCancelRequest body = ReadCancelBody(req);
                    return await _Service.CancelRunAsync(ctx, req.Parameters["id"], body.Reason).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Cancel a battery run")
                .WithDescription("Stops a run as a stopped Full Evaluate does: no further task is dispatched, the open mission is cancelled (releasing its dock and captain), and the run ends Cancelled with the finished results kept. Waits up to 10 seconds for the stop, then returns the run (Running while its open mission is still stopping; poll GET /api/v1/battery/runs/{id}). A run this Admiral is not executing but still recorded Queued or Running is marked Cancelled. A finished run is returned unchanged. The body (optional) carries a reason of at most 500 characters. Global admins and tenant admins of the run's tenant only (403 otherwise); 404 when the run does not exist or belongs to another tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Run ID (bat_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<BatteryRunCancelRequest>("Optional reason", false))
                .WithResponse(200, OpenApiJson.For<BatteryRun>("The run after the stop"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not an admin"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/battery/runs/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    return await _Service.GetRunAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Get a battery run")
                .WithDescription("The run with its provenance (seed, sampling settings, battery version, configuration revision) and outcome counts. The per-task results are not embedded: page them with GET /api/v1/battery/runs/{id}/results or POST /api/v1/battery/runs/{id}/results/enumerate. 404 when the run does not exist or belongs to another tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Run ID (bat_ prefix)"))
                .WithResponse(200, OpenApiJson.For<BatteryRun>("The run"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/battery/runs/{id}/results", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                    return await _Service.EnumerateResultsAsync(ctx, req.Parameters["id"], query).ConfigureAwait(false);
                }
                catch (JsonException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = JsonValueErrorTranslator.Describe(ex).Message };
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("List a battery run's results")
                .WithDescription("One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the grader's evidence and the captain's raw output), paged in the database. status filters by outcome; order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults 1-1000 (default 10). 404 when the run does not exist or belongs to another tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Run ID (bat_ prefix)"))
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("status", "Outcome filter: Passed, Failed, CouldNotRun or PendingEvaluation", false))
                .WithParameter(OpenApiParameterMetadata.Query("order", "CreatedDescending (default) or CreatedAscending", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryTaskResult>>("One page of results"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post<EnumerationQuery>("/api/v1/battery/runs/{id}/results/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                try
                {
                    EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                    return await _Service.EnumerateResultsAsync(ctx, req.Parameters["id"], query).ConfigureAwait(false);
                }
                catch (JsonException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = JsonValueErrorTranslator.Describe(ex).Message };
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex);
                }
            },
            api => api
                .WithTag("Battery")
                .WithSummary("Enumerate a battery run's results")
                .WithDescription("One page of the run's per-task results (Passed, Failed, CouldNotRun or PendingEvaluation, with the grader's evidence and the captain's raw output), paged in the database. status filters by outcome; order is CreatedDescending (default) or CreatedAscending, with the id as the tie-break. maxResults 1-1000 (default 10). 404 when the run does not exist or belongs to another tenant." + " The JSON body is an EnumerationQuery; querystring values override it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Run ID (bat_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging, order and outcome filter (Status)", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<BatteryTaskResult>>("One page of results"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private static string? ReadPackPath(ApiRequest req)
        {
            string? path = req.Query.GetValueOrDefault("path");
            return path == null ? null : Uri.UnescapeDataString(path.Replace("+", " "));
        }

        private T ReadPackBody<T>(ApiRequest req) where T : class
        {
            try
            {
                return JsonSerializer.Deserialize<T>(req.Http.Request.DataAsString ?? "", _JsonOptions)
                    ?? throw new ArgumentException("A request body is required.");
            }
            catch (JsonException ex) { throw new ArgumentException(JsonValueErrorTranslator.Describe(ex).Message, ex); }
        }

        private T? ReadOptionalBody<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString ?? "";
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(body, _JsonOptions);
            }
            catch (JsonException ex) { throw new ArgumentException(JsonValueErrorTranslator.Describe(ex).Message, ex); }
        }

        private static BatteryRunQuery ReadRunQuery(ApiRequest req)
        {
            BatteryRunQuery query = new BatteryRunQuery();
            query.TenantId = QueryValueReader.Read(req.Query, "tenantId");
            query.CaptainId = QueryValueReader.Read(req.Query, "captainId");
            string? status = QueryValueReader.Read(req.Query, "status");
            if (!String.IsNullOrWhiteSpace(status))
            {
                if (!Enum.TryParse(status.Trim(), true, out BatteryRunStatusEnum parsed) || !Enum.IsDefined(parsed))
                    throw new ArgumentException("status must be Queued, Running, Completed, Failed or Cancelled.");
                query.Status = parsed;
            }

            query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));

            return query;
        }

        private BatteryRunCancelRequest ReadCancelBody(ApiRequest req)
        {
            string body = req.Http.Request.DataAsString ?? String.Empty;
            if (String.IsNullOrWhiteSpace(body)) return new BatteryRunCancelRequest();
            try
            {
                return JsonSerializer.Deserialize<BatteryRunCancelRequest>(body, _JsonOptions) ?? new BatteryRunCancelRequest();
            }
            catch (JsonException ex)
            {
                throw new ArgumentException(JsonValueErrorTranslator.Describe(ex).Message, ex);
            }
        }

        private BatteryRunRequest? ReadBody(ApiRequest req)
        {
            string body = req.Http.Request.DataAsString ?? String.Empty;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<BatteryRunRequest>(body, _JsonOptions);
            }
            catch (JsonException ex)
            {
                throw new ArgumentException(JsonValueErrorTranslator.Describe(ex).Message, ex);
            }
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

        #endregion
    }
}
