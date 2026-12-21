namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Authorization;
    using Armada.Core.Errors;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Server.OpenApi;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.OpenApi;
    using Touchstone.Core;
    using WatsonWebserver.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The served OpenAPI document (AG-1.25): every body has a schema, operation ids and security are right, and what the
    /// server sends is what the document says.
    /// </summary>
    public sealed class OpenApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.OpenApi";
        private const string _Json = "application/json";

        // Voyage is set by the one place that makes these, and has no default to serialize.
        private static readonly HashSet<string> _EmptyInstanceLacksRequired = new HashSet<string>(StringComparer.Ordinal) { "VoyageCancelResult", "VoyageProgress" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("served_without_credential", "GET /openapi.json needs no credential and serves OpenAPI 3.1; /swagger serves the page", async (fx, token) =>
            {
                using (HttpResponseMessage answer = await fx.UnauthClient.GetAsync("/openapi.json", token).ConfigureAwait(false))
                {
                    AssertStatusCode(HttpStatusCode.OK, answer, "document");
                    AssertEqual(_Json, answer.Content.Headers.ContentType?.MediaType, "media type");
                    JsonObject document = JsonNode.Parse(await answer.Content.ReadAsStringAsync(token).ConfigureAwait(false))!.AsObject();
                    AssertTrue(Text(document["openapi"]).StartsWith("3.1.", StringComparison.Ordinal), "version " + Text(document["openapi"]));
                }

                using (HttpResponseMessage page = await fx.UnauthClient.GetAsync("/swagger", token).ConfigureAwait(false))
                {
                    AssertStatusCode(HttpStatusCode.OK, page, "swagger");
                }
            }));

            cases.Add(Case("every_declared_type_has_a_schema", "Each success answer and each body a route declares refers to a schema, and the generator could describe every type", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                JsonObject document = Document(fx);
                List<string> problems = new List<string>(fx.Server.OpenApiEndpoint.Composer.Components.Problems);
                foreach (KeyValuePair<string, JsonObject> operation in Operations(document))
                {
                    List<KeyValuePair<string, JsonNode?>> successes = operation.Value["responses"]!.AsObject().Where(r => r.Key[0] == '2').ToList();
                    if (successes.Count == 0) problems.Add(operation.Key + ": no success answer is declared");
                    foreach (KeyValuePair<string, JsonNode?> success in successes)
                    {
                        JsonObject? content = success.Value!["content"]?.AsObject();
                        if (content == null && success.Key != "204") problems.Add(operation.Key + " " + success.Key + ": no type is declared (OpenApiJson.For<T>)");
                        RequireSchema(content, operation.Key + " " + success.Key, problems);
                    }

                    if (operation.Value["requestBody"] is JsonObject body) RequireSchema(body["content"]?.AsObject(), operation.Key + " body", problems);
                }

                FindBareObjects(document["components"]!["schemas"], "schemas", problems);
                NoProblems(problems, "routes or types without a schema");
            }));

            cases.Add(Case("references_resolve", "Every $ref names a component, and every component name is safe for a generated class", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                JsonObject document = Document(fx);
                JsonObject schemas = document["components"]!["schemas"]!.AsObject();
                List<string> problems = new List<string>();
                foreach (string reference in References(document))
                {
                    string name = reference.Substring(reference.LastIndexOf('/') + 1);
                    if (!reference.StartsWith("#/components/schemas/", StringComparison.Ordinal) || !schemas.ContainsKey(name)) problems.Add(reference);
                }

                problems.AddRange(schemas.Select(s => s.Key).Where(name => !Regex.IsMatch(name, "^[A-Za-z][A-Za-z0-9]*$")));
                AssertTrue(schemas.Count > 500, "schemas: " + schemas.Count);
                NoProblems(problems, "references without a component, or unsafe names");
            }));

            cases.Add(Case("operation_ids_are_unique_and_stable", "Operation ids come from the method and the path, are unique, and keep the names a generated SDK uses", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                List<KeyValuePair<string, JsonObject>> operations = Operations(Document(fx));
                List<string> ids = operations.Select(o => Text(o.Value["operationId"])).ToList();
                AssertEqual(ids.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count(), "ids are unique, also when case is ignored");
                NoProblems(ids.Where(id => !Regex.IsMatch(id, "^[a-z][A-Za-z0-9]*$")).ToList(), "ids that are not plain identifiers");

                AssertEqual("getMissions", OpenApiOperationId.For("GET", "/api/v1/missions"), "list");
                AssertEqual("getMissionsById", OpenApiOperationId.For("GET", "/api/v1/missions/{id}"), "read");
                AssertEqual("getMissionsByIdCaptainSelection", OpenApiOperationId.For("GET", "/api/v1/missions/{id}/captain-selection"), "child");
                AssertEqual("postMissionsEnumerate", OpenApiOperationId.For("POST", "/api/v1/missions/enumerate"), "enumerate");
                foreach (KeyValuePair<string, JsonObject> operation in operations)
                {
                    string[] parts = operation.Key.Split(' ', 2);
                    AssertEqual(OpenApiOperationId.For(parts[0], parts[1]), Text(operation.Value["operationId"]), operation.Key);
                }
            }));

            cases.Add(Case("pages_hold_no_nulls", "The records of every page refer to their type and are not nullable", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                List<KeyValuePair<string, JsonNode?>> pages = Document(fx)["components"]!["schemas"]!.AsObject().Where(s => s.Key.StartsWith("EnumerationResultOf", StringComparison.Ordinal)).ToList();
                AssertTrue(pages.Count > 40, "page types: " + pages.Count);
                NoProblems(pages.Where(p => p.Value!["properties"]!["Objects"]!["items"]!["$ref"] == null).Select(p => p.Key).ToList(), "pages whose records may be null");
            }));

            cases.Add(Case("query_parameters_have_their_types", "Page sizes, counts and flags are not strings, and every list that is read with GET declares its page and honours it", async (fx, token) =>
            {
                JsonObject document = Document(fx);
                List<string> problems = new List<string>();
                int lists = 0;
                foreach (KeyValuePair<string, JsonObject> operation in Operations(document))
                {
                    List<JsonObject> query = (operation.Value["parameters"] as JsonArray ?? new JsonArray()).Select(p => p!.AsObject()).Where(p => Text(p["in"]) == "query").ToList();
                    problems.AddRange(query.Where(p => OpenApiQueryParameters.Types.ContainsKey(Text(p["name"])) && Text(p["schema"]!["type"]) == "string").Select(p => operation.Key + ": " + Text(p["name"]) + " is a string"));
                    string answer = Text(operation.Value["responses"]?["200"]?["content"]?[_Json]?["schema"]?["$ref"]);
                    if (!operation.Key.StartsWith("GET ", StringComparison.Ordinal) || !answer.Contains("/EnumerationResultOf", StringComparison.Ordinal)) continue;

                    lists++;
                    foreach (string name in new string[] { OpenApiPaging.MaxResults, OpenApiPaging.Skip, OpenApiPaging.ContinuationToken })
                    {
                        if (query.Count(p => Text(p["name"]) == name) != 1) problems.Add(operation.Key + ": " + name + " is not declared once");
                    }

                    if (operation.Key.Contains('{', StringComparison.Ordinal)) continue;
                    string path = operation.Key.Substring("GET ".Length) + "?maxResults=3&skip=3";
                    using (HttpResponseMessage page = await fx.AuthClient.GetAsync(path, token).ConfigureAwait(false))
                    {
                        AssertStatusCode(HttpStatusCode.OK, page, path);
                        JsonObject body = JsonNode.Parse(await page.Content.ReadAsStringAsync(token).ConfigureAwait(false))!.AsObject();
                        if (Text(body["MaxResults"]) != "3") problems.Add(path + " answered with page size " + Text(body["MaxResults"]));
                    }
                }

                AssertTrue(lists > 40, "lists read with GET: " + lists);
                NoProblems(problems, "query parameters with the wrong declaration");
            }));

            cases.Add(Case("security_follows_the_authorization_registry", "The bearer and session schemes are declared, and a route needs one of them exactly when the registry asks for a caller", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                JsonObject document = Document(fx);
                JsonObject schemes = document["components"]!["securitySchemes"]!.AsObject();
                AssertEqual("http", Text(schemes["Bearer"]!["type"]), "bearer type");
                AssertEqual("bearer", Text(schemes["Bearer"]!["scheme"]), "bearer scheme");
                AssertEqual("X-Token", Text(schemes["Session"]!["name"]), "session header");
                AssertFalse(schemes.ContainsKey("ApiKey"), "no API key");

                List<string> problems = new List<string>();
                foreach (KeyValuePair<string, JsonObject> operation in Operations(document).Where(o => o.Key.Contains("/api/v1/", StringComparison.Ordinal)))
                {
                    string[] parts = operation.Key.Split(' ', 2);
                    bool found = RouteAuthorizationRegistry.TryGetByTemplate(parts[0], parts[1], out AuthorizationRequirement? requirement);
                    bool open = found && requirement!.Level == PermissionLevel.NoAuthRequired;
                    string declared = String.Join(",", operation.Value["security"]!.AsArray().Select(s => s!.AsObject().Single().Key));
                    if (declared != (open ? "" : "Bearer,Session")) problems.Add(operation.Key + ": " + declared);
                    if (!open && (!operation.Value["responses"]!.AsObject().ContainsKey("401") || !operation.Value["responses"]!.AsObject().ContainsKey("403"))) problems.Add(operation.Key + ": 401 or 403 is missing");
                }

                NoProblems(problems, "routes with the wrong security");
            }));

            cases.Add(Case("error_body_lists_the_codes", "Every route has the error body, and its Code lists the registered codes a request can get", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                JsonObject document = Document(fx);
                foreach (KeyValuePair<string, JsonObject> operation in Operations(document))
                {
                    AssertEqual("#/components/schemas/ApiErrorResponse", Text(operation.Value["responses"]?["default"]?["content"]?[_Json]?["schema"]?["$ref"]), operation.Key + " default answer");
                }

                JsonArray codes = document["components"]!["schemas"]!["ErrorCode"]!["enum"]!.AsArray();
                List<string> listed = codes.Select(Text).ToList();
                foreach (string code in new string[] { "Removed", "DuplicateEntity", "CollectionLimitExceeded", "SettingsRevisionConflict" })
                {
                    AssertTrue(listed.Contains(code), code + " is listed");
                }

                NoProblems(listed.Where(code => ErrorCodeRegistry.Find(code) == null).ToList(), "codes that are not registered");
            }));

            cases.Add(Case("schemas_match_the_serializer", "An instance of every answer type, empty and filled, serialized as the server does it, matches its schema", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                OpenApiAnswerChecker checker = OpenApiAnswerHandler.CheckerFor(fx.Server);
                DefaultSerializationHelper serializer = new DefaultSerializationHelper();
                List<string> problems = new List<string>();
                int compared = 0;
                foreach (KeyValuePair<Type, string> component in fx.Server.OpenApiEndpoint.Composer.Components.ResponseComponents.Where(c => !c.Key.IsEnum && c.Value != OpenApiErrorSchemas.ErrorBody))
                {
                    object? empty = _EmptyInstanceLacksRequired.Contains(component.Value) ? null : OpenApiSampleFactory.Empty(component.Key);
                    foreach (object? instance in new object?[] { empty, OpenApiSampleFactory.Filled(component.Key) })
                    {
                        if (instance == null) continue;
                        compared++;
                        JsonNode? value = JsonNode.Parse(serializer.SerializeJson(instance, false));
                        problems.AddRange(checker.CheckValue(value, OpenApiComponentSchemas.Reference(component.Value)).Select(p => component.Value + " " + p));
                    }
                }

                AssertTrue(compared > 1000, "instances compared: " + compared);
                NoProblems(problems.Distinct().ToList(), "types whose JSON does not match the schema");
            }));

            cases.Add(Case("checker_finds_differences", "The checker reports an undeclared property, a missing one, a wrong type, a wrong enum name, an undeclared status and an unexpected body", async (fx, token) =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                OpenApiAnswerChecker checker = OpenApiAnswerHandler.CheckerFor(fx.Server);
                string good = new DefaultSerializationHelper().SerializeJson(new Fleet { Name = "f" }, false);
                JsonObject extra = JsonNode.Parse(good)!.AsObject();
                extra["Extra"] = 1;
                JsonObject missing = JsonNode.Parse(good)!.AsObject();
                missing.Remove("Name");
                JsonObject wrong = JsonNode.Parse(good)!.AsObject();
                wrong["Active"] = "yes";
                JsonObject captain = JsonNode.Parse(new DefaultSerializationHelper().SerializeJson(new Captain("c"), false))!.AsObject();
                captain["State"] = "Asleep";

                AssertEqual(0, Errors(checker, "POST", "/api/v1/fleets", 201, good), "right answer");
                AssertEqual(1, Errors(checker, "POST", "/api/v1/fleets", 201, extra.ToJsonString()), "undeclared property");
                AssertEqual(1, Errors(checker, "POST", "/api/v1/fleets", 201, missing.ToJsonString()), "missing property");
                AssertEqual(1, Errors(checker, "POST", "/api/v1/fleets", 201, wrong.ToJsonString()), "wrong type");
                AssertEqual(1, Errors(checker, "GET", "/api/v1/captains/{id}", 200, captain.ToJsonString()), "wrong enum name");
                AssertEqual(1, Errors(checker, "POST", "/api/v1/fleets", 202, good), "undeclared status");
                AssertEqual(1, Errors(checker, "GET", "/api/v1/none", 200, good), "unknown route");
            }));

            cases.Add(Case("live_answers_match", "Every route of a seeded server answers as the document says, apart from the listed ones that are not called here", async (fx, token) =>
            {
                OpenApiRouteTour tour = new OpenApiRouteTour(fx.AuthClient);
                await SeedAsync(fx, tour).ConfigureAwait(false);
                List<string> operations = Operations(Document(fx)).Select(o => o.Key).Where(o => o.Contains("/api/v1/", StringComparison.Ordinal)).ToList();
                HashSet<string> except = OpenApiRoutesNotToured.Operations();

                foreach (OpenApiRouteStep step in OpenApiRouteSteps.Writes) await tour.RunAsync(step, token).ConfigureAwait(false);
                await MuxAsync(fx, tour, token).ConfigureAwait(false);
                await tour.ReadAllAsync(operations, except, token).ConfigureAwait(false);
                foreach (OpenApiRouteStep step in OpenApiRouteSteps.Removals) await tour.RunAsync(step, token).ConfigureAwait(false);

                NoProblems(tour.Failures, "calls that failed or whose answer does not match");
                NoProblems(operations.Where(o => !tour.Answered.Contains(o) && !except.Contains(o)).ToList(),
                    "routes neither called nor listed (add a step to OpenApiRouteSteps, or a reason to OpenApiRoutesNotToured)");
                NoProblems(except.Where(o => tour.Answered.Contains(o) || !operations.Contains(o)).ToList(), "entries of OpenApiRoutesNotToured that are called, or name no route");
                List<string> listed = OpenApiRoutesNotToured.ByReason.Values.SelectMany(routes => routes).ToList();
                NoProblems(OpenApiRoutesNotToured.ReachedByNoSuite.Values.SelectMany(routes => routes).Except(listed).ToList(), "entries of ReachedByNoSuite that ByReason does not have");
            }));

            return new TestSuiteDescriptor(SuiteId, "OpenAPI document", cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<E2EServerFixture, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                await body(fx, token).ConfigureAwait(false);
            });
        }

        // The machine that runs the tests may have no mux, or somebody's own, so a Harbor with a stand-in answers for it.
        private static async Task MuxAsync(E2EServerFixture fx, OpenApiRouteTour tour, CancellationToken token)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            HookedHostCommands mux = new HookedHostCommands((request, _) => Task.FromResult(new HostCommandResult
            {
                ExitCode = 0,
                StandardOutput = "{\"contractVersion\":1,\"success\":true,\"endpoints\":[{\"name\":\"tour\"}]}"
            }));
            using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(fx.Server.HarborConnections, "hbr_tour_mux", Armada.Core.Constants.DefaultTenantId, null,
                new AgentRuntimeFactory(logging), new[] { "Mux" }, logging, mux).ConfigureAwait(false);
            await tour.RunAsync(new OpenApiRouteStep("GET", "runtimes/mux/endpoints?harborId=" + harbor.HarborId), token).ConfigureAwait(false);
            await tour.RunAsync(new OpenApiRouteStep("POST", "runtimes/mux/endpoints/enumerate?harborId=" + harbor.HarborId, "{}"), token).ConfigureAwait(false);
        }

        private static async Task SeedAsync(E2EServerFixture fx, OpenApiRouteTour tour)
        {
            using (ArmadaClient admin = LiveServerSetup.Admin(fx))
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admin, "tour").ConfigureAwait(false);
                LiveServerSetup.Git(null, out string _, "--git-dir", setup.BarePath, "branch", "tour");
                LiveServerSetup.Git(setup.WorkingDirectory, out string _, "branch", "tour");
                tour.Values["vessels"] = setup.Vessel.Id;
                tour.Values["fleets"] = setup.Vessel.FleetId!;
                tour.Values["bare"] = setup.BarePath;
                tour.Values["checkout"] = setup.WorkingDirectory;
            }

            Armada.Core.Models.ScratchWorkspace scratch = new Armada.Core.Models.ScratchWorkspace { TenantId = Armada.Core.Constants.DefaultTenantId, UserId = Armada.Core.Constants.DefaultUserId, Status = Armada.Core.Enums.ScratchWorkspaceStatusEnum.Ready };
            scratch.Path = System.IO.Path.Combine(fx.Server.Components.Settings.DataDirectory, "scratch", scratch.Id);
            System.IO.Directory.CreateDirectory(scratch.Path);
            await fx.Server.Components.Database.ScratchWorkspaces.CreateAsync(scratch).ConfigureAwait(false);
            tour.Values["scratch-workspaces"] = scratch.Id;
            tour.Values["scratch"] = scratch.Id;
            tour.Values["insights"] = "people";
            tour.Values["manifests"] = "Slack";

            Armada.Core.Models.OutwardPost post = new Armada.Core.Models.OutwardPost { TenantId = Armada.Core.Constants.DefaultTenantId, UserId = Armada.Core.Constants.DefaultUserId, VesselId = tour.Values["vessels"], Channel = "github:tour/tour/issues", Target = "1", Text = "tour" };
            await fx.Server.Components.Database.OutwardPosts.CreateAsync(post).ConfigureAwait(false);
            tour.Values["outward-posts"] = post.Id;
            Armada.Core.Models.Propagation propagation = new Armada.Core.Models.Propagation { TenantId = post.TenantId, UserId = post.UserId, ReleaseId = "rel_tour", SourceVesselId = tour.Values["vessels"], SourceVesselName = "tour", CauseLineageId = "lin_tour", RootLineageId = "lin_tour" };
            await fx.Server.Components.Database.Propagations.TryCreateAsync(propagation).ConfigureAwait(false);
            tour.Values["propagations"] = propagation.Id;

            tour.Values["now"] = DateTime.UtcNow.AddMinutes(-5).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            tour.Values["yesterday"] = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            tour.Values["overrides"] = nameof(Armada.Core.Enums.VesselHealthCriterionEnum.Branches);
            tour.Values["employee-preview"] = "Worker";
            tour.Values["evaluation-sets"] = "tour-pack";
        }

        private static int Errors(OpenApiAnswerChecker checker, string method, string template, int status, string body)
        {
            return checker.Check(method, template, status, _Json, body).Count;
        }

        private static JsonObject Document(E2EServerFixture fx)
        {
            return JsonNode.Parse(fx.Server.OpenApiEndpoint.Document)!.AsObject();
        }

        /// <summary>Key: "GET /api/v1/fleets/{id}".</summary>
        private static List<KeyValuePair<string, JsonObject>> Operations(JsonObject document)
        {
            return document["paths"]!.AsObject()
                .SelectMany(path => path.Value!.AsObject().Select(method => new KeyValuePair<string, JsonObject>(method.Key.ToUpperInvariant() + " " + path.Key, method.Value!.AsObject())))
                .ToList();
        }

        private static void RequireSchema(JsonObject? content, string where, List<string> problems)
        {
            if (content == null) return;
            foreach (KeyValuePair<string, JsonNode?> media in content)
            {
                JsonObject? schema = media.Value?["schema"] as JsonObject;
                if (schema == null || schema.Count == 0) problems.Add(where + ": " + media.Key + " has no schema");
                else if (media.Key == _Json && !schema.ContainsKey("$ref") && !schema.ContainsKey("anyOf") && Text(schema["type"]) == "object" && where != "GET /openapi.json 200") problems.Add(where + ": the type is a bare object");
            }
        }

        /// <summary>An empty schema says nothing, so a property of it would be untyped in a generated client.</summary>
        private static void FindBareObjects(JsonNode? node, string path, List<string> problems)
        {
            if (node is JsonArray list)
            {
                foreach (JsonNode? item in list) FindBareObjects(item, path, problems);
            }
            else if (node is JsonObject value)
            {
                if (value["properties"] is JsonObject properties)
                {
                    foreach (KeyValuePair<string, JsonNode?> property in properties)
                    {
                        if (property.Value is JsonObject schema && schema.Count == 0) problems.Add(path + "." + property.Key + ": no type");
                    }
                }

                foreach (KeyValuePair<string, JsonNode?> child in value) FindBareObjects(child.Value, path + "." + child.Key, problems);
            }
        }

        private static List<string> References(JsonNode? node)
        {
            List<string> result = new List<string>();
            if (node is JsonArray list)
            {
                foreach (JsonNode? item in list) result.AddRange(References(item));
            }
            else if (node is JsonObject value)
            {
                foreach (KeyValuePair<string, JsonNode?> child in value)
                {
                    if (child.Key == "$ref" && child.Value is JsonValue) result.Add(Text(child.Value));
                    else result.AddRange(References(child.Value));
                }
            }

            return result;
        }

        private static string Text(JsonNode? node)
        {
            return node is JsonValue ? node.ToString() : "";
        }

        private static void NoProblems(List<string> problems, string what)
        {
            AssertTrue(problems.Count == 0, problems.Count + " " + what + ":" + Environment.NewLine + String.Join(Environment.NewLine, problems.Take(60)));
        }

        #endregion
    }
}
