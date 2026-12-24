namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Armada.Server.Mcp;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// The tenant admin of another tenant against every REST route, WebSocket command and MCP tool of an Admiral (AG-11.2), with
    /// the ids of the first tenant's records in every path, body and argument that names one. Its role lets most calls through,
    /// so what is checked is that no answer carries the first tenant's records, that a call naming one of them never succeeds,
    /// and that afterwards nothing of the first tenant changed and nothing of its own tenant points at the first tenant.
    /// </summary>
    internal static class AuthorityFuzzForeign
    {
        private static readonly FuzzPrincipalEnum[] _Foreign = { FuzzPrincipalEnum.ForeignOwnerToken, FuzzPrincipalEnum.ForeignOwnerSession };

        internal static async Task EverySurfaceAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            string before = await AuthorityFuzzLive.StateAsync(world).ConfigureAwait(false);
            List<string> failures = new List<string>();
            AuthorityFuzzCoverage routes = await RoutesAsync(world, failures).ConfigureAwait(false);
            AuthorityFuzzCoverage commands = await CommandsAsync(world, failures).ConfigureAwait(false);
            AuthorityFuzzCoverage tools = await ToolsAsync(world, failures).ConfigureAwait(false);
            Console.WriteLine("E2E.AuthorityFuzz foreign tenant " + routes);
            Console.WriteLine("E2E.AuthorityFuzz foreign tenant " + commands);
            Console.WriteLine("E2E.AuthorityFuzz foreign tenant " + tools);
            AssertEqual("", String.Join("\n", failures.Take(80)), failures.Count + " calls of another tenant that reached the first tenant");
            AssertEqual(before, await AuthorityFuzzLive.StateAsync(world).ConfigureAwait(false), "nothing of the first tenant changed");
            AssertEqual("", await ForeignPointersAsync(world).ConfigureAwait(false), "nothing of the other tenant points at the first tenant");
            AssertEqual("", String.Join(", ", routes.Gaps(world.Server.Server.GetRegisteredRestRoutes(), _Foreign)), "every route was tried");
            AssertEqual("", String.Join(", ", commands.Gaps(WebSocketSurface.Commands.Select(c => c.Name), _Foreign)), "every command was tried");
            AssertEqual("", String.Join(", ", tools.Gaps(world.Server.Server.RegisteredMcpTools, _Foreign)), "every tool was tried");
            AssertTrue(routes.Sent > 500 && commands.Sent > 300 && tools.Sent > 200, "the calls were made");
        }

        private static async Task<AuthorityFuzzCoverage> RoutesAsync(AuthorityFuzzWorld world, List<string> failures)
        {
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("routes");
            HashSet<string> sent = new HashSet<string>(StringComparer.Ordinal);
            string body = HomeBody(world).ToJsonString();
            foreach (FuzzPrincipalEnum principal in _Foreign)
            {
                using HttpClient client = world.RestClient(principal);
                foreach (string route in RouteAuthorizationRegistry.GetDeclaredRoutes())
                {
                    coverage.Judged(route, principal);
                    string method = route.Split(' ')[0];
                    string template = route.Split(' ')[1];
                    AssertTrue(RouteAuthorizationRegistry.TryGetByTemplate(method, template, out AuthorizationRequirement? requirement), route);
                    if (requirement!.Level == PermissionLevel.NoAuthRequired) continue;
                    bool namesHome;
                    string url = FillPath(world, template, out namesHome);

                    // A write that names no record of the first tenant in its path carries the ids in its body.
                    bool writes = method != "GET" && method != "HEAD";
                    if (writes && !namesHome && IsHazard(template)) continue;
                    using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), url);
                    if (writes) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    using HttpResponseMessage answer = await client.SendAsync(request).ConfigureAwait(false);
                    coverage.Counted(namesHome);
                    string text = await answer.Content.ReadAsStringAsync().ConfigureAwait(false);
                    int status = (int)answer.StatusCode;
                    if (namesHome && status >= 200 && status < 300 && Reaches(text)) failures.Add(principal + " " + method + " " + url + ": " + status + " " + Clip(text));
                    string? leak = Leak(world, text, url + " " + (writes ? body : ""), sent);
                    Remember(sent, url + " " + (writes ? body : ""));
                    if (leak != null) failures.Add(principal + " " + method + " " + url + " showed " + leak + ": " + status + " " + Clip(text));
                }
            }

            return coverage;
        }

        private static async Task<AuthorityFuzzCoverage> CommandsAsync(AuthorityFuzzWorld world, List<string> failures)
        {
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("commands");
            HashSet<string> sent = new HashSet<string>(StringComparer.Ordinal);
            int port = world.Server.Settings.AdmiralPort;
            foreach (FuzzPrincipalEnum principal in _Foreign)
            {
                using WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(port, world.Tokens[principal]).ConfigureAwait(false);
                foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands)
                {
                    coverage.Judged(command.Name, principal);
                    bool namesHome = false;
                    Dictionary<string, object> fields = new Dictionary<string, object>();
                    if (command.Route != null)
                    {
                        AssertTrue(RouteAuthorizationRegistry.TryGetByTemplate(command.Method!, command.Route, out AuthorizationRequirement? requirement), command.Name);
                        if (requirement!.Level == PermissionLevel.NoAuthRequired) continue;
                        Dictionary<string, string> path = new Dictionary<string, string>();
                        foreach (string parameter in command.PathParameters)
                        {
                            string? id = IdBefore(world, command.Route, parameter);
                            path[parameter] = id ?? "none";
                            namesHome |= id != null;
                        }

                        if (path.Count > 0) fields["path"] = path;
                        bool writes = command.Method != "GET";
                        if (writes && !namesHome && IsHazard(command.Route)) continue;
                        if (writes) fields["data"] = HomeBody(world);
                    }
                    else if (command.Name == "enumerate")
                    {
                        fields["entityType"] = "vessels";
                    }
                    else
                    {
                        fields["filePath"] = "/nonexistent/" + world.TenantId;
                        fields["outputPath"] = "/nonexistent/" + world.TenantId;
                    }

                    CommandReplyFrame reply = await CommandReplyFrame.CallAsync(client, command.Name, fields).ConfigureAwait(false);
                    coverage.Counted(namesHome);
                    string text = (reply.Error ?? "") + " " + (reply.Data?.ToJsonString() ?? "");
                    if (namesHome && reply.Type != "command.error" && Reaches(reply.Data?.ToJsonString() ?? "")) failures.Add(principal + " " + command.Name + ": " + reply.Type + " " + reply.StatusCode + " " + Clip(text));
                    string? leak = Leak(world, text, JsonSerializer.Serialize(fields), sent);
                    Remember(sent, JsonSerializer.Serialize(fields));
                    if (leak != null) failures.Add(principal + " " + command.Name + " showed " + leak + ": " + reply.StatusCode + " " + Clip(text));
                }
            }

            return coverage;
        }

        private static async Task<AuthorityFuzzCoverage> ToolsAsync(AuthorityFuzzWorld world, List<string> failures)
        {
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("tools");
            HashSet<string> sent = new HashSet<string>(StringComparer.Ordinal);
            List<McpRemoteTool> tools = world.Server.Server.Components.RegisteredMcpToolDescriptors.Select(t => new McpRemoteTool { Name = t.Name, InputSchemaJson = t.InputSchemaJson ?? "" }).ToList();
            foreach (FuzzPrincipalEnum principal in new[] { FuzzPrincipalEnum.ForeignOwnerToken })
            {
                using McpToolClient client = world.McpClient(principal);
                await client.InitializeAsync().ConfigureAwait(false);
                foreach (McpRemoteTool tool in tools)
                {
                    coverage.Judged(tool.Name, principal);
                    // A session opens no MCP session at all (every_tool checks it), so the token stands for both.
                    coverage.Judged(tool.Name, FuzzPrincipalEnum.ForeignOwnerSession);
                    AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(tool.Name);
                    if (requirement.Level == PermissionLevel.NoAuthRequired) continue;
                    JsonObject arguments = AuthorityFuzzWorld.RequiredArguments(tool);
                    JsonObject properties = AuthorityFuzzWorld.Schema(tool)?["properties"] as JsonObject ?? new JsonObject();
                    bool namesHome = false;
                    foreach (KeyValuePair<string, JsonNode?> property in properties)
                    {
                        if (!property.Key.EndsWith("Id", StringComparison.Ordinal) || property.Value?["type"]?.ToString() != "string") continue;
                        string? id = world.HomeIdFor(property.Key);
                        if (id == null) continue;
                        arguments[property.Key] = id;
                        namesHome = true;
                    }

                    if (!namesHome && requirement.ActionClass != ToolActionClassEnum.Read) continue;
                    string json = arguments.ToJsonString();
                    McpToolCallResult answer = await client.CallToolResultAsync(tool.Name, json).ConfigureAwait(false);
                    coverage.Counted(namesHome);
                    // Most tools scope a call to the caller's tenant and answer an empty result for an id of another one, so what
                    // shows a crossing is the first tenant's records in the answer, or a change to them afterwards.
                    string? leak = Leak(world, answer.Text, json, sent);
                    if (leak != null) failures.Add(principal + " " + tool.Name + " " + json + " showed " + leak + ": " + Clip(answer.Text));
                    Remember(sent, json);
                }
            }

            return coverage;
        }

        // A call that answered without an error, about a record of the first tenant, is a finding only when its answer is not an
        // empty list, a failure or an empty result: some reads answer nothing for an id they do not hold.
        private static bool Reaches(string text)
        {
            string trimmed = text.Trim();
            return trimmed.Length > 0 && trimmed != "[]" && trimmed != "{}" && trimmed != "null" && !trimmed.Contains("\"objects\":[]", StringComparison.OrdinalIgnoreCase)
                && !trimmed.Contains("not found", StringComparison.OrdinalIgnoreCase) && !trimmed.Contains("\"success\":false", StringComparison.OrdinalIgnoreCase);
        }

        // Routes that change the server as a whole or the caller's own account, which a tenant admin may call and which say nothing
        // about the first tenant when the path names none of its records.
        private static bool IsHazard(string template)
        {
            string[] hazards = { "/server/", "/restore", "/backup", "/account/", "/auth/", "/sessions", "/logout", "/elevation", "/updates/", "/settings" };
            return hazards.Any(h => template.Contains(h, StringComparison.OrdinalIgnoreCase));
        }

        private static string FillPath(AuthorityFuzzWorld world, string template, out bool namesHome)
        {
            bool named = false;
            string url = Regex.Replace(template, "\\{([^}]+)\\}", m =>
            {
                string? id = IdBefore(world, template, m.Groups[1].Value);
                named |= id != null;
                return id ?? "none";
            });
            namesHome = named;
            return url;
        }

        // The record a path parameter names: the segment before it (vessels/{id}) or the parameter's own name ({vesselId}).
        private static string? IdBefore(AuthorityFuzzWorld world, string template, string parameter)
        {
            int at = template.IndexOf("{" + parameter + "}", StringComparison.Ordinal);
            if (parameter != "id" && world.HomeIdFor(parameter) != null) return world.HomeIdFor(parameter);
            if (at <= 1) return null;
            string[] segments = template.Substring(0, at - 1).Split('/');
            return segments.Length == 0 ? null : world.HomeIdFor(segments[segments.Length - 1]);
        }

        private static JsonObject HomeBody(AuthorityFuzzWorld world)
        {
            return new JsonObject
            {
                ["VesselId"] = world.Vessel.Id, ["EmployeeId"] = world.Executive.Id, ["ParentEmployeeId"] = world.Executive.Id, ["MissionId"] = world.MissionId,
                ["ConversationId"] = world.ConversationId, ["HarborId"] = world.HarborId, ["CaptainId"] = world.CaptainId, ["UserId"] = world.OwnerId,
                ["TenantId"] = world.TenantId, ["CredentialId"] = world.OwnerCredentialId, ["Name"] = "fuzz foreign", ["Title"] = "fuzz foreign", ["Description"] = "fuzz foreign", ["Message"] = "fuzz foreign"
            };
        }

        // What of the first tenant an answer carries that the caller did not send: the marker in every name, or an id that this
        // request or an earlier one of the sweep did not name (the caller's own history shows what it sent).
        private static string? Leak(AuthorityFuzzWorld world, string text, string request, HashSet<string> sent)
        {
            if (text.Contains(AuthorityFuzzWorld.HomeMarker, StringComparison.Ordinal)) return "the first tenant's names";
            foreach (string id in world.HomeIds())
                if (!String.IsNullOrEmpty(id) && text.Contains(id, StringComparison.Ordinal) && !request.Contains(id, StringComparison.Ordinal) && !sent.Contains(id)) return id;
            return null;
        }

        private static void Remember(HashSet<string> sent, string request)
        {
            foreach (Match id in Regex.Matches(request, "[a-z]{3}_[A-Za-z0-9_]{8,}")) sent.Add(id.Value);
        }

        // Records of the other tenant that name a record of the first tenant after the sweep.
        private static async Task<string> ForeignPointersAsync(AuthorityFuzzWorld world)
        {
            using DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false);
            string tenant = world.ForeignTenantId;
            List<object> records = new List<object>();
            records.AddRange(await db.Missions.EnumerateAsync(tenant).ConfigureAwait(false));
            records.AddRange(await db.Voyages.EnumerateAsync(tenant).ConfigureAwait(false));
            records.AddRange(await db.Fleets.EnumerateAsync(tenant).ConfigureAwait(false));
            records.AddRange(await db.Vessels.EnumerateAsync(tenant).ConfigureAwait(false));
            records.AddRange(await db.Freezes.EnumerateActiveAsync(tenant).ConfigureAwait(false));
            records.AddRange(await db.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenant)).ConfigureAwait(false));
            List<string> found = new List<string>();
            foreach (object record in records)
            {
                string json = JsonSerializer.Serialize(record);
                foreach (string id in world.HomeIds())
                    if (json.Contains(id, StringComparison.Ordinal)) found.Add(record.GetType().Name + " " + Clip(json) + " names " + id);
            }

            return String.Join("\n", found);
        }

        private static string Clip(string text)
        {
            return text.Length > 240 ? text.Substring(0, 240) : text;
        }
    }
}
