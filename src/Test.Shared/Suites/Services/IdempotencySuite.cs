namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Records;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.27: every creating route and tool says whether it takes an idempotency key; a repeat gets the first answer, a
    /// different request is refused, two at once run once, and no answer with a credential is stored.
    /// </summary>
    public sealed class IdempotencySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Idempotency";
        private const string _Route = "POST /api/v1/fleets";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "every_creating_operation_declares", "Every creating route and tool says whether it takes a key, and nothing else does", ct => { Declared(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "request_hash", "The hash ignores the order and spacing of JSON and sees every other difference", ct => { Hashes(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "client_repeats_with_its_key", "The .NET client sends a creating call again with the same key after a lost connection, and no other call", ClientAsync, tags: new List<string> { TestTags.Positive }),
                Case("replay_and_conflict", "A repeat gets the first answer and a different request under the key is a conflict", TestTags.Negative, ReplayAsync),
                Case("keys_belong_to_their_caller", "The same key of another person, employee or tenant is another key", TestTags.Negative, CallersAsync),
                Case("failure_frees_the_key", "A call that did nothing frees its key, and an expired key is free", TestTags.Positive, ReleaseAsync),
                Case("concurrent_calls_run_once", "Calls that arrive together run once and all get the answer", TestTags.Positive, ConcurrentAsync),
                Case("key_freed_while_claimed", "A key that its holder frees while others claim it is taken by one of them, never an error", TestTags.Reliability, FreedWhileClaimedAsync),
                Case("still_running_and_unknown", "A first call that runs past the wait is in progress, and one that an earlier process left is unknown", TestTags.Negative, UnfinishedAsync),
                Case("credential_is_never_stored", "An answer with a credential leaves only an id, and the table holds neither the token nor the password", TestTags.Negative, CredentialAsync),
                Case("mcp_argument", "A tool runs once for its key, says when it replays, and refuses another request under it", TestTags.Positive, McpAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Idempotency keys (AG-2.27)", cases);
        }

        private static void Declared()
        {
            HashSet<string> needed = new HashSet<string>(StringComparer.Ordinal);
            foreach (string route in RouteAuthorizationRegistry.GetDeclaredRoutes())
            {
                string[] parts = route.Split(' ');
                AssertTrue(RouteAuthorizationRegistry.TryGetByTemplate(parts[0], parts[1], out AuthorizationRequirement? requirement), route);
                if (IdempotencyRegistry.RouteNeedsDeclaration(parts[0], requirement!.Operation)) needed.Add(parts[0] + " " + parts[1]);
            }

            foreach (string tool in McpToolAuthorizationRegistry.GetDeclaredTools())
                // Three updates also make a record: a wake, or a revision. Their routes take a key, so the tools do.
                if (tool is "wake_standing_order" or "retune_employee" or "rollback_employee" || IdempotencyRegistry.ToolNeedsDeclaration(McpToolAuthorizationRegistry.GetOrDefault(tool).Operation)) needed.Add(tool);

            List<string> declared = IdempotencyRegistry.GetDeclarations().Select(d => d.Operation).ToList();
            AssertEqual("", String.Join(", ", needed.Except(declared).OrderBy(o => o)), "creating operations without a line in IdempotencyRegistry");
            AssertEqual("", String.Join(", ", declared.Except(needed).OrderBy(o => o)), "lines in IdempotencyRegistry for something that creates nothing");
            AssertTrue(needed.Count > 100, "the registries were read");
        }

        private static void Hashes()
        {
            string hash = IdempotencyService.HashOf(_Route, "{\"a\":1,\"b\":{\"x\":[1,2],\"y\":null}}");
            AssertEqual(hash, IdempotencyService.HashOf(_Route, "{ \"b\": { \"y\": null, \"x\": [1, 2] }, \"a\": 1 }"));
            AssertNotEqual(hash, IdempotencyService.HashOf(_Route, "{\"a\":1,\"b\":{\"x\":[2,1],\"y\":null}}"), "order of a list");
            AssertNotEqual(hash, IdempotencyService.HashOf("POST /api/v1/vessels", "{\"a\":1,\"b\":{\"x\":[1,2],\"y\":null}}"), "operation");
            AssertNotEqual(IdempotencyService.HashOf(_Route, "not json"), IdempotencyService.HashOf(_Route, "not  json"));
            AssertNotEqual(IdempotencyService.HashOf(_Route, "{\"a\":1,\"a\":2}"), IdempotencyService.HashOf(_Route, "{\"a\":1,\"a\":3}"), "a member named twice");
            AssertFalse(IdempotencyService.IsValidKey(""));
            AssertFalse(IdempotencyService.IsValidKey(new string('k', 129)));
            AssertFalse(IdempotencyService.IsValidKey("a\nb"));
            AssertTrue(IdempotencyService.IsValidKey(new string('k', 128)));
        }

        private static async Task ClientAsync(CancellationToken token)
        {
            LostConnectionHandler handler = new LostConnectionHandler();
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions("http://127.0.0.1:1"), handler);
            await client.Fleets.CreateAsync(new Fleet("Web"), token);
            AssertEqual(2, handler.Keys.Count, "sent again");
            AssertNotNull(handler.Keys[0]);
            AssertEqual(handler.Keys[0], handler.Keys[1], "with the same key");

            handler.Reset(HttpRequestError.ConnectionError);
            await AssertThrowsAsync<ArmadaApiException>(() => client.Fleets.CreateAsync(new Fleet("Web"), token));
            AssertEqual(1, handler.Keys.Count, "a call that never left is the caller's to repeat");

            handler.Reset(HttpRequestError.ResponseEnded);
            await AssertThrowsAsync<ArmadaApiException>(() => client.Employees.EnumerateAsync(token: token));
            AssertEqual(1, handler.Keys.Count);
            AssertNull(handler.Keys[0], "a page takes no key");
        }

        private static async Task ReplayAsync(EmployeeFixture fx)
        {
            IdempotencyService service = new IdempotencyService(fx.Db);
            IdempotencyClaim first = await service.ClaimAsync(fx.AdminA, "k1", _Route, "{\"Name\":\"a\"}");
            AssertEqual(IdempotencyOutcomeEnum.Run, first.Outcome);
            await service.CompleteAsync(first.Record, 201, "{\"Id\":\"flt_1\",\"Name\":\"a\"}", true);
            IdempotencyClaim repeat = await service.ClaimAsync(fx.AdminA, "k1", _Route, "{ \"Name\": \"a\" }");
            AssertEqual(IdempotencyOutcomeEnum.Replay, repeat.Outcome);
            AssertEqual("201|flt_1|{\"Id\":\"flt_1\",\"Name\":\"a\"}", repeat.Record.StatusCode + "|" + repeat.Record.SubjectId + "|" + repeat.Record.Answer);
            AssertEqual(IdempotencyOutcomeEnum.Conflict, (await service.ClaimAsync(fx.AdminA, "k1", _Route, "{\"Name\":\"b\"}")).Outcome);
            IdempotencyClaim large = await service.ClaimAsync(fx.AdminA, "k2", _Route, null);
            await service.CompleteAsync(large.Record, 200, "{\"Id\":\"flt_2\",\"Text\":\"" + new string('x', IdempotencyService.MaxAnswerLength) + "\"}", true);
            IdempotentReplayNotice notice = IdempotencyService.NoticeOf((await service.ClaimAsync(fx.AdminA, "k2", _Route, null)).Record, false);
            AssertEqual("flt_2|False", notice.Id + "|" + notice.ValueShownOnce, "an answer too large to keep");
        }

        private static async Task CallersAsync(EmployeeFixture fx)
        {
            IdempotencyService service = new IdempotencyService(fx.Db);
            AuthContext employee = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.AdminA.UserId!, false, true, "RunToken");
            employee.EmployeeId = "emp_1";
            foreach (AuthContext caller in new[] { fx.AdminA, fx.UserA, fx.AdminB, employee })
                AssertEqual(IdempotencyOutcomeEnum.Run, (await service.ClaimAsync(caller, "shared", _Route, "{\"Name\":\"" + caller.UserId + "\"}")).Outcome);
        }

        private static async Task FreedWhileClaimedAsync(EmployeeFixture fx)
        {
            int held = 0;
            int most = 0;
            await Task.WhenAll(Enumerable.Range(0, 8).Select(caller => Task.Run(async () =>
            {
                for (int i = 0; i < 25; i++)
                {
                    IdempotencyRecord mine = new IdempotencyRecord { Caller = "c", Key = "k", TenantId = EmployeeFixture.TenantA, Operation = _Route, RequestHash = "h", ClaimedBy = "caller-" + caller, CreatedUtc = DateTime.UtcNow, ExpiresUtc = DateTime.UtcNow.AddHours(1) };
                    IdempotencyRecord stored = await fx.Db.IdempotencyKeys.ClaimAsync(mine, DateTime.UtcNow).ConfigureAwait(false);
                    if (!ReferenceEquals(stored, mine)) continue;
                    most = Math.Max(most, Interlocked.Increment(ref held));
                    Interlocked.Decrement(ref held);
                    await fx.Db.IdempotencyKeys.ReleaseAsync(mine).ConfigureAwait(false);
                }
            }))).ConfigureAwait(false);
            AssertEqual(1, most, "one holder at a time");
        }

        private static async Task ReleaseAsync(EmployeeFixture fx)
        {
            DateTime now = DateTime.UtcNow;
            IdempotencyService service = new IdempotencyService(fx.Db, () => now);
            await service.ReleaseAsync((await service.ClaimAsync(fx.AdminA, "k", _Route, "{}")).Record);
            IdempotencyClaim again = await service.ClaimAsync(fx.AdminA, "k", _Route, "{\"Name\":\"corrected\"}");
            AssertEqual(IdempotencyOutcomeEnum.Run, again.Outcome, "a refused request may be corrected");
            await service.CompleteAsync(again.Record, 201, "{}", true);
            await service.ReleaseAsync(again.Record);
            AssertEqual(IdempotencyOutcomeEnum.Replay, (await service.ClaimAsync(fx.AdminA, "k", _Route, "{\"Name\":\"corrected\"}")).Outcome, "a finished call keeps its key");
            now = now.AddHours(25);
            AssertEqual(IdempotencyOutcomeEnum.Run, (await service.ClaimAsync(fx.AdminA, "k", _Route, "{}")).Outcome, "expired");
            now = now.AddHours(25);
            AssertEqual(1, await service.PruneAsync());
        }

        private static async Task ConcurrentAsync(EmployeeFixture fx)
        {
            IdempotencyService service = new IdempotencyService(fx.Db);
            int runs = 0;
            async Task<string?> CallAsync()
            {
                IdempotencyClaim claim = await service.ClaimAsync(fx.AdminA, "together", _Route, "{}");
                if (claim.Outcome != IdempotencyOutcomeEnum.Run) return claim.Outcome + ":" + claim.Record.Answer;
                Interlocked.Increment(ref runs);
                await Task.Delay(200);
                await service.CompleteAsync(claim.Record, 201, "made", true);
                return "Replay:made";
            }

            string?[] answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(CallAsync)));
            AssertEqual(1, runs);
            AssertEqual("Replay:made", answers.Distinct().Single());
        }

        private static async Task UnfinishedAsync(EmployeeFixture fx)
        {
            IdempotencyService service = new IdempotencyService(fx.Db, null, TimeSpan.FromMilliseconds(150));
            await service.ClaimAsync(fx.AdminA, "slow", _Route, "{}");
            AssertEqual(IdempotencyOutcomeEnum.InProgress, (await service.ClaimAsync(fx.AdminA, "slow", _Route, "{}")).Outcome);
            IdempotencyClaim after = await new IdempotencyService(fx.Db).ClaimAsync(fx.AdminA, "slow", _Route, "{}");
            AssertEqual(IdempotencyOutcomeEnum.OutcomeUnknown, after.Outcome, "another process");
            AssertContains("not known whether it took effect", IdempotencyService.RefusalOf(after));
        }

        private static async Task CredentialAsync(EmployeeFixture fx)
        {
            IdempotencyService service = new IdempotencyService(fx.Db);
            IdempotencyClaim claim = await service.ClaimAsync(fx.AdminA, "secret", "POST /api/v1/credentials", "{\"Password\":\"canary-password\"}");
            await service.CompleteAsync(claim.Record, 201, "{\"Id\":\"crd_1\",\"BearerToken\":\"canary-token\"}", false);
            IdempotencyRecord stored = (await fx.Db.IdempotencyKeys.ReadAsync(claim.Record.Caller, "secret"))!;
            AssertNull(stored.Answer);
            AssertFalse(JsonSerializer.Serialize(stored).Contains("canary", StringComparison.Ordinal));
            IdempotentReplayNotice notice = IdempotencyService.NoticeOf(stored, true);
            AssertEqual("crd_1|True", notice.Id + "|" + notice.ValueShownOnce);
            AssertContains("shown once", notice.Message);
            foreach (string operation in new[] { "POST /api/v1/credentials", "POST /api/v1/tenants", "POST /api/v1/model-endpoints" })
                AssertEqual(IdempotencyModeEnum.CredentialAnswer, IdempotencyRegistry.GetDeclarations().Single(d => d.Operation == operation).Mode, operation);
        }

        private static async Task McpAsync(EmployeeFixture fx)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            await using AgentAuditService audit = new AgentAuditService(fx.Db, logging);
            McpCallRecords records = new McpCallRecords(audit, new AttentionService(fx.Db, logging), new IdempotencyService(fx.Db));
            int runs = 0;
            string? received = null;
            Func<JsonElement?, Task<object>> tool = records.Wrap("create_fleet", args =>
            {
                runs++;
                received = args?.GetRawText();
                return Task.FromResult<object>(runs == 1 ? McpToolError.InvalidArgument("bad") : new { Id = "flt_" + runs });
            });
            AuthContext employee = AuthContext.Authenticated(EmployeeFixture.TenantA, fx.UserA.UserId!, false, false, "RunToken");
            employee.EmployeeId = "emp_1";
            employee.TurnId = "trn_1";
            using (RpcCallContext.Push(McpCaller.Context(employee)))
            {
                JsonElement arguments = JsonSerializer.SerializeToElement(new { name = "Web", idempotencyKey = "k" });
                AssertTrue(await tool(arguments) is McpToolError, "a failure is not kept");
                AssertEqual("{\"name\":\"Web\"}", received, "the tool does not see the key");
                await tool(arguments);
                object replay = await tool(arguments);
                AssertEqual(2, runs, "the third call ran nothing");
                AssertContains("flt_2", JsonSerializer.Serialize(replay));
                AssertContains("idempotencyReplayed", JsonSerializer.Serialize(replay));
                McpToolError conflict = (McpToolError)await tool(JsonSerializer.SerializeToElement(new { name = "Other", idempotencyKey = "k" }));
                AssertEqual("Conflict|IdempotencyConflict", conflict.ErrorCode + "|" + conflict.Code);
                AssertEqual(McpToolErrorCodeEnum.InvalidArgument, ((McpToolError)await tool(JsonSerializer.SerializeToElement(new { name = "Web", idempotencyKey = new string('k', 200) }))).ErrorCode);
            }

            AssertEqual(1, (await audit.ReadMadeByRunAsync("trn_1", null)).Count(a => a.Result == AgentActResultEnum.Succeeded), "a replay is not a second act");
            AssertContains("idempotencyKey", JsonSerializer.Serialize(McpCallRecords.SchemaOf("create_fleet", new { type = "object", properties = new { name = new { type = "string" } } })));
            AssertFalse(JsonSerializer.Serialize(McpCallRecords.SchemaOf("status", new { type = "object", properties = new { } })).Contains("idempotencyKey", StringComparison.Ordinal));
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
