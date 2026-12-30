namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The edges of get_secret that <see cref="SecretFetchSuite"/> leaves out: the arguments of the tool, a source that fails or
    /// hangs, a turn that is over, a request that chat began and a person let go on, the rules of a mission, and what is pushed or
    /// stored after a fetch. The values open nothing.
    /// </summary>
    public sealed class SecretFetchEdgesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretFetchEdges";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secrets on demand, edges", new List<TestCaseDescriptor>
            {
                Case("tool_arguments", "The tool refuses an omitted, null, empty or blank name, trims a name, takes any reason, and answers with the value as it is", TestTags.Negative, ToolArgumentsAsync),
                Case("reason_in_the_log", "The log names the secret and the reason, on one line, and never a value", TestTags.Negative, LogAsync),
                Case("source_fails", "A source that fails or has too short a value gives an answer without a value and no use, and a later fetch works", TestTags.Negative, SourceFailsAsync),
                Case("cancelled", "A fetch that is cancelled while the source hangs ends, records no use and hands out nothing", TestTags.Negative, CancelledAsync),
                Case("at_the_same_time", "Fetches at the same time each get the value and are each a use", TestTags.Reliability, ParallelAsync),
                Case("turn_over", "The caller of a turn that is over gets nothing, and neither does it through the next turn", TestTags.Negative, TurnOverAsync),
                Case("outsider_joins", "A person's turn loses its secrets once it holds a message from chat", TestTags.Negative, OutsiderJoinsAsync),
                Case("chat_then_permission", "A person's answer to a permission prompt does not turn a request from chat into one of a person", TestTags.Negative, ChatThenPermissionAsync),
                Case("chain_ends", "A grant that was passed down ends in conversations with the grant it came from", TestTags.Negative, ChainAsync),
                Case("hosted", "A hosted Admiral gives a conversation no value that it keeps itself", TestTags.Negative, HostedAsync),
                Case("other_tenant", "A secret of another tenant is answered exactly like one that does not exist", TestTags.Negative, OtherTenantAsync),
                Case("mission_rules", "A mission of a shadow run, and brokered, registry, expired and other-duty grants of a mission, give nothing", TestTags.Negative, MissionRulesAsync),
                Case("mission_advice", "A mission that is refused is told what to change, once for each reason, and one grant that covers it is enough", TestTags.Negative, MissionAdviceAsync),
                Case("mission_harbor", "A mission on a Harbor gets a value of the Admiral only when the grant names that Harbor", TestTags.Positive, MissionHarborAsync),
                Case("push_check", "A commit that holds a fetched value is found before a push, for the mission that fetched it and for one that the conversation started", TestTags.Positive, PushCheckAsync),
                Case("stored_after_fetch", "After a fetch, a permission prompt, an event and the arguments of a tool call hold the mark and not the value", TestTags.Positive, StoredAsync)
            });
        }

        private static async Task ToolArgumentsAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            // Characters that JSON, HTML and a shell change, and a line end inside.
            string value = SecretGrantFixture.Canary() + "&<'\"\\>\nsecond line " + Guid.NewGuid().ToString("N");
            SecretGrant grant = await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            AuthContext caller = fx.CallerOf(await fx.TurnAsync().ConfigureAwait(false));
            Func<JsonElement?, Task<object>> tool = Tool(fx.Fetch);

            foreach (string? arguments in new[] { null, "null", "{}", "{\"secret\":null}", "{\"secret\":\"\"}", "{\"secret\":\"  \\t \"}", "{\"reason\":\"no name\"}" })
            {
                McpToolError refused = (await CallAsync(tool, caller, arguments).ConfigureAwait(false) as McpToolError)!;
                AssertNotNull(refused, "an error for " + arguments);
                AssertContains("secret is required", JsonHelper.Serialize(refused), arguments);
            }

            AssertEqual(0, (await fx.UsesAsync().ConfigureAwait(false)).Count, "no use yet");
            string[] accepted = new[]
            {
                "{\"secret\":\"deploy\"}", "{\"secret\":\"  deploy \"}", "{\"secret\":\"" + grant.SecretId + "\"}",
                "{\"secret\":\"deploy\",\"reason\":null}", "{\"secret\":\"deploy\",\"reason\":\"\"}", "{\"secret\":\"deploy\",\"reason\":\"  \"}", "{\"secret\":\"deploy\",\"reason\":\"to deploy\"}"
            };
            foreach (string arguments in accepted)
            {
                object answer = await CallAsync(tool, caller, arguments).ConfigureAwait(false);
                AssertTrue(answer is string text && text.EndsWith(":\n" + value, StringComparison.Ordinal), "the value stands last and unchanged for " + arguments);
            }

            AssertEqual(accepted.Length, (await fx.UsesAsync().ConfigureAwait(false)).Count, "each answer is a use");
            object unknown = await CallAsync(tool, caller, "{\"secret\":\"payroll\"}").ConfigureAwait(false);
            AssertTrue(unknown is McpToolError, "a refusal is an error and not an empty success");
            AssertContains("An admin grants it to you in the vault", JsonHelper.Serialize(unknown));
            AssertContains("not available on this Admiral", JsonHelper.Serialize(await CallAsync(Tool(null), caller, "{\"secret\":\"deploy\"}").ConfigureAwait(false)));

            // The same tool for a person's own token: signing in is no way around the vault.
            AssertContains("reveals a secret in the vault", JsonHelper.Serialize(await CallAsync(tool, fx.Vault.Org.Admin, "{\"secret\":\"deploy\"}").ConfigureAwait(false)));
        }

        private static async Task LogAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            SecretGrant grant = await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            string file;
            using (LoggingModule logging = VaultFixtures.Logging(out file))
            {
                SecretFetchService fetch = new SecretFetchService(fx.Vault.Org.Db, fx.Vault.Planner, fx.Vault.Delivery, fx.Hosts, logging);
                AuthContext caller = fx.CallerOf(await fx.TurnAsync().ConfigureAwait(false));
                AssertEqual(value, (await fetch.GetAsync(caller, "deploy", "marker-one\nforged line").ConfigureAwait(false)).Value?.Value);
                AssertEqual(value, (await fetch.GetAsync(caller, "deploy", "marker-two " + value).ConfigureAwait(false)).Value?.Value);
                AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fetch.GetAsync(caller, value).ConfigureAwait(false)).Status, "the value given as a name");
            }

            string log = await File.ReadAllTextAsync(file).ConfigureAwait(false);
            AssertContains(grant.SecretId, log, "the log is the one that was written");
            AssertContains("marker-one forged line", log, "a reason stays on its line");
            AssertContains("marker-two [REDACTED]", log);
            AssertFalse(log.Contains(value, StringComparison.Ordinal), "never the value");
        }

        private static async Task SourceFailsAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string known = SecretGrantFixture.Canary();
            DeliveredSecrets.Register("run_known_" + Guid.NewGuid().ToString("N"), known);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            AuthContext caller = fx.CallerOf(await fx.TurnAsync().ConfigureAwait(false));
            FaultySecretProvider source = new FaultySecretProvider { Failure = "The store said 503 for " + known };
            SecretFetchService fetch = From(fx, source);

            AuthorityResult<FetchedSecret> answer = await fetch.GetAsync(caller, "deploy").ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, answer.Status);
            AssertNull(answer.Value);
            AssertContains("The store said 503 for [REDACTED]", answer.Message, "the reason, without a value that a store repeats");
            AssertContains("An admin can test the secret in the vault", answer.Message);

            source.Failure = null;
            string good = source.Value;
            source.Value = "hunter2";
            answer = await fetch.GetAsync(caller, "deploy").ConfigureAwait(false);
            AssertNull(answer.Value, "a value too short to take out of output");
            AssertContains("fewer than 8 characters", answer.Message);
            AssertFalse(answer.Message.Contains("hunter2", StringComparison.Ordinal));
            AssertEqual(0, (await fx.UsesAsync().ConfigureAwait(false)).Count, "nothing was handed out");

            source.Value = good;
            AssertEqual(good, (await fetch.GetAsync(caller, "deploy").ConfigureAwait(false)).Value?.Value, "asking again works, a failure is not kept");
            AssertEqual(1, (await fx.UsesAsync().ConfigureAwait(false)).Count);
        }

        private static async Task CancelledAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            AuthContext caller = fx.CallerOf(await fx.TurnAsync().ConfigureAwait(false));
            FaultySecretProvider source = new FaultySecretProvider { Hangs = true };
            SecretFetchService fetch = From(fx, source);
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task<AuthorityResult<FetchedSecret>> asked = fetch.GetAsync(caller, "deploy", null, stop.Token);
            await source.Asked.Task.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);
            AssertFalse(asked.IsCompleted, "it waits for the source");
            stop.Cancel();
            bool ended = false;
            try { await asked.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false); }
            catch (OperationCanceledException) { ended = true; }
            AssertTrue(ended, "it ends with the call");
            AssertEqual(0, (await fx.UsesAsync().ConfigureAwait(false)).Count, "no use");

            source.Hangs = false;
            AssertEqual(source.Value, (await fetch.GetAsync(caller, "deploy").ConfigureAwait(false)).Value?.Value, "the next call works");
        }

        private static async Task ParallelAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AuthorityResult<FetchedSecret>[] answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => fx.AskAsync(turn, "deploy"))).ConfigureAwait(false);
            AssertTrue(answers.All(a => a.Value?.Value == value), "every one has it");
            AssertEqual(8, (await fx.UsesAsync().ConfigureAwait(false)).Select(u => u.Id).Distinct().Count(), "and every one is recorded");
        }

        private static async Task TurnOverAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            TurnSecretDelivery secrets = new TurnSecretDelivery(fx.Vault.Org.Db, fx.Vault.Planner, fx.Vault.Delivery, fx.Hosts, LocalLogging.Create());
            Turn first = await fx.TurnAsync(place: false).ConfigureAwait(false);
            IAsyncDisposable? launch = await secrets.PrepareAsync(new RunToken { TurnId = first.Id, EmployeeId = fx.Employee.Id }, new TestAgentRuntime(LocalLogging.Create())).ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(first, "deploy").ConfigureAwait(false)).Value?.Value, "while it runs");
            await launch!.DisposeAsync().ConfigureAwait(false);
            AssertTrue((await fx.UsesAsync().ConfigureAwait(false)).Single().EndedUtc.HasValue, "its use is closed");
            await fx.RefusedAsync(first, "deploy", "Try again in a new turn").ConfigureAwait(false);

            Turn second = await fx.TurnAsync().ConfigureAwait(false);
            await fx.RefusedAsync(first, "deploy", "Try again in a new turn").ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(second, "deploy").ConfigureAwait(false)).Value?.Value, "the next turn has its own");
        }

        private static async Task OutsiderJoinsAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.AskAsync(turn, "deploy").ConfigureAwait(false)).Status, "a person alone");
            await fx.HoldAsync(turn).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.AskAsync(turn, "deploy").ConfigureAwait(false)).Status, "a second message of a person changes nothing");
            await FromChatAsync(fx, turn, await fx.HoldAsync(turn).ConfigureAwait(false)).ConfigureAwait(false);
            await fx.RefusedAsync(turn, "deploy", "Slack or Teams", "from outside Armada").ConfigureAwait(false);
        }

        private static async Task ChatThenPermissionAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            // The way itself works for a person, so that the refusal below is for the chat message and nothing else.
            await fx.TurnAsync().ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(await AnswerAsync(fx).ConfigureAwait(false), "deploy").ConfigureAwait(false)).Value?.Value, "a person's request");

            Turn chat = await fx.TurnAsync().ConfigureAwait(false);
            EmployeeInboxItem item = (await fx.Vault.Org.Db.EmployeeInbox.EnumerateByTurnAsync(chat.Id).ConfigureAwait(false)).Single();
            await FromChatAsync(fx, chat, item).ConfigureAwait(false);
            Turn next = await AnswerAsync(fx).ConfigureAwait(false);
            await fx.RefusedAsync(next, "deploy", "Slack or Teams", "from outside Armada").ConfigureAwait(false);
            await fx.RefusedAsync(await AnswerAsync(fx).ConfigureAwait(false), "deploy", "Slack or Teams").ConfigureAwait(false);
        }

        private static async Task ChainAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.Vault.SecretAsync("deploy", SecretKindEnum.Token, value).ConfigureAwait(false);
            SecretGrant source = await fx.Vault.GrantAsync("deploy", fx.Vault.Org.Vp, r => { SecretFetchFixture.Everywhere(r); r.Delegable = true; }).ConfigureAwait(false);
            AuthorityResult<SecretGrant> passed = await fx.Vault.Grants.GrantAsync(fx.Vault.Org.RunOf(fx.Vault.Org.Vp), fx.Vault.Request("deploy", fx.Employee, SecretFetchFixture.Everywhere)).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Ok, passed.Status, passed.Message);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(turn, "deploy").ConfigureAwait(false)).Value?.Value, "a grant of a manager counts");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.Vault.Grants.RevokeAsync(fx.Vault.Org.Grantor, source.Id).ConfigureAwait(false)).Status);
            await fx.RefusedAsync(turn, "deploy", "passed down from no longer gives it", "An admin can grant the secret again").ConfigureAwait(false);
        }

        private static async Task HostedAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            await fx.GiveAsync("deploy", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            fx.Vault.Planner.Hosted = true;
            await fx.RefusedAsync(turn, "deploy", "This Admiral is hosted", "Keep the secret on a Harbor").ConfigureAwait(false);
            fx.Vault.Planner.Hosted = false;
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await fx.AskAsync(turn, "deploy").ConfigureAwait(false)).Status, "only that rule stood in the way");
        }

        private static async Task OtherTenantAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            Secret theirs = await fx.Vault.Vault.CreateAsync(EmployeeFixture.TenantB, "theirs", SecretKindEnum.Token, value, null, fx.Vault.Org.Employees.AdminB.UserId).ConfigureAwait(false);
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            string missing = (await fx.AskAsync(turn, "nothing").ConfigureAwait(false)).Message;
            foreach (string name in new[] { theirs.Id, "theirs" })
            {
                await fx.RefusedAsync(turn, name, "You hold no grant").ConfigureAwait(false);
                AssertEqual(missing.Replace("nothing", name, StringComparison.Ordinal), (await fx.AskAsync(turn, name).ConfigureAwait(false)).Message, "nothing tells that it exists");
            }
        }

        private static async Task MissionRulesAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            Voyage shadow = await fx.Vault.Org.Db.Voyages.CreateAsync(new Voyage(ShadowRuns.TitlePrefix + "one") { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, IsEvaluation = true }).ConfigureAwait(false);
            await MissionRefusedAsync(fx, await MissionAsync(fx, m => m.VoyageId = shadow.Id).ConfigureAwait(false), "deploy", "A shadow run only reads", "Do this work in a normal mission").ConfigureAwait(false);

            Mission mission = await MissionAsync(fx).ConfigureAwait(false);
            AssertEqual(value, (await fx.Fetch.GetAsync(MissionCaller(fx, mission), "deploy").ConfigureAwait(false)).Value?.Value, "a grant for every vessel covers a mission");
            await MissionRefusedAsync(fx, mission, "payroll", "payroll", "An admin grants it to you in the vault, for the vessel of this mission").ConfigureAwait(false);

            await fx.GiveAsync("brokered", SecretGrantFixture.Canary(), r => { r.DeliveryMode = SecretDeliveryModeEnum.Brokered; r.VariableName = null; }).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "brokered", "The value stays with Armada").ConfigureAwait(false);
            await fx.GiveAsync("judges", SecretGrantFixture.Canary(), r => r.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Duty, nameof(DutyEnum.Judge)))).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "judges", "covers the duties Judge and not Build", "An admin can widen the grant").ConfigureAwait(false);

            Secret key = await fx.Vault.SecretAsync("registry", SecretKindEnum.RegistryKey).ConfigureAwait(false);
            await StoreAsync(fx, key, g => g.Scopes.Add(new SecretGrantScope(SecretGrantScopeKindEnum.Registry, "reg_test"))).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "registry", "publishing to a registry").ConfigureAwait(false);
            Secret old = await fx.Vault.SecretAsync("expired").ConfigureAwait(false);
            await StoreAsync(fx, old, g => g.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1)).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "expired", "The grant has expired").ConfigureAwait(false);

            AuthContext other = fx.Vault.Org.RunOf(fx.Vault.Org.Builder);
            other.MissionId = mission.Id;
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await fx.Fetch.GetAsync(other, "deploy").ConfigureAwait(false)).Status, "another employee than the mission's");
        }

        private static async Task MissionAdviceAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Mission mission = await MissionAsync(fx).ConfigureAwait(false);

            // Two grants of one secret that fail for one reason, and then a third that fails for another.
            string value = SecretGrantFixture.Canary();
            Secret shared = await fx.Vault.SecretAsync("shared", SecretKindEnum.Token, value).ConfigureAwait(false);
            await StoreAsync(fx, shared, g => { g.Scopes[0].Value = fx.Vault.Org.Vessel2.Id; g.VariableName = "FIRST_KEY"; }).ConfigureAwait(false);
            await StoreAsync(fx, shared, g => { g.Scopes[0].Value = fx.Vault.Org.Vessel2.Id; g.VariableName = "SECOND_KEY"; }).ConfigureAwait(false);
            string vessel = "The grant does not cover this vessel. An admin can grant it for this vessel in the vault.";
            AssertEqual("The secret shared is not available here. " + vessel, (await fx.Fetch.GetAsync(MissionCaller(fx, mission), "shared").ConfigureAwait(false)).Message, "one reason is given once");
            await StoreAsync(fx, shared, g => { g.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1); g.VariableName = "THIRD_KEY"; }).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "shared", vessel, "The grant has expired. An admin can grant the secret again in the vault.").ConfigureAwait(false);
            await StoreAsync(fx, shared, g => g.VariableName = "FOURTH_KEY").ConfigureAwait(false);
            AssertEqual(value, (await fx.Fetch.GetAsync(MissionCaller(fx, mission), "shared").ConfigureAwait(false)).Value?.Value, "one grant that covers the mission is enough");

            await fx.GiveAsync("brokered", SecretGrantFixture.Canary(), r => { r.DeliveryMode = SecretDeliveryModeEnum.Brokered; r.VariableName = null; }).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "brokered", "An admin can grant it as a variable or a file in the vault.").ConfigureAwait(false);

            SecretGrant aged = await fx.GiveAsync("aged", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Secret secret = (await fx.Vault.Vault.ReadAsync(SecretGrantFixture.Tenant, aged.SecretId).ConfigureAwait(false))!;
            secret.ExpiresUtc = DateTime.UtcNow.AddMinutes(-1);
            await fx.Vault.Org.Db.VaultSecrets.UpdateAsync(secret, null).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "aged", "The secret expired at", "An admin can renew it in the vault.").ConfigureAwait(false);

            fx.Employee.Status = EmployeeStatusEnum.Frozen;
            await fx.Vault.Org.Db.Employees.UpdateAsync(fx.Employee).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "shared", "is frozen", "An admin can make the employee active again.").ConfigureAwait(false);
            fx.Employee.Status = EmployeeStatusEnum.Active;
            fx.Employee.RuntimeKind = EmployeeRuntimeKindEnum.Remote;
            await fx.Vault.Org.Db.Employees.UpdateAsync(fx.Employee).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "shared", "A remote employee never receives a secret", "Give this work to an employee that runs in Armada.").ConfigureAwait(false);
        }

        private static async Task MissionHarborAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            Harbor near = await fx.Vault.Org.Db.Harbors.CreateAsync(new Harbor { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, Name = "near" }).ConfigureAwait(false);
            StubHarborSecretWatch watch = new StubHarborSecretWatch();
            fx.Vault.Delivery.HarborWatch = watch;
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("named", value, r => r.HarborId = near.Id).ConfigureAwait(false);
            await fx.GiveAsync("kept", SecretGrantFixture.Canary()).ConfigureAwait(false);
            Mission mission = await MissionAsync(fx, m => m.AssignedHarborId = near.Id).ConfigureAwait(false);
            await MissionRefusedAsync(fx, mission, "kept", "does not let it be sent to Harbor " + near.Id).ConfigureAwait(false);
            AssertEqual(0, watch.Told.Count, "the Harbor heard of nothing");
            AssertEqual(value, (await fx.Fetch.GetAsync(MissionCaller(fx, mission), "named").ConfigureAwait(false)).Value?.Value);
            AssertEqual(value, watch.Told.Single().Value.Value, "the Harbor watches for it");
            AssertEqual(near.Id, (await fx.UsesAsync().ConfigureAwait(false)).Single().HarborId, "the use names the host");

            // Where the process really is counts for more than where the mission was assigned.
            using IDisposable place = fx.Hosts.Place(mission.Id, "hbr_elsewhere");
            await MissionRefusedAsync(fx, mission, "named", "does not let it be sent to Harbor hbr_elsewhere").ConfigureAwait(false);
        }

        private static async Task PushCheckAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string inMission = SecretGrantFixture.Canary();
            string inTurn = SecretGrantFixture.Canary();
            await fx.GiveAsync("mission-key", inMission).ConfigureAwait(false);
            await fx.GiveAsync("turn-key", inTurn).ConfigureAwait(false);
            Turn turn = await LineageTurnAsync(fx).ConfigureAwait(false);
            Mission mission = await MissionAsync(fx).ConfigureAwait(false);
            Mission started = await MissionAsync(fx, m => m.LineageId = turn.LineageId).ConfigureAwait(false);
            CommitSecretCheck check = new CommitSecretCheck(fx.Vault.Org.Db, LocalLogging.Create(), new StoredSecretProvider(fx.Vault.Vault), null);

            string repository = TestTemp.NewDirectory("fetched-secrets");
            await HarborDockGitFixture.GitAsync(repository, "init", "-q").ConfigureAwait(false);
            foreach (string[] setting in new[] { new[] { "user.name", "Test" }, new[] { "user.email", "test@example.invalid" }, new[] { "commit.gpgsign", "false" } })
                await HarborDockGitFixture.GitAsync(repository, "config", setting[0], setting[1]).ConfigureAwait(false);
            string start = await HarborDockGitFixture.CommitFileAsync(repository, "start.txt", "start\n", "Start").ConfigureAwait(false);
            string first = await HarborDockGitFixture.CommitFileAsync(repository, "mission.env", "KEY=" + inMission + "\n", "One").ConfigureAwait(false);
            string second = await HarborDockGitFixture.CommitFileAsync(repository, "turn.env", "KEY=" + inTurn + "\n", "Two").ConfigureAwait(false);

            AssertNull(await check.FindAsync(CommitSecretWork.Of(mission), null, repository, first, new[] { start }).ConfigureAwait(false), "before the fetch nothing links the value to the mission");
            AssertEqual(inMission, (await fx.Fetch.GetAsync(MissionCaller(fx, mission), "mission-key").ConfigureAwait(false)).Value?.Value);
            CommitSecretHold? hold = await check.FindAsync(CommitSecretWork.Of(mission), null, repository, first, new[] { start }).ConfigureAwait(false);
            AssertEqual("mission.env " + first, hold?.File + " " + hold?.Commit, "the mission's own fetch");

            AssertNull(await check.FindAsync(CommitSecretWork.Of(started), null, repository, second, new[] { first }).ConfigureAwait(false), "before the turn fetched");
            AssertEqual(inTurn, (await fx.AskAsync(turn, "turn-key").ConfigureAwait(false)).Value?.Value);
            hold = await check.FindAsync(CommitSecretWork.Of(started), null, repository, second, new[] { first }).ConfigureAwait(false);
            AssertEqual("turn.env " + second, hold?.File + " " + hold?.Commit, "a mission of the conversation's request");
        }

        private static async Task StoredAsync()
        {
            using SecretFetchFixture fx = await SecretFetchFixture.CreateAsync().ConfigureAwait(false);
            string value = SecretGrantFixture.Canary();
            await fx.GiveAsync("deploy", value).ConfigureAwait(false);
            string input = "{\"command\":\"deploy --with " + value + "\"}";
            JsonElement arguments = JsonSerializer.Deserialize<JsonElement>(input);
            AssertContains(value, McpDeliveredSecrets.Clean(arguments)!.Value.GetRawText(), "nobody watches for it before the fetch");
            Turn turn = await fx.TurnAsync().ConfigureAwait(false);
            AssertEqual(value, (await fx.AskAsync(turn, "deploy").ConfigureAwait(false)).Value?.Value);

            // The command that uses the value asks for permission, so the prompt is stored and shown.
            CliPermissionService permissions = new CliPermissionService(fx.Vault.Org.Db, new ArmadaSettings(), LocalLogging.Create()) { PromptTimeoutOverride = TimeSpan.FromMilliseconds(50) };
            CliPermissionPromptContext context = new CliPermissionPromptContext { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, ConversationId = fx.Thread.Id, EmployeeId = fx.Employee.Id };
            CliPermissionPromptOutcome outcome = await permissions.PromptAsync(context, "Bash", input).ConfigureAwait(false);
            CliPermissionRequest request = (await fx.Vault.Org.Db.CliPermissionRequests.ReadAsync(outcome.Request!.Id).ConfigureAwait(false))!;
            AssertContains("deploy --with [REDACTED]", request.InputText, "the prompt shows the command");
            AssertFalse(JsonHelper.Serialize(request).Contains(value, StringComparison.Ordinal), "and no field of it the value");

            ArmadaEvent stored = await fx.Vault.Org.Db.Events.CreateAsync(new ArmadaEvent("test.fetched", "used " + value) { TenantId = SecretGrantFixture.Tenant, Payload = input }).ConfigureAwait(false);
            stored = (await fx.Vault.Org.Db.Events.ReadAsync(stored.Id).ConfigureAwait(false))!;
            AssertEqual("used [REDACTED]", stored.Message);
            AssertContains("deploy --with [REDACTED]", stored.Payload ?? "");
            AssertContains("deploy --with [REDACTED]", McpDeliveredSecrets.Clean(arguments)!.Value.GetRawText(), "the arguments of a tool of Armada");
        }

        // The handler that the server registers for get_secret.
        private static Func<JsonElement?, Task<object>> Tool(SecretFetchService? fetch)
        {
            Func<JsonElement?, Task<object>>? tool = null;
            McpSecretGrantTools.Register((name, description, schema, handler) => { if (name == "get_secret") tool = handler; }, null, fetch);
            AssertNotNull(tool, "the tool is registered");
            return tool!;
        }

        private static async Task<object> CallAsync(Func<JsonElement?, Task<object>> tool, AuthContext caller, string? arguments)
        {
            using (RpcCallContext.Push(McpCaller.Context(caller)))
                return await tool(arguments == null ? null : JsonSerializer.Deserialize<JsonElement>(arguments)).ConfigureAwait(false);
        }

        private static SecretFetchService From(SecretFetchFixture fx, ISecretProvider source)
        {
            return new SecretFetchService(fx.Vault.Org.Db, fx.Vault.Planner, new SecretDeliveryService(fx.Vault.Org.Db, source), fx.Hosts, LocalLogging.Create());
        }

        private static async Task FromChatAsync(SecretFetchFixture fx, Turn turn, EmployeeInboxItem item)
        {
            AssertTrue(await fx.Vault.Org.Db.ChatEvents.TryCreateAsync(new ChatEvent
            {
                TenantId = turn.TenantId, ConnectionId = "ccn_test", EventKey = item.Id, ConversationId = fx.Thread.Id, ConversationMessageId = item.MessageId, Text = "hello"
            }).ConfigureAwait(false), "the message came from chat");
        }

        // A person's turn under way that belongs to a lineage, as every turn of a conversation does in a running Admiral.
        private static async Task<Turn> LineageTurnAsync(SecretFetchFixture fx)
        {
            string userId = fx.Vault.Org.Admin.UserId!;
            Lineage lineage = await fx.Vault.Org.Db.Lineages.CreateAsync(new Lineage { TenantId = SecretGrantFixture.Tenant, RootReference = fx.Thread.Id }).ConfigureAwait(false);
            Captain captain = await fx.Vault.Org.Db.Captains.CreateAsync(new Captain("lineage-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = SecretGrantFixture.Tenant, UserId = userId }).ConfigureAwait(false);
            Turn turn = await new TurnService(fx.Vault.Org.Db, LocalLogging.Create()).CreateAsync(new Turn
            {
                TenantId = SecretGrantFixture.Tenant, UserId = userId, ConversationId = fx.Thread.Id, CaptainId = captain.Id, EmployeeId = fx.Employee.Id, LineageId = lineage.Id
            }).ConfigureAwait(false);
            AssertTrue(await fx.Vault.Org.Db.Turns.TryClaimAsync(turn.Id, captain.Id, 32, 64).ConfigureAwait(false), "the turn started");
            await fx.HoldAsync(turn).ConfigureAwait(false);
            fx.Hosts.Place(turn.Id, null);
            return turn;
        }

        // A permission prompt of the turn that started last, a person's answer, and the turn that the answer starts.
        private static async Task<Turn> AnswerAsync(SecretFetchFixture fx)
        {
            await Task.Delay(20).ConfigureAwait(false);
            CliPermissionRequest request = await fx.Vault.Org.Db.CliPermissionRequests.CreateAsync(new CliPermissionRequest
            {
                TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, ConversationId = fx.Thread.Id, ToolName = "Bash", InputText = "{}", SummaryText = "ls"
            }).ConfigureAwait(false);
            AssertTrue(await fx.Vault.Org.Db.CliPermissionRequests.TryDecideAsync(request.Id, CliPermissionRequestStatusEnum.Allowed, CliPermissionDecisionSourceEnum.Approver, null, fx.Vault.Org.Admin.UserId, null).ConfigureAwait(false), "decided");
            await Task.Delay(20).ConfigureAwait(false);
            return await fx.TurnAsync(TurnKindEnum.FollowUp, i => { i.Kind = InboxItemKindEnum.Note; i.MessageId = null; i.SenderUserId = null; i.DedupeKey = CliPermissionService.AnswerNoteKey + request.Id; }).ConfigureAwait(false);
        }

        private static Task<SecretGrant> StoreAsync(SecretFetchFixture fx, Secret secret, Action<SecretGrant> change)
        {
            SecretGrant grant = new SecretGrant
            {
                TenantId = SecretGrantFixture.Tenant, SecretId = secret.Id, EmployeeId = fx.Employee.Id, VariableName = "TEST_KEY", GrantedByUserId = fx.Vault.Org.Grantor.UserId,
                Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any) }
            };
            change(grant);
            return fx.Vault.Org.Db.SecretGrants.CreateAsync(grant);
        }

        private static Task<Mission> MissionAsync(SecretFetchFixture fx, Action<Mission>? change = null)
        {
            Mission mission = new Mission("fetch") { TenantId = SecretGrantFixture.Tenant, UserId = fx.Vault.Org.Admin.UserId, EmployeeId = fx.Employee.Id, Duty = DutyEnum.Build, VesselId = fx.Vault.Org.Vessel1.Id };
            change?.Invoke(mission);
            return fx.Vault.Org.Db.Missions.CreateAsync(mission);
        }

        private static AuthContext MissionCaller(SecretFetchFixture fx, Mission mission)
        {
            AuthContext caller = fx.Vault.Org.RunOf(fx.Employee);
            caller.MissionId = mission.Id;
            caller.LineageId = mission.LineageId;
            return caller;
        }

        private static async Task MissionRefusedAsync(SecretFetchFixture fx, Mission mission, string secret, params string[] expected)
        {
            int before = (await fx.UsesAsync().ConfigureAwait(false)).Count;
            AuthorityResult<FetchedSecret> answer = await fx.Fetch.GetAsync(MissionCaller(fx, mission), secret).ConfigureAwait(false);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, answer.Status, "refused: " + secret);
            AssertNull(answer.Value, "no value of " + secret);
            foreach (string text in expected) AssertContains(text, answer.Message);
            AssertEqual(before, (await fx.UsesAsync().ConfigureAwait(false)).Count, "a refusal is no use");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token => await body().ConfigureAwait(false), tags: new List<string> { tag });
        }
    }
}
