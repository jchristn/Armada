namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net.Http;
    using System.Reflection;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using Armada.Server.WebSocket;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A write that names another record (a fleet, a captain, a secret) accepts only records the caller may see, and answers for
    /// another tenant's record as for one that does not exist (AG-11.3).
    /// </summary>
    public sealed class ReferenceIsolationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ReferenceIsolation";

        // Previews that answer 200 and say in the body, for both in the same words, that the record is not there.
        private static readonly HashSet<string> _Reports = new HashSet<string>(StringComparer.Ordinal)
        {
            "POST /employees/{id}/move/preview", "POST /executives/preview", "POST /secret-grants/preview",
            "POST /employees/{id}/retire/preview", "POST /employees/{id}/retune/preview", "POST /plans/fit/preview"
        };

        private E2ETenantUser? _B;
        private Dictionary<string, string> _Foreign = new Dictionary<string, string>(StringComparer.Ordinal);
        private Dictionary<string, string> _Own = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor of the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Records named in the body of a write (AG-11.3)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "rest", "Over REST, another tenant's record named in a body answers like one that does not exist", RestAsync, new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "every_field_is_known", "Every field of a write that names a record has a case here or a reason", EveryFieldIsKnownAsync, new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "own_and_stale", "The caller's own records are accepted, and so is an id that the changed record holds already", OwnAndStaleAsync, new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "new_mission_has_no_past", "A created mission takes no status, process or review from the request, so its cancel stops no process of the caller's choice", NewMissionAsync, new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "record_takes_its_own_secret", "A model endpoint and a vessel use only the secret Armada stored for them, whatever id the request names", OwnSecretAsync, new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "socket", "Over WebSocket, the commands answer in the same way", SocketAsync, new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "mcp", "Over MCP, the same for every argument that names a record", McpAsync, new List<string> { TestTags.Negative })
            });
        }

        #endregion

        #region Private-Methods

        private async Task RestAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            using HttpClient other = _B!.CreateSessionClient(fixture);
            List<string> problems = new List<string>();
            int asked = 0;
            foreach (ReferenceCase write in ReferenceCases.All)
            {
                foreach (KeyValuePair<string, string> field in write.Fields)
                {
                    asked++;
                    bool ignored = field.Value.StartsWith('!');
                    string id = _Foreign[field.Value.TrimStart('!')];
                    string foreign = await SendAsync(other, write, field.Key, id).ConfigureAwait(false);
                    string missing = await SendAsync(other, write, field.Key, Missing(id)).ConfigureAwait(false);
                    bool right = ignored ? !foreign.Contains("{id}", StringComparison.Ordinal) : foreign == missing && (foreign[0] == '4' || (_Reports.Contains(write.Method + " " + write.Path) && foreign.StartsWith("200 ", StringComparison.Ordinal)));
                    if (!right) problems.Add(write.Method + " " + write.Path + " " + field.Key + "\n  tenant A's  " + Short(foreign) + "\n  missing one " + Short(missing));
                }
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "writes that accept a record of another tenant, or tell it from a missing one, of " + asked);
        }

        private async Task McpAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            await _B!.UseHarnessTokenAsync(fixture).ConfigureAwait(false);
            using McpToolClient client = _B.CreateMcpClient(fixture);
            await client.InitializeAsync().ConfigureAwait(false);
            Dictionary<string, string> kinds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (ReferenceCase write in ReferenceCases.All)
                foreach (KeyValuePair<string, string> field in write.Fields)
                    if (!Char.IsDigit(field.Key[^1])) kinds.TryAdd(field.Key.Split('.')[^1], field.Value.TrimStart('!'));
            List<string> problems = new List<string>();
            int called = 0;
            foreach (McpRemoteTool tool in await client.ListEveryToolAsync().ConfigureAwait(false))
            {
                JsonObject? properties = String.IsNullOrEmpty(tool.InputSchemaJson) ? null : JsonNode.Parse(tool.InputSchemaJson)!["properties"] as JsonObject;
                if (properties == null) continue;
                foreach (string name in properties.Select(p => p.Key).Where(kinds.ContainsKey))
                {
                    string id = _Foreign[kinds[name]];
                    string foreign = await CallAsync(client, tool, name, id, kinds).ConfigureAwait(false);
                    string missing = await CallAsync(client, tool, name, Missing(id), kinds).ConfigureAwait(false);
                    called++;
                    if (foreign != missing && foreign.StartsWith("True ", StringComparison.Ordinal)) problems.Add(tool.Name + " " + name + "\n  tenant A's  " + Short(foreign) + "\n  missing one " + Short(missing));
                    if ((tool.Name.StartsWith("create_", StringComparison.Ordinal) || tool.Name.StartsWith("update_", StringComparison.Ordinal) || tool.Name.StartsWith("add_", StringComparison.Ordinal) || tool.Name == "dispatch") && foreign.StartsWith("False ", StringComparison.Ordinal) && foreign.Contains("{id}", StringComparison.Ordinal)) problems.Add(tool.Name + " " + name + " took it: " + Short(foreign));
                }
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "tools that accept a record of another tenant, or tell it from a missing one");
            AssertTrue(called > 300, "arguments asked: " + called);
        }

        private Task EveryFieldIsKnownAsync(CancellationToken token)
        {
            Dictionary<string, HashSet<string>> known = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (ReferenceCase write in ReferenceCases.All)
            {
                string key = write.Method + " /api/v1" + write.Path;
                if (!known.ContainsKey(key)) known[key] = new HashSet<string>(StringComparer.Ordinal);
                known[key].UnionWith(write.Fields.Keys.Select(f => Regex.Replace(f, "\\.\\d+", String.Empty)));
            }

            List<string> unknown = new List<string>();
            int fields = 0;
            foreach (ApiRestRoute route in ApiSurfaceFiles.LoadBaseline().Rest.Where(r => r.Method is "POST" or "PUT" or "PATCH" && !String.IsNullOrEmpty(r.RequestType) && !r.Route.EndsWith("/enumerate", StringComparison.Ordinal)))
            {
                Type? type = typeof(Vessel).Assembly.GetTypes().Concat(typeof(ArmadaServer).Assembly.GetTypes()).FirstOrDefault(t => t.Name == route.RequestType);
                if (type == null) continue;
                string key = route.Method + " " + route.Route;
                foreach (string field in IdFields(type, String.Empty, new HashSet<Type> { type }))
                {
                    fields++;
                    if (known.TryGetValue(key, out HashSet<string>? taken) && taken.Contains(field)) continue;
                    if (!ReferenceCases.Elsewhere.Any(e => Regex.IsMatch(key + " " + field, "^" + e.Key + "$"))) unknown.Add(key + " " + field);
                }
            }

            AssertEqual(String.Empty, String.Join("\n", unknown), "fields that name a record and that no case covers. Look the record up in the caller's scope, in the route or in BodyReferenceCatalog, and add the field to ReferenceCases");
            AssertTrue(fields > 400, "fields read: " + fields);
            return Task.CompletedTask;
        }

        private static List<string> IdFields(Type type, string prefix, HashSet<Type> outer)
        {
            List<string> found = new List<string>();
            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.SetMethod?.IsPublic == true && p.GetCustomAttribute<System.Text.Json.Serialization.JsonIgnoreAttribute>()?.Condition != System.Text.Json.Serialization.JsonIgnoreCondition.Always))
            {
                if (property.Name is "Id" or "TenantId" or "UserId") continue;
                Type value = property.PropertyType.IsGenericType ? property.PropertyType.GetGenericArguments()[^1] : property.PropertyType;
                if (value == typeof(string) && Regex.IsMatch(property.Name, "Ids?$")) found.Add(prefix + property.Name);
                if (value.IsClass && value.Namespace?.StartsWith("Armada.", StringComparison.Ordinal) == true && !outer.Contains(value))
                    found.AddRange(IdFields(value, prefix + property.Name + ".", new HashSet<Type>(outer) { value }));
            }

            return found;
        }

        private async Task OwnAndStaleAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            using HttpClient client = _B!.CreateSessionClient(fixture);
            ReferenceCase create = ReferenceCases.All.First(c => c.Method + c.Path == "POST/vessels");
            AssertTrue((await SendAsync(client, create, "FleetId", _Own["fleet"]).ConfigureAwait(false)).StartsWith("201 ", StringComparison.Ordinal), "a fleet of the caller");
            AssertTrue((await SendAsync(client, create, "fleetid", _Foreign["fleet"]).ConfigureAwait(false)).StartsWith("404 ", StringComparison.Ordinal), "the name of a field in any case");
            AssertTrue((await SendAsync(fixture.AuthClient, create, "DefaultPipelineId", _Foreign["pipeline"]).ConfigureAwait(false)).StartsWith("201 ", StringComparison.Ordinal), "a global administrator names any record");

            // The record that an incident names is deleted; the incident is still saved as it was read.
            string gone = "msn_isolation_gone00000000";
            using (DatabaseDriver db = Open(fixture))
            {
                Incident incident = (await db.Incidents.ReadAsync(_Own["incident"], null, token).ConfigureAwait(false))!;
                incident.MissionId = gone;
                await db.Incidents.UpdateAsync(incident, token).ConfigureAwait(false);
            }

            ReferenceCase update = ReferenceCases.All.First(c => c.Method + c.Path == "PUT/incidents/{id}");
            AssertTrue((await SendAsync(client, update, "MissionId", gone).ConfigureAwait(false)).StartsWith("200 ", StringComparison.Ordinal), "an id that the record holds already");
            AssertTrue((await SendAsync(client, update, "MissionId", Missing(gone)).ConfigureAwait(false)).StartsWith("404 ", StringComparison.Ordinal), "another one that does not exist");
        }

        private async Task NewMissionAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            using HttpClient client = _B!.CreateSessionClient(fixture);
            using Process bystander = Process.Start(OperatingSystem.IsWindows() ? new ProcessStartInfo("ping", "-n 60 127.0.0.1") { CreateNoWindow = true } : new ProcessStartInfo("sleep", "60"))!;
            try
            {
                string id = await PostAsync(client, "/api/v1/missions", new
                {
                    Title = "planted", Status = "Verifying", CaptainId = _Own["captain"], ProcessId = bystander.Id,
                    ReviewedByUserId = _B.UserId, ReviewedUtc = DateTime.UtcNow, LandingReleasedUtc = DateTime.UtcNow, LandingReleasedBy = "someone"
                }).ConfigureAwait(false);
                using HttpResponseMessage cancelled = await client.DeleteAsync("/api/v1/missions/" + id, token).ConfigureAwait(false);
                AssertTrue(cancelled.IsSuccessStatusCode, "cancel: " + (int)cancelled.StatusCode);
                AssertFalse(bystander.WaitForExit(2000), "a process that Armada did not start was stopped");
                using DatabaseDriver db = Open(fixture);
                Mission stored = (await db.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                AssertNull(stored.ProcessId, "process");
                AssertEqual(MissionStatusEnum.Cancelled, stored.Status, "status");
                AssertNull(stored.ReviewedByUserId, "reviewer");
                AssertNull(stored.ReviewedUtc, "review time");
                AssertNull(stored.LandingReleasedUtc, "landing release");
                AssertNull(stored.LandingReleasedBy, "who released the landing");
            }
            finally
            {
                if (!bystander.HasExited) bystander.Kill();
            }
        }

        private async Task OwnSecretAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            using HttpClient client = _B!.CreateSessionClient(fixture);
            using DatabaseDriver db = Open(fixture);
            foreach (string secret in new[] { _Own["secret"], _Foreign["secret"] })
            {
                string endpointId = await PostAsync(client, "/api/v1/model-endpoints", new { Name = "own-" + secret, BaseUrl = "https://example.invalid/", Model = "m", ApiKeySecretId = secret }).ConfigureAwait(false);
                AssertNull((await db.ModelEndpoints.ReadAsync(endpointId, token).ConfigureAwait(false))!.ApiKeySecretId, "model endpoint");
                string vesselId = await PostAsync(client, "/api/v1/vessels", new { Name = "own-" + secret, RepoUrl = "https://example.invalid/own.git", GitHubTokenSecretId = secret }).ConfigureAwait(false);
                AssertNull((await db.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false))!.GitHubTokenSecretId, "vessel");

                using HttpResponseMessage endpointGone = await client.DeleteAsync("/api/v1/model-endpoints/" + endpointId, token).ConfigureAwait(false);
                using HttpResponseMessage vesselGone = await client.DeleteAsync("/api/v1/vessels/" + vesselId, token).ConfigureAwait(false);
                AssertTrue(endpointGone.IsSuccessStatusCode && vesselGone.IsSuccessStatusCode, "deleted");
                AssertNotNull(await db.VaultSecrets.ReadByIdAsync(secret, token).ConfigureAwait(false), "the secret that the request named");
            }

            string record = await PostAsync(client, "/api/v1/model-endpoints", new { Name = "own-name", BaseUrl = "https://example.invalid/", Model = "m" }).ConfigureAwait(false);
            string name = "model-endpoint." + record + ".api-key";
            using HttpResponseMessage renamed = await client.PutAsync("/api/v1/secrets/" + _Own["secret"], Json(new { Name = name }), token).ConfigureAwait(false);
            AssertEqual(400, (int)renamed.StatusCode, "another secret takes the name of the endpoint's own");
            using HttpResponseMessage created = await client.PostAsync("/api/v1/secrets", Json(new { Name = name, Value = "made-up-value-1234" }), token).ConfigureAwait(false);
            AssertEqual(400, (int)created.StatusCode, "a new secret takes that name");
        }

        private static async Task<string> PostAsync(HttpClient client, string path, object body)
        {
            using HttpResponseMessage response = await client.PostAsync(path, Json(body)).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode, path + ": " + text);
            return JsonNode.Parse(text)!["Id"]!.GetValue<string>();
        }

        private static StringContent Json(object body)
        {
            return new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        }

        private async Task SocketAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            await SeedAsync(fixture).ConfigureAwait(false);
            TestAdmin session = await TestAdmin.SignInAsync(fixture.Server, _B!.TenantId, _B.UserId).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(fixture.RestPort, null, new Dictionary<string, string> { ["X-Token"] = session.Session }).ConfigureAwait(false);
            List<string> problems = new List<string>();
            int called = 0;
            // A command goes through the REST pipeline, so one field of each shows that the check is in front of it.
            foreach (ReferenceCase write in ReferenceCases.All.DistinctBy(c => c.Method + c.Path))
            {
                WebSocketCommandDescriptor? command = WebSocketSurface.Commands.FirstOrDefault(c => c.Method == write.Method && c.Route == "/api/v1" + write.Path);
                if (command == null) continue;
                foreach (KeyValuePair<string, string> field in write.Fields.Where(f => !f.Value.StartsWith('!')).Take(1))
                {
                    called++;
                    string id = _Foreign[field.Value];
                    string foreign = await CommandAsync(socket, command, write, field.Key, id, session.Elevation).ConfigureAwait(false);
                    string missing = await CommandAsync(socket, command, write, field.Key, Missing(id), session.Elevation).ConfigureAwait(false);
                    if (foreign != missing || (foreign[0] != '4' && !_Reports.Contains(write.Method + " " + write.Path))) problems.Add(command.Name + " " + field.Key + "\n  tenant A's  " + Short(foreign) + "\n  missing one " + Short(missing));
                }
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "commands that accept a record of another tenant, or tell it from a missing one");
            AssertTrue(called > 50, "commands asked: " + called);
        }

        private async Task<string> CommandAsync(WebSocketTestClient socket, WebSocketCommandDescriptor command, ReferenceCase write, string field, string id, string elevation)
        {
            Dictionary<string, object> data = new Dictionary<string, object> { ["elevation"] = elevation, ["data"] = Body(write, field, id) };
            if (command.PathParameters.Count > 0) data["path"] = command.PathParameters.ToDictionary(p => p, p => p == "n" ? "1" : p == command.PathParameters[0] ? _Own[RecordOf(write.Path)] : "x");
            CommandReplyFrame reply = await CommandReplyFrame.CallAsync(socket, command.Name, data).ConfigureAwait(false);
            return Plain(reply.StatusCode + " " + reply.Code + " " + reply.Error + " " + reply.Data?.ToJsonString(), id);
        }

        private async Task<string> CallAsync(McpToolClient client, McpRemoteTool tool, string argument, string id, Dictionary<string, string> kinds)
        {
            JsonObject schema = JsonNode.Parse(tool.InputSchemaJson!)!.AsObject();
            List<string> required = (schema["required"] as JsonArray)?.Select(r => r!.GetValue<string>()).ToList() ?? new List<string>();
            JsonObject arguments = new JsonObject();
            foreach (KeyValuePair<string, JsonNode?> property in schema["properties"]!.AsObject().Where(p => required.Contains(p.Key)))
            {
                string type = property.Value?["type"]?.ToJsonString() ?? String.Empty;
                if (kinds.TryGetValue(property.Key, out string? record)) arguments[property.Key] = _Own[record];
                else arguments[property.Key] = property.Value?["enum"] is JsonArray allowed ? allowed[0]!.DeepClone() : type switch { "\"integer\"" or "\"number\"" => 1, "\"boolean\"" => false, "\"array\"" => new JsonArray(), "\"object\"" => new JsonObject(), _ => property.Key.EndsWith("Url", StringComparison.Ordinal) ? "https://example.invalid/x.git" : "isolation" + Guid.NewGuid().ToString("N").Substring(0, 8) };
            }

            arguments[argument] = id;
            Armada.Runtimes.Mcp.McpToolCallResult result = await client.CallToolResultAsync(tool.Name, arguments.ToJsonString()).ConfigureAwait(false);
            return Plain(result.IsError + " " + result.Text, id);
        }

        private async Task SeedAsync(E2EServerFixture fixture)
        {
            if (_B != null) return;
            E2ETenantUser a = await E2ETenantUser.CreateAsync(fixture.AuthClient, "ref-a").ConfigureAwait(false);
            _B = await E2ETenantUser.CreateAsync(fixture.AuthClient, "ref-b").ConfigureAwait(false);
            using DatabaseDriver db = Open(fixture);
            _Foreign = await ReferenceSeed.CreateAsync(db, a.TenantId, a.UserId).ConfigureAwait(false);
            _Own = await ReferenceSeed.CreateAsync(db, _B.TenantId, _B.UserId).ConfigureAwait(false);
        }

        private async Task<string> SendAsync(HttpClient client, ReferenceCase write, string field, string id)
        {
            JsonObject body = Body(write, field, id);
            string path = write.Path.Replace("{n}", "1", StringComparison.Ordinal);
            if (path.Contains('{', StringComparison.Ordinal)) path = path.Replace(path.Substring(path.IndexOf('{')).Split('/')[0], _Own[RecordOf(write.Path)], StringComparison.Ordinal);
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(write.Method), "/api/v1" + path) { Content = new StringContent(body.ToJsonString(), System.Text.Encoding.UTF8, "application/json") };
            using HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);
            string answer = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return (int)response.StatusCode + " " + Plain(answer, id);
        }

        private JsonObject Body(ReferenceCase write, string field, string id)
        {
            string text = write.Body.Replace("$n", "isolation" + Guid.NewGuid().ToString("N").Substring(0, 8), StringComparison.Ordinal);
            foreach (KeyValuePair<string, string> own in _Own.OrderByDescending(r => r.Key.Length)) text = text.Replace("$" + own.Key, own.Value, StringComparison.Ordinal);
            JsonObject body = JsonNode.Parse(text)!.AsObject();
            Set(body, field.Split('.'), id);
            return body;
        }

        private static string Missing(string id)
        {
            return id.Substring(0, id.Length - 6) + "zzzzzz";
        }

        private static DatabaseDriver Open(E2EServerFixture fixture)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            return DatabaseDriverFactory.Create(fixture.Settings.Database, quiet);
        }

        private static string RecordOf(string path)
        {
            switch (path.Split('/')[1])
            {
                case "employees": return "employee";
                case "employee-templates": return "template";
                case "standing-orders": return "order";
                case "remote-employees": return "remote";
                case "runtime-logins": return "login";
                case "pipelines": return "pipelinename";
                case "memories": return "memory";
                case "registries": return "registry";
                case "cli-permissions": return "clipermission";
                case "vessels": return path.Contains("/batches/", StringComparison.Ordinal) ? "order" : "vessel";
                case "plans": return "mission";
                default: return path.Split('/')[1].TrimEnd('s').Replace("-", String.Empty, StringComparison.Ordinal);
            }
        }

        private static void Set(JsonNode at, string[] path, string value)
        {
            for (int i = 0; i < path.Length; i++)
            {
                bool last = i == path.Length - 1;
                JsonNode? next = last ? JsonValue.Create(value) : Int32.TryParse(path[i + 1], out int _) ? new JsonArray() : new JsonObject();
                if (at is JsonArray list)
                {
                    int place = Int32.Parse(path[i], System.Globalization.CultureInfo.InvariantCulture);
                    if (list.Count == place) list.Add(next);
                    else if (last) list[place] = next;
                    at = list[place]!;
                    continue;
                }

                JsonObject item = at.AsObject();
                if (last || item[path[i]] == null) item[path[i]] = next;
                if (path[i].EndsWith("Target", StringComparison.Ordinal) && !last) item[path[i]] = new JsonObject { ["Kind"] = path[i + 1] == "LoginId" ? "Login" : "Captain" };
                at = item[path[i]]!;
            }
        }

        private static string Plain(string answer, string id)
        {
            return Regex.Replace(answer.Replace(id, "{id}", StringComparison.Ordinal), "isolation[0-9a-f]{8}", "{name}");
        }

        private static string Short(string text)
        {
            return text.Length > 170 ? text.Substring(0, 170).Replace('\n', ' ') : text.Replace('\n', ' ');
        }

        #endregion
    }
}
