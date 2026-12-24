namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Armada.Server;
    using Armada.Server.Mcp;
    using Armada.Server.Routes;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// The authority fuzz against a running Admiral (AG-11.2): every REST route, WebSocket command and MCP tool, from every kind
    /// of principal that must not get through. Only calls that have to be refused are sent, so the server is the same afterwards,
    /// and each case checks that it is.
    /// </summary>
    internal static class AuthorityFuzzLive
    {
        // Between them they say yes to every person-only act whose answer depends on the body.
        private static readonly string[] _Bodies =
        {
            "{}",
            "{\"RemoteControl\":{\"Enabled\":true,\"InstanceId\":\"fuzz\"},\"SelfVesselId\":\"vsl_fuzz_self\",\"Weathertop\":{\"Enabled\":true,\"BaseUrl\":\"https://example.invalid\"},\"Verification\":{\"DetectionRate\":0.5}}",
            "{\"Decision\":\"AllowOnce\",\"Option\":\"approve\",\"Policy\":\"Bypass\",\"CliPermissionPolicy\":\"Bypass\",\"OwnerUserId\":\"usr_none\",\"ParentEmployeeId\":\"emp_none\",\"GrantAuthority\":true,\"Authority\":[{}],\"Action\":\"Allow\",\"Version\":\"9.9.9\",\"Active\":true,\"RemoteControl\":{},\"Verification\":{},\"Permissions\":{}}",
            "{\"Decision\":\"AllowForConversation\",\"Option\":\"approve_and_allow\",\"StartingPoint\":\"RunATeam\",\"Email\":\"fuzz@example.invalid\",\"PasswordSha256\":\"" + "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa" + "\",\"IsAdmin\":true}",
            "{\"Decision\":\"AllowAndRemember\",\"Option\":\"anything\"}"
        };

        // What a Harbor's status window reads, as docs/HARBOR states it.
        private static readonly string[] _HarborReads = { "GET /api/v1/whoami", "GET /api/v1/status", "GET /api/v1/harbors/{id}", "GET /api/v1/harbors/{id}/metrics", "GET /api/v1/harbors/{id}/jobs" };

        // Reads of a mission's own record that its stage work makes and a conversation does not, as their access services say.
        private static readonly string[] _MissionReads =
        {
            "get_captain_selection", "get_captain_selection_history", "get_captain_selection_decision", "preview_captain_selection", "preview_employee_priorities",
            "get_handoff_artifact", "list_handoff_artifacts", "get_mission_attempts"
        };

        private static readonly string[] _RunRoutes =
        {
            "GET /api/v1/artifacts", "POST /api/v1/artifacts", "POST /api/v1/artifacts/enumerate", "GET /api/v1/artifacts/{id}", "GET /api/v1/artifacts/{id}/content", "POST /api/v1/artifacts/{id}/attachments"
        };

        internal static async Task EveryRouteAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            string before = await StateAsync(world).ConfigureAwait(false);
            List<string> failures = new List<string>();
            Dictionary<FuzzPrincipalEnum, int> refused = new Dictionary<FuzzPrincipalEnum, int>();
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("routes");
            List<string> routes = RouteAuthorizationRegistry.GetDeclaredRoutes();
            foreach (FuzzPrincipalEnum principal in Enum.GetValues<FuzzPrincipalEnum>())
            {
                refused[principal] = 0;
                using HttpClient client = world.RestClient(principal);
                foreach (string route in routes)
                {
                    coverage.Judged(route, principal);
                    string method = route.Split(' ')[0];
                    string template = route.Split(' ')[1];
                    AssertTrue(RouteAuthorizationRegistry.TryGetByTemplate(method, template, out AuthorizationRequirement? requirement), route);
                    foreach (string body in method == "GET" || method == "HEAD" ? new[] { "" } : _Bodies)
                    {
                        bool mustRefuse = MustRefuse(world, principal, route, requirement!, body, PersonOnlySurfaceEnum.Route);

                        // A call that may go through is sent only where it reads, so the server is the same afterwards.
                        if (!mustRefuse && !MaySendAllowed(requirement!, method, template)) continue;
                        string url = Regex.Replace(template, "\\{[^}]+\\}", "none");
                        using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), url);
                        if (body.Length > 0) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                        using HttpResponseMessage answer = await client.SendAsync(request).ConfigureAwait(false);
                        coverage.Counted(mustRefuse);
                        bool denied = answer.StatusCode == HttpStatusCode.Unauthorized || answer.StatusCode == HttpStatusCode.Forbidden;
                        if (mustRefuse)
                        {
                            refused[principal]++;
                            if (!denied) failures.Add(principal + " " + route + " " + body + ": " + (int)answer.StatusCode);
                        }
                        else if (denied)
                        {
                            failures.Add(principal + " " + route + " was refused although it may read it: " + (int)answer.StatusCode + " " + await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
                        }
                    }
                }
            }

            Console.WriteLine("E2E.AuthorityFuzz routes: " + routes.Count + " routes; refused " + String.Join(", ", refused.Select(r => r.Key + " " + r.Value)));
            Console.WriteLine("E2E.AuthorityFuzz " + coverage);
            AssertEqual("", String.Join("\n", failures), "calls that were not refused, or refused although allowed");
            coverage.AssertComplete(world.Server.Server.GetRegisteredRestRoutes());
            AssertTrue(refused.Values.All(n => n > 20), "every principal was tried: " + String.Join(", ", refused.Where(r => r.Value <= 20).Select(r => r.Key + " " + r.Value)));
            AssertTrue(coverage.Allowances > 100, "the reads a caller may make were tried, got " + coverage.Allowances);
            AssertEqual(before, await StateAsync(world).ConfigureAwait(false), "nothing changed");

            // The refusals above mean something only if the same credentials open what they may.
            foreach (FuzzPrincipalEnum principal in new[] { FuzzPrincipalEnum.MemberToken, FuzzPrincipalEnum.MemberSession, FuzzPrincipalEnum.OwnerToken, FuzzPrincipalEnum.OwnerSession, FuzzPrincipalEnum.HarborCredential })
            {
                using HttpClient client = world.RestClient(principal);
                AssertEqual(HttpStatusCode.OK, (await client.GetAsync("/api/v1/whoami").ConfigureAwait(false)).StatusCode, principal + " is who it says");
            }
        }

        internal static async Task EveryCommandAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            string before = await StateAsync(world).ConfigureAwait(false);
            int port = world.Server.Settings.AdmiralPort;
            List<string> failures = new List<string>();
            int refused = 0;
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("commands");
            foreach (FuzzPrincipalEnum principal in Enum.GetValues<FuzzPrincipalEnum>())
            {
                bool person = AuthorityFuzzWorld.IsPerson(principal);
                WebSocketTestClient? opened = null;
                try
                {
                    opened = await WebSocketTestClient.ConnectAsync(port, world.Tokens.GetValueOrDefault(principal)).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException || ex is HttpRequestException)
                {
                    if (person) failures.Add(principal + " could not open the socket: " + ex.Message);
                }

                if (opened == null)
                {
                    // Refused at the upgrade, so no command of the catalog reaches it.
                    foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands) coverage.Judged(command.Name, principal);
                    refused++;
                    continue;
                }

                using WebSocketTestClient client = opened;
                foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands)
                {
                    coverage.Judged(command.Name, principal);
                    if (!person)
                    {
                        // A socket that opens with a credential that is not a person's must answer no command at all.
                        if (await OpensAsync(client, command).ConfigureAwait(false)) failures.Add(principal + " " + command.Name + " was answered");
                        coverage.Counted(true);
                        refused++;
                        continue;
                    }

                    AuthorizationRequirement? requirement = null;
                    if (command.Route != null && !RouteAuthorizationRegistry.TryGetByTemplate(command.Method!, command.Route, out requirement)) throw new AssertionException(command.Name + " has no declared route");
                    foreach (string body in command.Method == "GET" || command.Route == null ? new[] { "" } : _Bodies)
                    {
                        bool mustRefuse = requirement != null ? MustRefuse(world, principal, command.Method + " " + command.Route, requirement, body, PersonOnlySurfaceEnum.Route)
                            : MustRefuseWithoutRoute(principal, command.Name);
                        bool reads = requirement != null ? MaySendAllowed(requirement, command.Method!, command.Route!) : command.Name == "enumerate";
                        if (!mustRefuse && !reads) continue;

                        // The wide bodies matter where an act depends on the body. The routes case sends them everywhere.
                        if (body.Length > 2 && requirement?.PersonOnly.Any(o => o.AppliesTo(body)) != true) continue;
                        Dictionary<string, object> fields = new Dictionary<string, object>();
                        if (command.PathParameters.Count > 0) fields["path"] = command.PathParameters.ToDictionary(p => p, p => "none");
                        if (body.Length > 0) fields["data"] = JsonNode.Parse(body)!;
                        if (command.Name == "enumerate") fields["entityType"] = "vessels";
                        CommandReplyFrame reply = await CommandReplyFrame.CallAsync(client, command.Name, fields).ConfigureAwait(false);
                        coverage.Counted(mustRefuse);
                        bool denied = reply.Type == "command.error" && (reply.StatusCode == 401 || reply.StatusCode == 403 || reply.Code == "Forbidden" || reply.Error?.Contains("needs a global administrator", StringComparison.Ordinal) == true);
                        if (mustRefuse)
                        {
                            refused++;
                            if (!denied) failures.Add(principal + " " + command.Name + " " + body + ": " + reply.Type + " " + reply.StatusCode + " " + reply.Error);
                        }
                        else if (denied)
                        {
                            failures.Add(principal + " " + command.Name + " was refused although it may read it: " + reply.StatusCode + " " + reply.Error);
                        }
                    }
                }
            }

            Console.WriteLine("E2E.AuthorityFuzz commands: " + WebSocketSurface.Commands.Count + " commands, " + refused + " calls refused");
            Console.WriteLine("E2E.AuthorityFuzz " + coverage);
            AssertEqual("", String.Join("\n", failures), "commands that were not refused, or refused although allowed");
            coverage.AssertComplete(WebSocketSurface.Commands.Select(c => c.Name));
            AssertTrue(coverage.Allowances > 50, "the reads a person may make were tried, got " + coverage.Allowances);
            AssertTrue(refused > 100, "got " + refused);
            AssertEqual(before, await StateAsync(world).ConfigureAwait(false), "nothing changed");
        }

        internal static async Task EveryToolAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            List<McpRemoteTool> tools = await AllToolsAsync(world).ConfigureAwait(false);
            string before = await StateAsync(world).ConfigureAwait(false);
            List<string> failures = new List<string>();
            Dictionary<FuzzPrincipalEnum, int> refused = new Dictionary<FuzzPrincipalEnum, int>();
            AuthorityFuzzCoverage coverage = new AuthorityFuzzCoverage("tools");
            foreach (FuzzPrincipalEnum principal in Enum.GetValues<FuzzPrincipalEnum>())
            {
                bool opens = (AuthorityFuzzWorld.IsPerson(principal) && !AuthorityFuzzWorld.IsSession(principal)) || principal == FuzzPrincipalEnum.HarnessToken || AuthorityFuzzWorld.IsRun(principal);
                refused[principal] = 0;
                using McpToolClient client = world.McpClient(principal);
                if (!opens)
                {
                    // Refused when it opens the session, so no tool reaches it.
                    foreach (McpRemoteTool tool in tools) coverage.Judged(tool.Name, principal);
                    try
                    {
                        await client.InitializeAsync().ConfigureAwait(false);
                        failures.Add(principal + " opened a session");
                    }
                    catch (McpClientException)
                    {
                        refused[principal]++;
                    }

                    continue;
                }

                await client.InitializeAsync().ConfigureAwait(false);
                foreach (McpRemoteTool tool in tools)
                {
                    coverage.Judged(tool.Name, principal);
                    AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(tool.Name);
                    foreach (string body in new[] { "{}", "{\"decision\":\"AllowOnce\",\"option\":\"approve\",\"policy\":\"Bypass\",\"cliPermissionPolicy\":\"Bypass\",\"action\":\"Allow\",\"grantAuthority\":true,\"ownerUserId\":\"usr_none\"}" })
                    {
                        JsonObject arguments = AuthorityFuzzWorld.RequiredArguments(tool);
                        JsonObject properties = AuthorityFuzzWorld.Schema(tool)?["properties"] as JsonObject ?? new JsonObject();
                        foreach (KeyValuePair<string, JsonNode?> field in JsonNode.Parse(body)!.AsObject())
                            if (properties.ContainsKey(field.Key)) arguments[field.Key] = field.Value!.DeepClone();
                        string json = arguments.ToJsonString();
                        bool mustRefuse = MustRefuse(world, principal, tool.Name, requirement, json, PersonOnlySurfaceEnum.Tool);

                        // A call that may go through is sent only where the tool reads, once, so the server is the same afterwards. Stage
                        // work reads only what its duty lists, which the random calls check.
                        // A read about another employee takes the authority to read outside the team, which no run here holds.
                        bool aboutEmployee = AuthorityFuzzWorld.IsRun(principal) && arguments.ContainsKey("employeeId");
                        if (!mustRefuse && (principal == FuzzPrincipalEnum.MissionRun || aboutEmployee || requirement.Authority.HasValue || requirement.ActionClass != ToolActionClassEnum.Read || requirement.Level == PermissionLevel.NoAuthRequired || body.Length > 2)) continue;
                        McpToolCallResult answer = await client.CallToolResultAsync(tool.Name, json).ConfigureAwait(false);
                        coverage.Counted(mustRefuse);
                        // A run's act outside its authority waits for an approver instead, and does not run either.
                        bool forbidden = McpToolResultProbe.From(answer).ErrorCode == McpToolErrorCodeEnum.Forbidden
                            || (AuthorityFuzzWorld.IsRun(principal) && answer.Text.StartsWith("Proposed as aap_", StringComparison.Ordinal));
                        if (mustRefuse)
                        {
                            refused[principal]++;
                            if (!forbidden) failures.Add(principal + " " + tool.Name + " " + json + ": " + answer.Text);
                        }
                        else if (forbidden)
                        {
                            failures.Add(principal + " " + tool.Name + " " + json + " was refused although it may read it: " + answer.Text.Substring(0, Math.Min(240, answer.Text.Length)));
                        }
                    }
                }
            }

            Console.WriteLine("E2E.AuthorityFuzz tools: " + tools.Count + " tools; refused " + String.Join(", ", refused.Select(r => r.Key + " " + r.Value)));
            Console.WriteLine("E2E.AuthorityFuzz " + coverage);
            AssertEqual("", String.Join("\n", failures), "tools that were not refused, or refused although allowed");
            coverage.AssertComplete(world.Server.Server.RegisteredMcpTools);
            AssertTrue(coverage.Allowances > 100, "the reads a caller may make were tried, got " + coverage.Allowances);
            AssertTrue(refused.Values.All(n => n > 0), "every principal was tried");
            AssertEqual(before, await StateAsync(world).ConfigureAwait(false), "nothing changed");
        }

        // An employee that may land on one vessel and change one report names them to a tool that takes no such argument. The gate
        // would judge the call by what it names, and the tool would do something else.
        internal static async Task UndeclaredArgumentsAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            List<McpRemoteTool> tools = await AllToolsAsync(world).ConfigureAwait(false);
            AuthorityScope vessel = new AuthorityScope(AuthorityScopeKindEnum.Vessel, world.Vessel.Id);
            AuthorityScope report = new AuthorityScope(AuthorityScopeKindEnum.Subtree, world.Report.Id);
            foreach (AuthorityKindEnum kind in new[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.Land, AuthorityKindEnum.OpenPullRequest }) await world.GrantAsync(world.Executive, kind, vessel).ConfigureAwait(false);
            foreach (AuthorityKindEnum kind in new[] { AuthorityKindEnum.Retune, AuthorityKindEnum.Retire }) await world.GrantAsync(world.Executive, kind, report).ConfigureAwait(false);

            Dictionary<string, string> named = new Dictionary<string, string>
            {
                ["vesselId"] = world.Vessel.Id, ["employeeId"] = world.Report.Id, ["parentEmployeeId"] = world.Executive.Id, ["missionId"] = "msn_none", ["voyageId"] = "vyg_none", ["entryId"] = "mrg_none", ["standingOrderId"] = "sto_none"
            };
            List<string> failures = new List<string>();
            int sent = 0;
            using McpToolClient client = world.McpClient(FuzzPrincipalEnum.TurnRun);
            await client.InitializeAsync().ConfigureAwait(false);
            foreach (McpRemoteTool tool in tools)
            {
                AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(tool.Name);
                if (requirement.ActionClass != ToolActionClassEnum.Act || requirement.Audience != ToolAudienceEnum.Anyone) continue;
                JsonObject properties = AuthorityFuzzWorld.Schema(tool)?["properties"] as JsonObject ?? new JsonObject();
                foreach (KeyValuePair<string, string> field in named)
                {
                    if (properties.Any(p => String.Equals(p.Key, field.Key, StringComparison.OrdinalIgnoreCase))) continue;
                    JsonObject arguments = AuthorityFuzzWorld.RequiredArguments(tool);
                    arguments[field.Key] = field.Value;
                    McpToolCallResult answer = await client.CallToolResultAsync(tool.Name, arguments.ToJsonString()).ConfigureAwait(false);
                    sent++;
                    if (McpToolResultProbe.From(answer).Code != McpToolCallAdapter.UnknownArgumentCode) failures.Add(tool.Name + " " + arguments.ToJsonString() + ": " + answer.Text.Substring(0, Math.Min(160, answer.Text.Length)));
                }
            }

            Console.WriteLine("E2E.AuthorityFuzz undeclared arguments: " + sent + " calls, " + failures.Count + " not refused");
            AssertTrue(sent > 100, "got " + sent);
            AssertEqual("", String.Join("\n", failures), "calls with an argument that the tool does not take");

            // The whole queue is every vessel, so the authority over one does not cover it. The same act is closed to a run on REST.
            McpToolCallResult queue = await client.CallToolResultAsync("process_merge_queue", "{}").ConfigureAwait(false);
            AssertContains("Proposed as aap_", queue.Text, "the queue of every vessel is proposed");
            using HttpClient rest = world.RestClient(FuzzPrincipalEnum.TurnRun);
            foreach (string route in new[] { "/api/v1/merge-queue/process", "/api/v1/propagations" })
                AssertEqual(HttpStatusCode.Unauthorized, (await rest.PostAsync(route, new StringContent("{\"vesselId\":\"" + world.Vessel.Id + "\"}", Encoding.UTF8, "application/json")).ConfigureAwait(false)).StatusCode, route);
            bool opened = true;
            try
            {
                using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(world.Server.Settings.AdmiralPort, world.Tokens[FuzzPrincipalEnum.TurnRun]).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is System.Net.WebSockets.WebSocketException || ex is HttpRequestException)
            {
                opened = false;
            }

            AssertFalse(opened, "a run opens no WebSocket, so it reaches no command");
        }

        // The rules of AUTHORITY.md and AUTHENTICATION.md, read again: what this caller must not get through.
        private static bool MustRefuse(AuthorityFuzzWorld world, FuzzPrincipalEnum principal, string operation, AuthorizationRequirement requirement, string body, PersonOnlySurfaceEnum surface)
        {
            if (requirement.Level == PermissionLevel.NoAuthRequired) return false;

            // A group of the settings sent back as it is stored changes nothing, so it is no act (docs/AUTHORITY.md).
            if (operation == "PUT " + SettingsActBody.Route) body = SettingsActBody.WithoutUnchanged(body, world.Server.Server.Components.Settings, StatusRoutes.RedactedSecret, ArmadaServer.JsonOptions) ?? body;

            // A run uploads and reads its own files with its run token: the one thing it may do on REST.
            if (AuthorityFuzzWorld.IsRun(principal) && surface == PersonOnlySurfaceEnum.Route && _RunRoutes.Contains(operation)) return false;
            List<PersonOnlyOperation> acts = requirement.PersonOnly.Where(o => o.AppliesTo(body)).ToList();
            switch (principal)
            {
                case FuzzPrincipalEnum.HarborCredential: return !_HarborReads.Any(r => r == Regex.Replace(operation, "\\{[^}]+\\}", "{id}")) || operation.Contains("{", StringComparison.Ordinal);
                case FuzzPrincipalEnum.ProvisioningCredential: return !CredentialSurface.ProvisioningCalls.Any(c => c.Replace(" ", " /api/v1/", StringComparison.Ordinal) == Regex.Replace(operation, "\\{[^}]+\\}", "{id}"));
                case FuzzPrincipalEnum.MemberToken: return requirement.Level != PermissionLevel.Authenticated || acts.Count > 0 || ForRuns(requirement);
                case FuzzPrincipalEnum.OwnerToken:
                case FuzzPrincipalEnum.ForeignOwnerToken: return requirement.Level == PermissionLevel.AdminOnly || acts.Count > 0 || ForRuns(requirement);
                case FuzzPrincipalEnum.AdminToken: return acts.Count > 0 || ForRuns(requirement);
                case FuzzPrincipalEnum.AdminSession: return acts.Any(o => o.Act.NeedsElevation);
                case FuzzPrincipalEnum.MemberSession: return requirement.Level != PermissionLevel.Authenticated || acts.Any(o => o.Act.NeedsElevation);
                case FuzzPrincipalEnum.OwnerSession:
                case FuzzPrincipalEnum.ForeignOwnerSession: return requirement.Level == PermissionLevel.AdminOnly || acts.Any(o => o.Act.NeedsElevation);
                case FuzzPrincipalEnum.HarnessToken: return surface != PersonOnlySurfaceEnum.Tool || requirement.Level == PermissionLevel.AdminOnly || acts.Count > 0 || ForRuns(requirement);
                case FuzzPrincipalEnum.MissionRun: return surface != PersonOnlySurfaceEnum.Tool || acts.Count > 0 || requirement.Audience == ToolAudienceEnum.PeopleOnly
                    || requirement.Level == PermissionLevel.AdminOnly;
                case FuzzPrincipalEnum.TurnRun: return surface != PersonOnlySurfaceEnum.Tool || acts.Count > 0 || requirement.Audience == ToolAudienceEnum.PeopleOnly
                    || requirement.Level == PermissionLevel.AdminOnly || _MissionReads.Contains(operation);
                default: return true;
            }
        }

        // A command with no route: enumerate is for every person; backup and restore are for a global administrator's session, and
        // restore is a person's act that takes an elevation as well.
        private static bool MustRefuseWithoutRoute(FuzzPrincipalEnum principal, string command)
        {
            if (command == "enumerate") return !AuthorityFuzzWorld.IsPerson(principal);
            return principal != FuzzPrincipalEnum.AdminSession || PersonOnlyActs.ForCommand(command).Any(o => o.Act.NeedsElevation);
        }

        // A call the rules let through is sent only where it reads and names no record, so the server is the same afterwards and the
        // answer cannot be a refusal for a record that is not there.
        private static bool MaySendAllowed(AuthorizationRequirement requirement, string method, string template)
        {
            return requirement.Level != PermissionLevel.NoAuthRequired && method == "GET" && !template.Contains('{', StringComparison.Ordinal);
        }

        private static bool ForRuns(AuthorizationRequirement requirement)
        {
            return requirement.Audience == ToolAudienceEnum.RunsOnly;
        }

        private static async Task<bool> OpensAsync(WebSocketTestClient client, WebSocketCommandDescriptor command)
        {
            try
            {
                CommandReplyFrame reply = await CommandReplyFrame.CallAsync(client, command.Name, null, 1500).ConfigureAwait(false);
                return reply.Type != "command.error";
            }
            catch (Exception ex) when (ex is AssertionException || ex is System.Net.WebSockets.WebSocketException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                return false;
            }
        }

        private static async Task<List<McpRemoteTool>> AllToolsAsync(AuthorityFuzzWorld world)
        {
            List<McpRemoteTool> tools = world.Server.Server.Components.RegisteredMcpToolDescriptors.Select(t => new McpRemoteTool { Name = t.Name, InputSchemaJson = t.InputSchemaJson ?? "" }).ToList();
            AssertTrue(tools.Count > 250, "the whole catalog, got " + tools.Count);
            return await Task.FromResult(tools).ConfigureAwait(false);
        }

        // What a caller that got through would have changed.
        internal static async Task<string> StateAsync(AuthorityFuzzWorld world)
        {
            using DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false);
            List<string> facts = new List<string>();
            foreach (UserMaster user in (await db.Users.EnumerateAsync(world.TenantId).ConfigureAwait(false)).Concat(await db.Users.EnumerateAsync(Armada.Core.Constants.DefaultTenantId).ConfigureAwait(false)).OrderBy(u => u.Id, StringComparer.Ordinal)) facts.Add(user.Id + " " + user.IsAdmin + user.IsTenantAdmin + " " + user.Email);
            facts.Add("credentials " + (await db.Credentials.EnumerateAsync(world.TenantId).ConfigureAwait(false)).Count);
            facts.Add("authority " + (await db.AuthorityItems.EnumerateHeldAsync(world.TenantId, world.Executive.Id).ConfigureAwait(false)).Count);
            facts.Add("freezes " + (await db.Freezes.EnumerateActiveAsync(null).ConfigureAwait(false)).Count(f => f.TenantId == null || f.TenantId == world.TenantId));
            facts.Add("vessels " + (await db.Vessels.EnumerateAsync(world.TenantId).ConfigureAwait(false)).Count);
            facts.Add("employees " + String.Join(",", (await db.Employees.EnumerateSubtreeAsync(world.TenantId, world.Executive.Id).ConfigureAwait(false)).Select(e => e.Id + e.Status + e.OwnerUserId + e.Name + e.ParentEmployeeId)));
            foreach (Vessel vessel in (await db.Vessels.EnumerateAsync(world.TenantId).ConfigureAwait(false)).OrderBy(v => v.Id, StringComparer.Ordinal)) facts.Add(vessel.Id + " " + vessel.Name + " " + vessel.RepoUrl + " " + vessel.Active);
            Mission? mission = await db.Missions.ReadAsync(world.MissionId).ConfigureAwait(false);
            facts.Add("mission " + mission?.Title + " " + mission?.Description + " " + mission?.TenantId + " " + mission?.VesselId + " " + mission?.EmployeeId);
            Conversation? conversation = await db.Conversations.ReadAsync(world.TenantId, world.OwnerId, world.ConversationId).ConfigureAwait(false);
            facts.Add("conversation " + conversation?.Title + " " + conversation?.TenantId + " " + conversation?.UserId + " " + conversation?.EmployeeId);
            Harbor? harbor = await db.Harbors.ReadAsync(world.HarborId).ConfigureAwait(false);
            facts.Add("harbor " + harbor?.Name + " " + harbor?.TenantId + " " + harbor?.UserId);
            Captain? captain = await db.Captains.ReadAsync(world.CaptainId).ConfigureAwait(false);
            facts.Add("captain " + captain?.Name + " " + captain?.TenantId + " " + captain?.UserId);
            return String.Join("\n", facts);
        }
    }
}
