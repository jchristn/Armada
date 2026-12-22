namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.WebSocket;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.Routes;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.4: every route, tool and command that performs a person-only act refuses every caller the table does not allow, and
    /// nothing that can produce a session, a password or a credential is missing from the table.
    /// </summary>
    public sealed class PersonOnlySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PersonOnly";

        // Bodies that make a conditional operation the person's part, tried in turn.
        private static readonly string[] _Bodies =
        {
            "{}", "{\"Decision\":\"AllowOnce\"}", "{\"Decision\":\"AllowForConversation\"}", "{\"Decision\":\"AllowAndRemember\"}", "{\"Policy\":\"Bypass\"}", "{\"CliPermissionPolicy\":\"Bypass\"}", "{\"OwnerUserId\":\"usr_x\"}",
            "{\"Version\":\"2.0.0\"}", "{\"Action\":\"Allow\"}", "{\"Option\":\"approve\"}", "{\"Option\":\"approve_and_allow\"}", "{\"Option\":\"allow_once\"}", "{\"Option\":\"allow_for_conversation\"}", "{\"Option\":\"allow_and_remember\"}", "{\"Option\":\"release\"}", "{\"Option\":\"raise_limit\"}", "{\"Option\":\"close_lineage\"}", "{\"Permissions\":{}}", "{\"RemoteControl\":{}}", "{\"StartingPoint\":\"Dispatch\"}", "{\"GrantAuthority\":true}", "{\"Option\":\"uphold\"}", "{\"Option\":\"release\"}", "{\"State\":\"Shipped\"}", "{\"Verification\":{}}", "{\"CommandOverride\":\"id\"}", "{\"SelfVesselId\":\"vsl_x\"}", "{\"Weathertop\":{}}", "{\"BlackBox\":{}}", "{\"RuntimeLogins\":{}}"
        };

        // What can produce a session, a password or a credential. A route, tool or command that changes one of these, or whose
        // name says so, must be in the table or below with the reason why it is safe.
        private static readonly string[] _Resources = { "User", "Credential", "Session", "Auth", "Account", "Tenant", "Backup" };
        private static readonly Regex _Names = new Regex("password|credential|session-token|restore|/reset|onboarding|authenticate|enroll|elevat|sign-in|import.*(tenant|user)|encryption", RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, string> _Safe = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "POST /api/v1/authenticate", "It is signing in: it takes the password." },
            { "POST /api/v1/onboarding", "It is signing in for the first time: it takes a new person's own password, and an administrator turns it on." },
            { "DELETE /api/v1/account/session", "It signs the caller out." },
            { "POST /api/v1/account/elevate", "It takes the password." },
            { "POST /api/v1/credentials/enroll", "It takes a code that a person created." },
            { "POST /api/v1/tenants/lookup", "It only names the accounts of an email." },
            { "POST /api/v1/account-notices/{id}/sent", "It records that the emails of a notice went out. The account stays held." },
            { "POST /api/v1/users/verify-password", "It only says whether a password is right, under the limits of signing in." },
            { "DELETE /api/v1/users/{id}", "It takes access away." },
            { "DELETE /api/v1/credentials/{id}", "It takes access away." },
            { "PUT /api/v1/tenants/{id}", "It renames or deactivates a tenant and touches no user or credential." },
            { "DELETE /api/v1/tenants/{id}", "It takes access away." },
            { "PUT /api/v1/tenants/{id}/state", "It opens or closes a tenant whose people still have to sign in." },
            { "PUT /api/v1/tenants/{id}/entitlements", "It sets limits." },
            { "POST /api/v1/tenants/{id}/exports", "The archive holds no password and no token." },
            { "GET /api/v1/backup", "It needs a global admin. The archive holds hashes, and tokens only in encrypted form." },
            { "GET /api/v1/runtime-logins/{id}/sign-in", "It shows the state of a vendor sign-in, not one to Armada." },
            { "tool backup", "It writes a file on the Admiral's machine and returns its path." },
            { "command backup", "It writes a file on the Admiral's machine and returns its path." },
            { "POST /api/v1/prompt-templates/{name}/reset", "It resets a text." }
        };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Pure("table_is_whole", "Every area has a row, every row has an operation or the item that brings it, and every operation exists", TestTags.Positive, TableIsWhole),
                Pure("registries_read_the_table", "Both registries carry the rows of the table", TestTags.Positive, RegistriesReadTheTable),
                Pure("indirect_ways_are_closed", "Whatever can produce a session, a password or a credential is in the table", TestTags.Negative, IndirectWaysAreClosed),
                Pure("arguments_pick_the_persons_part", "An operation that serves both kinds of act is a person's only for the arguments that make it so", TestTags.Positive, ArgumentsPick),
                Pure("inbox_kinds", "Every inbox kind has a row in InboxKindCatalog", TestTags.Negative, InboxKinds),
                Pure("inbox_options", "The options of InboxKindCatalog and the table say the same about who may give an answer, and an undeclared answer is a person's alone", TestTags.Negative, InboxOptions),
                Pure("guard_rows", "Releasing a guard's freeze is refused in FreezeService, and every route that writes a guard is a person's", TestTags.Negative, GuardRows),
                Pure("settings_sent_back", "A settings update that sends the stored sign-in and permission groups back is no act of a person", TestTags.Positive, SettingsSentBack),
                Pure("caller_kinds", "The kind of a caller follows the kind of its credential", TestTags.Positive, KindsOfCallers),
                Pure("host_commands", "Every route and tool that runs a command a person chooses on a host is the act RunHostCommand, with an elevation, and stays at the Admiral (O-26)", TestTags.Negative, HostCommands),
                Case("every_operation_refuses_every_token", "No token, run, conversation or unknown caller reaches a person's act", TestTags.Negative, EveryOperationRefusesAsync),
                Case("elevation", "An act that needs an elevation is refused without a fresh one", TestTags.Negative, ElevationAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Person-only acts (AG-2.4)", cases);
        }

        private static void TableIsWhole()
        {
            foreach (PersonOnlyAreaEnum area in Enum.GetValues<PersonOnlyAreaEnum>()) AssertTrue(PersonOnlyActs.Rows.Any(a => a.Area == area), "a row for " + area);
            AssertEqual(PersonOnlyActs.Rows.Count, PersonOnlyActs.Rows.Select(a => a.Name).Distinct().Count(), "names are unique");
            foreach (PersonOnlyAct act in PersonOnlyActs.Rows) AssertTrue(act.ArrivesWith != null ^ (act.Operations.Count > 0 || act.CheckedIn != null), act.Name + " has operations or the method that checks it, or names the item that brings them");
            foreach (PersonOnlyOperation operation in PersonOnlyActs.Rows.SelectMany(a => a.Operations))
            {
                bool exists = operation.Surface == PersonOnlySurfaceEnum.Route ? RouteAuthorizationRegistry.GetDeclaredRoutes().Contains(operation.Name)
                    : operation.Surface == PersonOnlySurfaceEnum.Tool ? McpToolAuthorizationRegistry.GetDeclaredTools().Contains(operation.Name)
                    : WebSocketCommandCatalog.BuildCommands().Any(c => c.Name == operation.Name && c.NoRouteReason != null);
                AssertTrue(exists, operation.Surface + " " + operation.Name + " exists");
            }

            AssertEqual("CommandRequest,Deployment,MissionReview,Proposal", String.Join(",", PersonOnlyActs.Rows.Where(a => a.LendableKind.HasValue).Select(a => a.LendableKind.ToString()).OrderBy(k => k, StringComparer.Ordinal)), "four acts can be lent");
            foreach (PersonOnlyAct act in PersonOnlyActs.Rows.Where(a => a.Operations.Any(o => o.Surface == PersonOnlySurfaceEnum.Tool && o.IsWholeOperation)))
                AssertTrue(act.LendableKind.HasValue, "MCP carries no session, so " + act.Name + " has a tool only because it can be lent");
        }

        private static void GuardRows()
        {
            Dictionary<string, PersonOnlyAct> guards = PersonOnlyActs.Rows.Where(a => a.Area == PersonOnlyAreaEnum.Guards).ToDictionary(a => a.Name);
            AssertEqual("ChangeBudget,ChangeGuards,ExtendLineage,ReleaseGuardFreeze", String.Join(",", guards.Keys.OrderBy(k => k, StringComparer.Ordinal)));
            AssertEqual("FreezeService.SettleAsync", guards["ReleaseGuardFreeze"].CheckedIn, "the release is checked where the freeze is read");
            AssertEqual("FreezeService.SettleAsync", guards["ExtendLineage"].CheckedIn, "and so are a higher limit and a close");
            AssertEqual("DELETE /api/v1/guards/{setting},PUT /api/v1/guards", String.Join(",", guards["ChangeGuards"].Operations.Select(o => o.Name).OrderBy(n => n, StringComparer.Ordinal)));
            foreach (PersonOnlyAct act in guards.Values) AssertNull(act.ArrivesWith, act.Name + " exists");
            AssertEqual("DELETE /api/v1/budgets/{id},POST /api/v1/budgets,PUT /api/v1/settings", String.Join(",", guards["ChangeBudget"].Operations.Select(o => o.Name).OrderBy(n => n, StringComparer.Ordinal)), "both ways to change a budget, and the prices that cost budgets measure");

            // Guards are written by their own routes. When a settings update can carry them, ChangeGuards needs its operation.
            AssertFalse(typeof(SettingsUpdateRequest).GetProperties().Any(p => p.PropertyType == typeof(GuardSettings) || p.Name.StartsWith("Guard", StringComparison.Ordinal) || p.Name.StartsWith("Budgets", StringComparison.Ordinal)),
                "PUT /api/v1/settings writes no guard or budget setting");
            List<string> writes = RouteAuthorizationRegistry.GetDeclaredRoutes().Where(r => !r.StartsWith("GET ", StringComparison.Ordinal) && !r.EndsWith("/enumerate", StringComparison.Ordinal)
                && (r.Contains("/guards", StringComparison.Ordinal) || r.Contains("/budgets", StringComparison.Ordinal) || r.Contains("/extend", StringComparison.Ordinal))).ToList();
            foreach (string route in writes) AssertTrue(guards.Values.Any(a => a.Operations.Any(o => o.Name == route)), route + " is a person's");
            AssertEqual("explain_guard", String.Join(",", McpToolAuthorizationRegistry.GetDeclaredTools().Where(t => t.Contains("guard", StringComparison.Ordinal) || t.Contains("budget", StringComparison.Ordinal) || t.Contains("extend", StringComparison.Ordinal))),
                "no tool changes either");
        }

        private static void RegistriesReadTheTable()
        {
            foreach (PersonOnlyOperation operation in PersonOnlyActs.Rows.SelectMany(a => a.Operations))
            {
                if (operation.Surface == PersonOnlySurfaceEnum.Command) continue;
                AuthorizationRequirement? requirement;
                string[] parts = operation.Name.Split(' ');
                if (operation.Surface == PersonOnlySurfaceEnum.Route) RouteAuthorizationRegistry.TryGetByTemplate(parts[0], parts[1], out requirement);
                else McpToolAuthorizationRegistry.TryGet(operation.Name, out requirement);
                AssertTrue(requirement!.PersonOnly.Contains(operation), operation.Name);
            }
        }

        private static void IndirectWaysAreClosed()
        {
            List<string> open = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string route in RouteAuthorizationRegistry.GetDeclaredRoutes())
            {
                string[] parts = route.Split(' ');
                RouteAuthorizationRegistry.TryGetByTemplate(parts[0], parts[1], out AuthorizationRequirement? requirement);
                bool reads = requirement!.Operation == ResourceOperationEnum.Read && parts[0] == "GET" || parts[1].EndsWith("/enumerate", StringComparison.Ordinal);
                if (!reads && (_Resources.Contains(requirement.ResourceType) || _Names.IsMatch(route))) Check(route, requirement.PersonOnly.Count > 0);
            }

            foreach (string tool in McpToolAuthorizationRegistry.GetDeclaredTools())
            {
                AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(tool);
                if (requirement.ActionClass != ToolActionClassEnum.Read && (_Resources.Contains(requirement.ResourceType) || _Names.IsMatch(tool))) Check("tool " + tool, requirement.PersonOnly.Count > 0);
            }

            // A command that maps to a route runs as that route, so only the others can open a way of their own.
            foreach (WebSocketCommandDescriptor command in WebSocketCommandCatalog.BuildCommands().Where(c => c.NoRouteReason != null && c.Name != WebSocketCommandCatalog.EnumerateCommand))
                Check("command " + command.Name, PersonOnlyActs.ForCommand(command.Name).Count > 0);

            AssertEqual("", String.Join("; ", open), "add these to PersonOnlyActs, or to the safe list with a reason");
            AssertEqual("", String.Join("; ", _Safe.Keys.Where(k => !seen.Contains(k))), "safe entries that nothing matches");

            void Check(string name, bool inTable)
            {
                if (_Safe.ContainsKey(name)) seen.Add(name);
                else if (!inTable) open.Add(name);
            }
        }

        private static void ArgumentsPick()
        {
            AssertEqual("AllowCommandOnce", Decide("{\"decision\":\"AllowOnce\"}"));
            AssertEqual("AllowConversation", Decide("{\"decision\":\"AllowForConversation\"}"));
            AssertEqual("StandingCommandRule", Decide("{\"decision\":\"AllowAndRemember\"}"));
            AssertEqual("StandingCommandRule", Decide("{\"decision\":\"1\"}"), "a value nobody knows");
            AssertNull(AuthorityAct.ForTool("decide_cli_permission_request", "{\"decision\":1}").PersonOnly!.LendableKind, "a body that cannot be read counts as a part that cannot be lent");
            AssertEqual("", Decide("{\"decision\":\"deny\"}"), "denying takes no person");
            AssertNull(AuthorityAct.ForRoute("PUT", "/api/v1/conversations/{id}", "{\"Title\":\"x\"}").PersonOnly);
            AssertNull(AuthorityAct.ForRoute("PUT", "/api/v1/settings", "{\"MaxCaptains\":2}").PersonOnly);
            AssertEqual("ChangeSignIn", AuthorityAct.ForRoute("PUT", "/api/v1/settings", "{\"remoteControl\":{}}").PersonOnly?.Name);
            AssertNull(AuthorityAct.ForRoute("PUT", "/api/v1/captains/{id}/cli-permission-policy", "{\"Policy\":\"Refuse\"}").PersonOnly);
            AssertEqual("StandingCommandRule", AuthorityAct.ForRoute("POST", "/api/v1/captains", "{\"Name\":\"x\",\"CliPermissionPolicy\":\"Bypass\"}").PersonOnly?.Name, "a captain is not created past the rule for changing one");
            AssertEqual("StandingCommandRule", AuthorityAct.ForRoute("POST", "/api/v1/captains", "{\"Name\":\"x\",\"cliPermissionPolicy\":2}").PersonOnly?.Name, "nor with the policy as a number");
            AssertNull(AuthorityAct.ForRoute("POST", "/api/v1/captains", "{\"Name\":\"x\"}").PersonOnly);
            AssertNull(AuthorityAct.ForTool("create_cli_permission_rule", "{\"action\":\"Deny\"}").PersonOnly);
            AssertEqual("StandingCommandRule", AuthorityAct.ForTool("create_cli_permission_rule", "{}").PersonOnly?.Name, "a rule allows unless it says otherwise");

            string Decide(string json)
            {
                return AuthorityAct.ForTool("decide_cli_permission_request", json).PersonOnly?.Name ?? "";
            }
        }

        private static void InboxKinds()
        {
            List<string> declared = typeof(InboxItemKinds).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()!).OrderBy(n => n, StringComparer.Ordinal).ToList();
            AssertEqual(String.Join(",", declared), String.Join(",", InboxKindCatalog.All.Select(k => k.Name).OrderBy(n => n, StringComparer.Ordinal)), "one row per inbox kind");
            foreach (InboxKind kind in InboxKindCatalog.All)
            {
                AssertTrue(InboxKindCatalog.ForId(kind.IdPrefix + "x").Contains(kind), kind.Name + " is found by the id of its items");
                AssertEqual(kind.Options.Count > 0, kind.AnsweredIn.Count > 0, kind.Name + " says where it is answered when it has an answer");
            }
        }

        private static void InboxOptions()
        {
            foreach (InboxKind kind in InboxKindCatalog.All)
            {
                foreach (InboxOption option in kind.Options)
                {
                    foreach (AuthorityAct act in new[] { AuthorityAct.ForTool("answer_inbox_item", "{\"option\":\"" + option.Name + "\"}"), AuthorityAct.ForRoute("POST", "/api/v1/inbox/{id}/answer", "{\"option\":\"" + option.Name + "\"}") })
                    {
                        string where = kind.Name + " " + option.Name;
                        AssertEqual(option.PersonOnly, act.PersonOnly != null, where);
                        if (option.LendableKind != null && option.Name != "approve") AssertEqual(option.LendableKind, act.PersonOnly!.LendableKind, where);
                        if (option.PersonOnly && option.LendableKind == null) AssertNull(act.PersonOnly!.LendableKind, where + " is never lent");
                    }
                }
            }

            AssertEqual("UndeclaredAnswer", AuthorityAct.ForTool("answer_inbox_item", "{\"option\":\"do_it_anyway\"}").PersonOnly?.Name, "an answer nobody declared");
            AssertEqual("UndeclaredAnswer", AuthorityAct.ForTool("answer_inbox_item", "{}").PersonOnly?.Name, "no answer");
            AssertEqual("UndeclaredAnswer", AuthorityAct.ForTool("answer_inbox_item", "{\"itemId\":\"msn_x\",\"option\":\"approve_and_allow\"}").PersonOnly?.Name, "an answer of another kind of item");
            AssertEqual(LendableApprovalEnum.Proposal, AuthorityAct.ForTool("answer_inbox_item", "{\"itemId\":\"aap_x\",\"option\":\"approve\"}").PersonOnly?.LendableKind);
            AssertEqual(LendableApprovalEnum.MissionReview, AuthorityAct.ForTool("answer_inbox_item", "{\"itemId\":\"msn_x\",\"option\":\"approve\"}").PersonOnly?.LendableKind);
            AssertEqual("GrantAuthority", AuthorityAct.ForTool("answer_inbox_item", "{\"itemId\":\"aap_x\",\"option\":\"approve_and_allow\"}").PersonOnly?.Name);
        }

        private static void HostCommands()
        {
            PersonOnlyAct act = PersonOnlyActs.Rows.Single(a => a.Name == "RunHostCommand");
            AssertEqual(PersonOnlyAreaEnum.Hosts, act.Area);
            AssertTrue(act.NeedsElevation, "from every client");
            AssertTrue(act.StaysAtAdmiral, "refused through the Proxy and for a held account");
            AssertNull(act.LendableKind, "never lent");
            AssertEqual("CheckRunService.RunAsync, FleetActionService.StartRunAsync", act.CheckedIn, "the services that read the stored record");
            PersonOnlyAct store = PersonOnlyActs.Rows.Single(a => a.Name == "StoreHostCommand");
            AssertEqual(PersonOnlyAreaEnum.Hosts, store.Area);
            AssertTrue(store.NeedsElevation && store.StaysAtAdmiral, "storing a command is held like running one");
            AssertNull(store.LendableKind, "never lent");
            AssertEqual("PUT /api/v1/settings", String.Join(",", store.Operations.Select(o => o.Name)), "only the stored record says whether an edit sets a new command, but for the vessel the Admiral rebuilds itself from");
            AssertContains("FleetActionService.UpdateActionAsync", store.CheckedIn ?? String.Empty, "the services that compare the stored record");
            AssertEqual(3, PersonOnlyActs.Rows.Count(a => a.StaysAtAdmiral), "the acts that stay at the Admiral: running and storing a command, and a standing approval of them");
            PersonOnlyAct standing = PersonOnlyActs.Rows.Single(a => a.Name == "StandingApproval");
            AssertEqual(PersonOnlyAreaEnum.Approvals, standing.Area);
            AssertTrue(standing.NeedsElevation && standing.StaysAtAdmiral, "turning one on is held like running a command");
            AssertNull(standing.LendableKind, "never lent");
            AssertTrue(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", "/api/v1/standing-approvals"), "{}") == standing, "turning one on");
            AssertNull(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("DELETE", "/api/v1/standing-approvals/{id}"), "{}"), "revoking one stays with the role");
            foreach (string route in new[] { "/api/v1/harbors/{id}/probe", "/api/v1/workspace/vessels/{vesselId}/exec", "/api/v1/server/rebuild" })
                AssertTrue(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", route), "{}") == act, route + " always");
            AssertTrue(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", "/api/v1/check-runs"), "{\"CommandOverride\":\"make\"}") == act, "a check with a command override");
            AssertTrue(PersonOnlyActs.Match(PersonOnlyActs.ForTool("run_check"), "{\"commandOverride\":\"make\"}") == act, "the tool with a command override");
            AssertTrue(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", "/api/v1/check-runs"), "{\"CommandOverride\":5}") == act, "an override that cannot be read");
            AssertNull(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", "/api/v1/check-runs"), "{\"Type\":\"Build\"}"), "a check of the profile's command");
            AssertNull(PersonOnlyActs.Match(PersonOnlyActs.ForRoute("POST", "/api/v1/check-runs"), "{\"CommandOverride\":\"  \"}"), "a blank override");
            AssertNull(PersonOnlyActs.Match(PersonOnlyActs.ForTool("run_check"), "{}"), "the tool without one");
            foreach (string blocked in new[] { "/api/v1/harbors/hbr_1/probe", "/api/v1/workspace/vessels/vsl_1/exec" })
                AssertNotNull(RelayedTrafficGuard.RefuseRoute("POST", blocked), blocked + " is refused through the Proxy");
        }

        private static void SettingsSentBack()
        {
            ArmadaSettings stored = new ArmadaSettings();
            stored.RemoteControl.Password = "kept-secret";
            SettingsUpdateRequest sent = new SettingsUpdateRequest
            {
                MaxCaptains = 7,
                Permissions = JsonSerializer.Deserialize<CliPermissionSettings>(JsonSerializer.Serialize(stored.Permissions)),
                RemoteControl = JsonSerializer.Deserialize<RemoteControlSettings>(JsonSerializer.Serialize(stored.RemoteControl))
            };
            sent.RemoteControl!.Password = "***";
            AssertNull(Act(), "only the number of captains changes");
            sent.RemoteControl.TunnelUrl = "wss://other.example/tunnel";
            AssertEqual("ChangeSignIn", Act());
            sent.RemoteControl = null;
            sent.Permissions!.PromptParkSeconds += 1;
            AssertEqual("StandingCommandRule", Act());
            AssertEqual("ChangeSignIn", AuthorityAct.ForRoute("PUT", SettingsActBody.Route, SettingsActBody.WithoutUnchanged("{\"remoteControl\":7}", stored, "***", new JsonSerializerOptions { PropertyNameCaseInsensitive = true })).PersonOnly?.Name, "a body nobody can read");

            // Every person-only group is judged, also when the body carries the stored permissions back (sec3).
            sent.Permissions = JsonSerializer.Deserialize<CliPermissionSettings>(JsonSerializer.Serialize(stored.Permissions));
            sent.Verification = new VerificationSettings();
            AssertNull(Act(), "the stored detection rates sent back");
            sent.Verification.MinDetectionRate.Premium = 0.1;
            AssertEqual("SetDetectionRate", Act(), "a lower detection rate next to the stored permissions");
            sent.Verification = null;

            sent.SelfVesselId = "  ";
            AssertNull(Act(), "no vessel to rebuild from, as stored");
            sent.SelfVesselId = "vsl_other";
            AssertEqual("StoreHostCommand", Act(), "the vessel the Admiral rebuilds itself from");
            stored.SelfVesselId = "vsl_other";
            AssertNull(Act(), "the stored vessel sent back");
            sent.SelfVesselId = null;

            sent.Weathertop = JsonSerializer.Deserialize<WeathertopSettings>(JsonSerializer.Serialize(stored.Weathertop));
            sent.Weathertop!.RefreshIntervalMinutes = stored.Weathertop.RefreshIntervalMinutes + 5;
            AssertNull(Act(), "how often prices are read");
            sent.Weathertop.BaseUrl = "https://prices.example";
            AssertEqual("ChangeBudget", Act(), "where the prices of cost budgets come from");
            sent.Weathertop.BaseUrl = stored.Weathertop.BaseUrl;
            sent.Weathertop.Enabled = !stored.Weathertop.Enabled;
            AssertEqual("ChangeBudget", Act(), "turning the prices off");
            sent.Weathertop = null;

            stored.BlackBox.Storage.S3.SecretKey = "stored-s3-secret";
            sent.BlackBox = Armada.Core.BlackBox.BlackBoxSettingsSecrets.Mask(stored.BlackBox, "***");
            sent.BlackBox.CaptureTimeoutMs = stored.BlackBox.CaptureTimeoutMs + 1;
            AssertNull(Act(), "the black box as read, with its secret masked");
            sent.BlackBox.Storage.S3.Endpoint = "https://bucket.example";
            AssertEqual("ChangeRecordDestination", Act(), "another place for the records of every tenant");
            sent.BlackBox = Armada.Core.BlackBox.BlackBoxSettingsSecrets.Mask(stored.BlackBox, "***");
            sent.BlackBox.SummaryEndpointId = "mep_other";
            AssertEqual("ChangeRecordDestination", Act(), "another endpoint that reads the records");
            sent.BlackBox = null;

            AssertNull(Raw("{\"RuntimeLogins\":{\"VerifyIntervalMinutes\":" + (stored.RuntimeLogins.VerifyIntervalMinutes + 1) + "}}"), "how often logins are checked");
            AssertEqual("ChangeRecordDestination", Raw("{\"RuntimeLogins\":{\"Launch\":{\"InheritedCredentialVariables\":[]}}}"), "host keys that are no longer stripped");
            AssertEqual("ChangeRecordDestination", Raw("{\"RuntimeLogins\":{\"ManagedRoot\":\"/tmp/elsewhere\"}}"), "another folder for login directories");
            AssertNull(Raw("{\"RuntimeLogins\":{\"Launch\":{\"InheritedCredentialVariables\":" + JsonSerializer.Serialize(stored.RuntimeLogins.Launch.InheritedCredentialVariables) + "}}}"), "the stored list sent back");

            string? Raw(string body)
            {
                return AuthorityAct.ForRoute("PUT", SettingsActBody.Route, SettingsActBody.WithoutUnchanged(body, stored, "***", new JsonSerializerOptions { PropertyNameCaseInsensitive = true })).PersonOnly?.Name;
            }

            string? Act()
            {
                return AuthorityAct.ForRoute("PUT", SettingsActBody.Route, SettingsActBody.WithoutUnchanged(JsonSerializer.Serialize(sent), stored, "***", new JsonSerializerOptions())).PersonOnly?.Name;
            }
        }

        private static void KindsOfCallers()
        {
            AssertEqual(AuthorityCallerEnum.Personal, CallerKinds.Of(Caller("Session")), "a caller whose credential has no kind is no person");
            AssertEqual(AuthorityCallerEnum.Personal, CallerKinds.Of(Caller("Mcp")));
            AssertEqual(AuthorityCallerEnum.Personal, CallerKinds.Of(null));
            AssertEqual(AuthorityCallerEnum.Personal, KindOf(CredentialKindEnum.Personal));
            AssertEqual(AuthorityCallerEnum.Harness, KindOf(CredentialKindEnum.Harness));
            AssertEqual(AuthorityCallerEnum.Harbor, KindOf(CredentialKindEnum.Harbor));
            AssertEqual(AuthorityCallerEnum.Provisioning, KindOf(CredentialKindEnum.Provisioning));
            AuthContext session = Caller("Bearer");
            session.CredentialKind = CredentialKindEnum.Session;
            AssertEqual(AuthorityCallerEnum.Person, CallerKinds.Of(session));
            session.EmployeeId = "emp_x";
            AssertEqual(AuthorityCallerEnum.Employee, CallerKinds.Of(session), "the employee decides who is calling");
            AuthContext mission = Caller("Session");
            mission.MissionId = "msn_x";
            AssertEqual(AuthorityCallerEnum.Employee, CallerKinds.Of(mission));
        }

        private static AuthorityCallerEnum KindOf(CredentialKindEnum kind)
        {
            AuthContext caller = Caller("Bearer");
            caller.CredentialKind = kind;
            return CallerKinds.Of(caller);
        }

        private static async Task EveryOperationRefusesAsync(AuthorityFixture fx)
        {
            List<string> reached = new List<string>();
            int judged = 0;
            foreach (PersonOnlyOperation operation in PersonOnlyActs.Rows.SelectMany(a => a.Operations))
            {
                string json = _Bodies.First(b => operation.AppliesTo(b));
                string[] parts = operation.Name.Split(' ');
                AuthorityAct act = operation.Surface == PersonOnlySurfaceEnum.Route ? AuthorityAct.ForRoute(parts[0], parts[1], json)
                    : operation.Surface == PersonOnlySurfaceEnum.Tool ? AuthorityAct.ForTool(operation.Name, json)
                    : AuthorityAct.ForCommand(operation.Name, new AuthorizationRequirement("Backup", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly), json);
                foreach (AuthContext caller in Tokens(fx))
                {
                    judged++;
                    AuthorityDecision decision = await fx.Authority.EvaluateAsync(caller, act);
                    bool provisions = caller.CredentialKind == CredentialKindEnum.Provisioning && act.PersonOnly!.AllowsProvisioning;
                    if (decision.IsAllowed != provisions || !provisions && decision.Code != AuthorityDecisionTable.PersonOnlyCode)
                        reached.Add(operation.Surface + " " + operation.Name + " by " + (caller.CredentialKind?.ToString() ?? caller.AuthMethod) + ": " + decision.Outcome + " " + decision.Reason);
                }

                AssertTrue((await fx.Authority.EvaluateAsync(Admin("Session", CredentialKindEnum.Session), act)).IsAllowed, "a person may: " + operation.Name);
            }

            AssertTrue(judged > 200, "judged " + judged);
            AssertEqual("", String.Join("; ", reached));
        }

        private static async Task ElevationAsync(AuthorityFixture fx)
        {
            AuthContext session = Admin("Session", CredentialKindEnum.Session);
            session.ElevatedUntilUtc = null;
            AssertFalse(CallerKinds.IsElevated(session, DateTime.UtcNow));
            session.ElevatedUntilUtc = DateTime.UtcNow.AddSeconds(-1);
            AssertFalse(CallerKinds.IsElevated(session, DateTime.UtcNow), "stale");
            AuthorityDecision decision = await fx.Authority.EvaluateAsync(session, AuthorityAct.ForRoute("POST", "/api/v1/users", "{}"));
            AssertFalse(decision.IsAllowed, "a session without a fresh elevation");
            session.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(1);
            AssertTrue(CallerKinds.IsElevated(session, DateTime.UtcNow));
            foreach (PersonOnlyAct act in PersonOnlyActs.Rows.Where(a => a.Area == PersonOnlyAreaEnum.Secrets || a.Area == PersonOnlyAreaEnum.Identity))
                AssertTrue(act.NeedsElevation || act.Name == "ChangeOwnPassword", act.Name + " needs an elevation");
        }

        private static IEnumerable<AuthContext> Tokens(AuthorityFixture fx)
        {
            yield return Admin("Bearer", CredentialKindEnum.Harness);
            yield return Admin("Bearer", CredentialKindEnum.Personal);
            yield return Admin("Bearer", CredentialKindEnum.Harbor);
            yield return Admin("Bearer", CredentialKindEnum.Provisioning);
            yield return Admin("Bearer", null);
            yield return Admin("Mcp", null);
            AuthContext run = Admin("Session", CredentialKindEnum.Session);
            run.EmployeeId = fx.Vp.Id;
            yield return run;
            AuthContext mission = Admin("Session", null);
            mission.MissionId = "msn_x";
            yield return mission;
            AuthContext conversation = Admin("Session", null);
            conversation.ConversationId = "ath_x";
            yield return conversation;
        }

        private static AuthContext Admin(string method, CredentialKindEnum? kind)
        {
            AuthContext admin = Caller(method, true);
            admin.CredentialKind = kind;
            admin.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(5);
            return admin;
        }

        private static AuthContext Caller(string method, bool admin = false)
        {
            return AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_employees_admin_a", admin, admin, method);
        }

        private static TestCaseDescriptor Pure(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fixture = await AuthorityFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
