namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Run tokens: who a call with one is, that it decides alone when other credentials are on the same request (F-31: a
    /// captain whose CLI also sends the user's own credential must not slip past the run), and that it stops with its run.
    /// </summary>
    public sealed class RunTokenServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RunTokens";
        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("turn_acts_for_its_person", "A turn's token carries the person's roles and the conversation, so changes become proposals", async fx =>
            {
                string token = await fx.TurnTokenAsync().ConfigureAwait(false);
                AuthContext caller = await fx.Service.AuthenticateAsync(null, token).ConfigureAwait(false);
                AssertTrue(caller.IsAuthenticated, "authenticated");
                AssertEqual("ath_tokens", caller.ConversationId);
                AssertEqual(fx.Owner.Id, caller.UserId);
                AssertTrue(caller.IsTenantAdmin, "the owner's role");
                AssertNotNull(caller.TurnId, "turn");
                AssertNotNull(caller.RunTokenId, "run token");
                AssertNull(caller.MissionId, "no mission");
            }));

            cases.Add(CaseAsync("mission_lends_no_role", "A mission's token acts as its employee, whatever role the person has", async fx =>
            {
                string token = await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false);
                AuthContext caller = await fx.Service.AuthenticateAsync(null, token).ConfigureAwait(false);
                AssertTrue(caller.IsAuthenticated, "authenticated");
                AssertEqual(fx.Mission.Id, caller.MissionId);
                AssertEqual(fx.Captain.Id, caller.MissionCaptainId);
                AssertEqual(fx.Employee.Id, caller.EmployeeId);
                AssertFalse(caller.IsAdmin || caller.IsTenantAdmin, "no role");
                AssertNull(caller.ConversationId, "no conversation");
            }));

            cases.Add(CaseAsync("wins_over_every_other_credential", "With any other credential on the request the run token still decides, in whichever header it comes", async fx =>
            {
                foreach (string token in new[] { await fx.TurnTokenAsync().ConfigureAwait(false), await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false) })
                {
                    foreach (string bearer in new[] { fx.OwnerBearer, fx.OtherBearer, fx.OtherSession, "not-a-token" })
                        AssertRun(await fx.Service.AuthenticateAsync("Bearer " + bearer, token).ConfigureAwait(false), "token header, bearer " + bearer);
                    AssertRun(await fx.Service.AuthenticateAsync(null, token).ConfigureAwait(false), "token header alone");
                    AssertRun(await fx.Service.AuthenticateAsync("Bearer " + token, fx.OtherSession).ConfigureAwait(false), "bearer header, session");
                    AssertRun(await fx.Service.AuthenticateAsync("Bearer " + token, token).ConfigureAwait(false), "the same token twice");
                }

                string one = await fx.TurnTokenAsync().ConfigureAwait(false);
                string two = await fx.TurnTokenAsync().ConfigureAwait(false);
                AssertFalse((await fx.Service.AuthenticateAsync("Bearer " + one, two).ConfigureAwait(false)).IsAuthenticated, "two different runs");
            }));

            cases.Add(CaseAsync("refused_token_never_falls_through", "A refused run token is not rescued by a good credential beside it", async fx =>
            {
                Turn turn = await RunTokenFixture.StartTurnAsync(fx.Db, fx.Owner.TenantId!, fx.Owner.Id, "ath_tokens").ConfigureAwait(false);
                string token = (await fx.Tokens.MintForTurnAsync(turn, TimeSpan.FromMinutes(5)).ConfigureAwait(false)).Value;
                await new TurnService(fx.Db, fx.Logging).EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                AuthContext ended = await fx.Service.AuthenticateAsync("Bearer " + fx.OwnerBearer, token).ConfigureAwait(false);
                AssertFalse(ended.IsAuthenticated, "ended");
                AssertEqual(RunTokenResolution.RunEndedCode, ended.RefusalCode);
                AssertFalse((await fx.Service.AuthenticateAsync("Bearer " + fx.OwnerBearer, RunTokenService.ValuePrefix + "0000").ConfigureAwait(false)).IsAuthenticated, "unknown");
            }));

            cases.Add(CaseAsync("turn_token_needs_a_running_turn", "A turn's token is good only while the turn is Running", async fx =>
            {
                Turn queued = await new TurnService(fx.Db, fx.Logging).CreateAsync(new Turn { TenantId = fx.Owner.TenantId!, UserId = fx.Owner.Id, ConversationId = "ath_tokens", CaptainId = fx.Captain.Id }).ConfigureAwait(false);
                string token = (await fx.Tokens.MintForTurnAsync(queued, TimeSpan.FromMinutes(5)).ConfigureAwait(false)).Value;
                AssertEqual(RunTokenResolution.RunEndedCode, (await fx.Tokens.ResolveAsync(token).ConfigureAwait(false)).Code, "queued");
            }));

            foreach (string end in new[] { "status", "captain", "deleted", "relaunched", "revoked", "person_inactive" })
            {
                cases.Add(CaseAsync("mission_token_stops_" + end, "A mission's token stops at once: " + end.Replace('_', ' '), async fx =>
                {
                    string token = await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false);
                    AssertNotNull((await fx.Tokens.ResolveAsync(token).ConfigureAwait(false)).Caller, "good while the mission runs");
                    switch (end)
                    {
                        case "status":
                            fx.Mission.Status = MissionStatusEnum.WorkProduced;
                            await fx.Db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
                            break;
                        case "captain":
                            fx.Mission.CaptainId = (await fx.Db.Captains.CreateAsync(new Captain("other-captain") { TenantId = fx.Owner.TenantId, UserId = fx.Owner.Id }).ConfigureAwait(false)).Id;
                            await fx.Db.Missions.UpdateAsync(fx.Mission).ConfigureAwait(false);
                            break;
                        case "deleted":
                            await fx.Db.Missions.DeleteAsync(fx.Mission.Id).ConfigureAwait(false);
                            break;
                        case "relaunched":
                            await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false);
                            break;
                        case "revoked":
                            AssertEqual(0, await fx.Db.RunTokens.RevokeForMissionAsync(fx.Mission.Id, "cpt_other", "another captain exited").ConfigureAwait(false), "another captain's exit does not touch it");
                            AssertEqual(1, await fx.Db.RunTokens.RevokeForMissionAsync(fx.Mission.Id, fx.Captain.Id, "the process exited").ConfigureAwait(false), "revoked");
                            break;
                        default:
                            fx.Owner.Active = false;
                            await fx.Db.Users.UpdateAsync(fx.Owner).ConfigureAwait(false);
                            break;
                    }

                    RunTokenResolution refused = await fx.Tokens.ResolveAsync(token).ConfigureAwait(false);
                    AssertNull(refused.Caller, "refused");
                    if (end != "person_inactive") AssertEqual(RunTokenResolution.RunEndedCode, refused.Code);
                }));
            }

            cases.Add(CaseAsync("freeze_lets_work_finish", "Under a freeze a run may finish what it has in hand and start nothing", async fx =>
            {
                StubFreezeGate gate = new StubFreezeGate { Hold = new FreezeHold { FreezeId = "frz_test", Reason = "audit" } };
                RunTokenService tokens = new RunTokenService(fx.Db, fx.Logging, gate);
                AuthContext mission = (await tokens.ResolveAsync(await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false)).ConfigureAwait(false)).Caller!;
                AuthContext turn = (await tokens.ResolveAsync(await fx.TurnTokenAsync().ConfigureAwait(false)).ConfigureAwait(false)).Caller!;
                foreach (string tool in new[] { "armada_submit_result", "armada_submit_plan", "armada_submit_verdict", "cli_permission_prompt", "mission_status" })
                    AssertNull(await McpRunScope.FindRefusalAsync(gate, mission, tool).ConfigureAwait(false), tool);
                AssertEqual("Frozen", (await McpRunScope.FindRefusalAsync(gate, mission, "create_memory").ConfigureAwait(false))!.Code, "a mission's memory");
                AssertEqual("Frozen", (await McpRunScope.FindRefusalAsync(gate, turn, "dispatch").ConfigureAwait(false))!.Code, "a turn's proposal");
                AssertNull(await McpRunScope.FindRefusalAsync(gate, turn, "enumerate").ConfigureAwait(false), "a turn reads");
                gate.Hold = null;
                AssertNull(await McpRunScope.FindRefusalAsync(gate, turn, "dispatch").ConfigureAwait(false), "after the freeze");
                AssertNotNull(await McpRunScope.FindRefusalAsync(gate, mission, "get_deployment").ConfigureAwait(false), "a mission reads only what is scoped to its run");
            }));

            cases.Add(CaseAsync("reads_what_it_is_told_to", "A mission may call every tool that its instructions and its duty name, and another duty's reads stay closed", async fx =>
            {
                StubFreezeGate gate = new StubFreezeGate();
                RunTokenService tokens = new RunTokenService(fx.Db, fx.Logging, gate);
                AuthContext mission = (await tokens.ResolveAsync(await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false)).ConfigureAwait(false)).Caller!;
                foreach (DutyEnum duty in Enum.GetValues<DutyEnum>().Where(d => DutyCatalog.For(d).RunsAs == DutyRunKindEnum.Mission))
                {
                    Mission own = (await fx.Db.Missions.ReadAsync(fx.Mission.Id).ConfigureAwait(false))!;
                    own.Duty = duty;
                    await fx.Db.Missions.UpdateAsync(own).ConfigureAwait(false);
                    foreach (string tool in DutyCatalog.For(duty).ToolScope.Concat(DutyToolScope.ArtifactTools))
                        AssertNull(await McpRunScope.FindRefusalAsync(gate, mission, tool, default, fx.Db).ConfigureAwait(false), duty + " may call " + tool);
                    AssertEqual(duty == DutyEnum.Release, await McpRunScope.FindRefusalAsync(gate, mission, "check_published", default, fx.Db).ConfigureAwait(false) == null, duty + " and check_published");
                    AssertNotNull(await McpRunScope.FindRefusalAsync(gate, mission, "get_deployment", default, fx.Db).ConfigureAwait(false), duty + " reads nothing else");
                }
            }));

            cases.Add(CaseAsync("cancelling_freeze_revokes", "A freeze that cancels running work revokes the token for good", async fx =>
            {
                StubFreezeGate gate = new StubFreezeGate { Hold = new FreezeHold { FreezeId = "frz_test", CancelsRunningWork = true } };
                RunTokenService tokens = new RunTokenService(fx.Db, fx.Logging, gate);
                string token = await RunTokenFixture.ForMissionAsync(fx.Db, fx.Mission.Id).ConfigureAwait(false);
                AssertEqual(RunTokenResolution.FrozenCode, (await tokens.ResolveAsync(token).ConfigureAwait(false)).Code);
                gate.Hold = null;
                AssertEqual(RunTokenResolution.RunEndedCode, (await tokens.ResolveAsync(token).ConfigureAwait(false)).Code, "lifting the freeze does not bring it back");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Run tokens", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertRun(AuthContext caller, string label)
        {
            AssertTrue(caller.IsAuthenticated, label + ": authenticated");
            AssertNotNull(caller.RunTokenId, label + ": as the run");
        }

        private static async Task<Fixture> CreateFixtureAsync(DatabaseDriver db)
        {
            Fixture fx = new Fixture { Db = db };
            fx.Logging.Settings.EnableConsole = false;
            TenantMetadata tenant = await db.Tenants.CreateAsync(new TenantMetadata("Run Tokens")).ConfigureAwait(false);
            fx.Owner = await db.Users.CreateAsync(new UserMaster(tenant.Id, "owner@example.com", "password") { IsAdmin = true, IsTenantAdmin = true }).ConfigureAwait(false);
            UserMaster other = await db.Users.CreateAsync(new UserMaster(tenant.Id, "other@example.com", "password") { IsAdmin = true }).ConfigureAwait(false);
            fx.OwnerBearer = (await db.Credentials.CreateAsync(new Credential(tenant.Id, fx.Owner.Id)).ConfigureAwait(false)).BearerToken!;
            fx.OtherBearer = (await db.Credentials.CreateAsync(new Credential(tenant.Id, other.Id)).ConfigureAwait(false)).BearerToken!;
            fx.Employee = await db.Employees.CreateAsync(new Employee("Token tester", "employee.worker") { TenantId = tenant.Id }).ConfigureAwait(false);
            fx.Captain = await db.Captains.CreateAsync(new Captain("run-captain") { TenantId = tenant.Id, UserId = fx.Owner.Id }).ConfigureAwait(false);
            fx.Mission = await db.Missions.CreateAsync(new Mission("run", "x")
            {
                TenantId = tenant.Id,
                UserId = fx.Owner.Id,
                EmployeeId = fx.Employee.Id,
                CaptainId = fx.Captain.Id,
                Status = MissionStatusEnum.InProgress
            }).ConfigureAwait(false);
            CredentialService credentials = new CredentialService(db, new SecretProtector(new MasterKeyProvider(null, "test", Path.Combine(TestTemp.NewDirectory("run-token-key"), "master.key"))));
            fx.OtherSession = (await credentials.OpenSessionAsync(tenant.Id, other.Id, CredentialClientEnum.Dashboard).ConfigureAwait(false)).BearerToken!;
            fx.Tokens = new RunTokenService(db, fx.Logging);
            fx.Service = new AuthenticationService(db, fx.Logging, fx.Tokens);
            return fx;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Fixture, Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    await body(await CreateFixtureAsync(db.Driver).ConfigureAwait(false)).ConfigureAwait(false);
                },
                tags: new List<string> { TestTags.Negative });
        }

        #endregion

        #region Nested-Types

        private sealed class Fixture
        {
            public DatabaseDriver Db { get; set; } = null!;

            public LoggingModule Logging { get; } = LocalLogging.Create(true);

            public AuthenticationService Service { get; set; } = null!;

            public RunTokenService Tokens { get; set; } = null!;

            public UserMaster Owner { get; set; } = null!;

            public Employee Employee { get; set; } = null!;

            public Captain Captain { get; set; } = null!;

            public Mission Mission { get; set; } = null!;

            public string OwnerBearer { get; set; } = String.Empty;

            public string OtherBearer { get; set; } = String.Empty;

            public string OtherSession { get; set; } = String.Empty;

            public Task<string> TurnTokenAsync()
            {
                return RunTokenFixture.ForThreadAsync(Db, Owner.TenantId!, Owner.Id, "ath_tokens");
            }
        }

        #endregion
    }
}
