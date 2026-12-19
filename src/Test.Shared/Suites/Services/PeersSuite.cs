namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Peers;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-4.12 and AG-4.20: peers, their credential, scope and rates, the tenant's MaxPeers and inbound rate, and where
    /// their tasks sit in a lineage.
    /// </summary>
    public sealed class PeersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Peers";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("register_is_a_persons_act", "A person registers a peer with the default rates and gets its credential once; a run or a mission is refused", TestTags.Positive, RegisterAsync),
                Case("credential", "Only the peer's credential of an active peer authenticates; a suspended or removed peer, another prefix, a wrong one and one rotated in the vault do not", TestTags.Negative, CredentialAsync),
                Case("max_peers", "The tenant's MaxPeers refuses another peer, and a removed one does not count", TestTags.Negative, MaxPeersAsync),
                Case("scope", "A peer sends tasks only to the employees and duties of its scope", TestTags.Negative, ScopeAsync),
                Case("rates", "Tasks at once, an hour and the tenant's inbound rate refuse with SlowDown, and the refusal is audited", TestTags.Negative, RatesAsync),
                Case("lineage", "A peer's task opens a lineage whose root is Peer, its declared hop is added to and never trusted below 1, and an answer to a task Armada sent joins that task's lineage", TestTags.Positive, LineageAsync),
                Case("waiting_peer", "A proposal names the peer that waits: by its task's caller, by its lineage's root before the task waits, never after the answer, and never another tenant's peer", TestTags.Positive, WaitingPeerAsync),
                Case("other_tenant", "Another tenant's peer is not found, and a peer's changes reach OnChanged", TestTags.Negative, OtherTenantAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Peers (AG-4.12, AG-4.20)", cases);
        }

        private static async Task RegisterAsync(Rig rig)
        {
            A2APeerRegistration created = await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "partner", Duties = new List<DutyEnum> { DutyEnum.Judge } });
            AssertStartsWith(Constants.PeerIdPrefix, created.Peer.Id);
            AssertStartsWith(CredentialTokens.PeerPrefix, created.Credential);
            AssertEqual(60, created.Peer.TasksPerHour);
            AssertEqual(5, created.Peer.TasksAtOnce);
            AssertEqual(500, created.Peer.TasksPerDay);
            AssertEqual(A2APeerStateEnum.Active, created.Peer.State);
            A2APeer stored = (await rig.Db.A2APeers.ReadAsync(created.Peer.Id))!;
            Secret? secret = await rig.Vault.ReadAsync(EmployeeFixture.TenantA, stored.SecretId);
            AssertNotNull(secret, "the credential is a vault secret");
            AssertEqual(SecretKindEnum.PeerCredential, secret!.Kind);
            AssertEqual(PeerService.SecretNamePrefix + stored.Id, secret.Name);
            AssertFalse((secret.EncryptedValue ?? "").Contains(created.Credential, StringComparison.Ordinal), "kept encrypted");
            AssertEqual(created.Credential, await rig.Vault.ReadValueAsync(secret));
            AssertEqual("Judge", String.Join(",", stored.Duties));
            AssertTrue(created.Peer.CredentialPreview!.EndsWith("...", StringComparison.Ordinal));

            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Peers.RegisterAsync(rig.Fx.RunOf(rig.Fx.Vp), new A2APeerRequest { Name = "by run" }), "a run");
            AuthContext mission = rig.Fx.RunOf(rig.Fx.Vp);
            mission.EmployeeId = null;
            mission.MissionId = "msn_any";
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Peers.RegisterAsync(mission, new A2APeerRequest { Name = "by mission" }), "a mission");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Peers.UpdateAsync(rig.Fx.RunOf(rig.Fx.Vp), created.Peer.Id, new A2APeerRequest { TasksPerHour = 1000 }), "widening by a run");
            await AssertThrowsAsync<ArgumentException>(() => rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = " " }), "no name");

            A2APeer narrowed = await rig.Peers.UpdateAsync(rig.Fx.Admin, created.Peer.Id, new A2APeerRequest { TasksPerHour = 10, State = A2APeerStateEnum.Suspended });
            AssertEqual(10, narrowed.TasksPerHour);
            AssertEqual(A2APeerStateEnum.Suspended, narrowed.State);
            EnumerationResult<A2APeer> page = await rig.Peers.EnumerateAsync(rig.Fx.Admin, new A2APeerEnumerateRequest { State = A2APeerStateEnum.Suspended });
            AssertEqual(1L, page.TotalRecords);
            AgentAct act = (await rig.Db.AgentActs.EnumerateAsync(new AgentActQuery { MaxResults = 100 }, new AgentActScopeFilter { TenantId = EmployeeFixture.TenantA })).Objects.First(a => a.Tool == "register_peer");
            AssertEqual(created.Peer.Id, act.SubjectId, "registering is audited");
        }

        private static async Task CredentialAsync(Rig rig)
        {
            A2APeerRegistration created = await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "partner" });
            A2APeer? found = await rig.Peers.AuthenticateAsync(created.Credential);
            AssertEqual(created.Peer.Id, found?.Id);
            AssertNotNull((await rig.Db.A2APeers.ReadAsync(created.Peer.Id))!.LastSeenUtc, "the call is recorded");
            AssertNull(await rig.Peers.AuthenticateAsync(created.Credential + "x"), "a wrong credential");
            AssertNull(await rig.Peers.AuthenticateAsync("armada_" + created.Credential.Substring(CredentialTokens.PeerPrefix.Length)), "another prefix");
            AssertNull(await rig.Peers.AuthenticateAsync(null), "none");
            await rig.Peers.UpdateAsync(rig.Fx.Admin, created.Peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Suspended });
            AssertNull(await rig.Peers.AuthenticateAsync(created.Credential), "suspended");
            await rig.Peers.UpdateAsync(rig.Fx.Admin, created.Peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Active });
            AssertNotNull(await rig.Peers.AuthenticateAsync(created.Credential), "active again");
            Secret secret = (await rig.Vault.ReadAsync(EmployeeFixture.TenantA, created.Peer.SecretId))!;
            string rotated = CredentialTokens.CreatePeer();
            await rig.Vault.UpdateAsync(secret, null, null, rotated, rig.Fx.Admin.UserId);
            AssertNull(await rig.Peers.AuthenticateAsync(created.Credential), "a credential rotated in the vault stops working");
            AssertEqual(created.Peer.Id, (await rig.Peers.AuthenticateAsync(rotated))?.Id, "and its new value works");
            await rig.Peers.RemoveAsync(rig.Fx.Admin, created.Peer.Id);
            AssertNull(await rig.Peers.AuthenticateAsync(rotated), "removed");
            AssertNull(await rig.Vault.ReadAsync(EmployeeFixture.TenantA, secret.Id), "removing the peer deletes its secret");
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Peers.UpdateAsync(rig.Fx.Admin, created.Peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Active }), "a removed peer stays removed");
        }

        private static async Task MaxPeersAsync(Rig rig)
        {
            await rig.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = EmployeeFixture.TenantA, MaxPeers = 1 });
            A2APeerRegistration first = await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "first" });
            TenantLimitExceededException? refused = null;
            try { await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "second" }); }
            catch (TenantLimitExceededException ex) { refused = ex; }
            AssertEqual(TenantLimitKindEnum.Peers, refused?.Kind, "MaxPeers refuses the second");
            await rig.Peers.RemoveAsync(rig.Fx.Admin, first.Peer.Id);
            A2APeerRegistration again = await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "second" });
            AssertNotNull(again.Peer.Id, "a removed peer does not count");
        }

        private static async Task ScopeAsync(Rig rig)
        {
            Employee judge = await rig.HireAsync("Outside Judge", DutyEnum.Judge);
            A2APeer byEmployee = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "by employee", Employees = new List<string> { "Outside Judge" } })).Peer;
            AssertEqual(judge.Id, byEmployee.Employees.Single(), "a name is stored as the ID");
            AssertTrue((await rig.Peers.AdmitAsync(byEmployee, judge, DutyEnum.Judge)).Allowed);
            PeerAdmission other = await rig.Peers.AdmitAsync(byEmployee, rig.Fx.Director, null);
            AssertFalse(other.Allowed);
            AssertEqual("Forbidden", other.Code);

            A2APeer byDuty = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "by duty", Duties = new List<DutyEnum> { DutyEnum.Judge } })).Peer;
            AssertTrue((await rig.Peers.AdmitAsync(byDuty, judge, null)).Allowed, "an employee with the duty");
            AssertEqual("Forbidden", (await rig.Peers.AdmitAsync(byDuty, rig.Fx.Director, null)).Code, "an employee without it");
            A2APeer none = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "nothing" })).Peer;
            AssertEqual("Forbidden", (await rig.Peers.AdmitAsync(none, judge, null)).Code, "an empty scope reaches no one");
            await AssertThrowsAsync<ArgumentException>(() => rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "ghost", Employees = new List<string> { "Nobody" } }), "an unknown employee");
        }

        private static async Task RatesAsync(Rig rig)
        {
            Employee judge = await rig.HireAsync("Outside Judge", DutyEnum.Judge);
            A2APeer peer = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "busy", Duties = new List<DutyEnum> { DutyEnum.Judge }, TasksAtOnce = 2, TasksPerHour = 3 })).Peer;
            for (int i = 0; i < 2; i++) await rig.Peers.TaskCreatedAsync(peer, await rig.TaskAsync(judge, AgentTaskStateEnum.Working));
            PeerAdmission atOnce = await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge);
            AssertFalse(atOnce.Allowed);
            AssertEqual("SlowDown", atOnce.Code);
            AssertContains("at once", atOnce.Message);

            await rig.Peers.TaskCreatedAsync(peer, await rig.TaskAsync(judge, AgentTaskStateEnum.Completed));
            await rig.Peers.UpdateAsync(rig.Fx.Admin, peer.Id, new A2APeerRequest { TasksAtOnce = 10 });
            peer = (await rig.Db.A2APeers.ReadAsync(peer.Id))!;
            PeerAdmission hour = await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge);
            AssertEqual("SlowDown", hour.Code, "three tasks this hour");
            AssertTrue(hour.RetryAfterSeconds > 0, "says when to retry");

            await rig.Peers.UpdateAsync(rig.Fx.Admin, peer.Id, new A2APeerRequest { TasksPerHour = 100 });
            peer = (await rig.Db.A2APeers.ReadAsync(peer.Id))!;
            AssertTrue((await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge)).Allowed);
            await rig.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = EmployeeFixture.TenantA, MaxPeerTasksPerHour = 3 });
            PeerAdmission tenant = await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge);
            AssertEqual("SlowDown", tenant.Code, "the tenant's inbound rate");
            AssertContains("tenant", tenant.Message);
            List<AgentAct> refusals = (await rig.Db.AgentActs.EnumerateAsync(new AgentActQuery { MaxResults = 100 }, new AgentActScopeFilter { TenantId = EmployeeFixture.TenantA })).Objects.Where(a => a.Decision == AgentActDecisionEnum.Refused).ToList();
            AssertEqual(3, refusals.Count, "each refusal is audited");
            AssertTrue(refusals.All(a => a.PeerId == peer.Id && a.ErrorCode == "SlowDown"));
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find("SlowDown"), "a registered code");
            List<GuardEvent> trips = (await rig.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.InboundPeerRate })).Objects;
            AssertEqual(1, trips.Count, "the refusals of one hour are one trip of the guard; the plan's limit is no guard");
            AssertEqual(peer.Id, trips[0].Subject);
            AssertEqual(2L, trips[0].Limit, "the peer's own rate, which was stricter");

            await rig.Db.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = EmployeeFixture.TenantA });
            AssertTrue((await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge)).Allowed);
            rig.Settings.Guards.InboundPeerRate = new GuardLimitSettings(2);
            AssertEqual("SlowDown", (await rig.Peers.AdmitAsync(peer, judge, DutyEnum.Judge)).Code, "a stricter guard bounds every peer");
        }

        private static async Task LineageAsync(Rig rig)
        {
            Employee judge = await rig.HireAsync("Outside Judge", DutyEnum.Judge);
            A2APeer peer = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "partner", Duties = new List<DutyEnum> { DutyEnum.Judge } })).Peer;
            LineagePosition first = await rig.Peers.PlaceAsync(peer, judge, 0, null, null);
            Lineage lineage = (await rig.Db.Lineages.ReadAsync(first.LineageId))!;
            AssertEqual(LineageRootKindEnum.Peer, lineage.RootKind);
            AssertEqual(peer.Id, lineage.RootReference);
            AssertEqual(2, first.Hop, "a hop of 0 is taken as 1, and Armada adds one");
            AssertEqual(5, (await rig.Peers.PlaceAsync(peer, judge, 4, null, null)).Hop, "a declared hop is added to");

            AgentTask sent = await rig.Db.AgentTasks.CreateAsync(new AgentTask
            {
                TenantId = EmployeeFixture.TenantA, Kind = AgentTaskKindEnum.Question, State = AgentTaskStateEnum.Working, CallerKind = AgentTaskCallerKindEnum.Person, Title = "sent", Instructions = "sent",
                EmployeeId = judge.Id, LineageId = first.LineageId, Hop = 3, Depth = 2, TriggerKind = WorkTriggerKindEnum.Person
            }, "sent to a remote employee");
            await rig.Db.RemoteAgents.SetRemoteTaskAsync(sent.Id, "remote-task-1", "remote-context-1");
            LineagePosition answer = await rig.Peers.PlaceAsync(peer, judge, 1, "remote-context-1", null);
            AssertEqual(first.LineageId, answer.LineageId, "the answer joins the lineage of the task Armada sent");
            AssertEqual(4, answer.Hop);
            AssertEqual(3, answer.Depth);
            LineagePosition byReference = await rig.Peers.PlaceAsync(peer, judge, 1, "unknown", new List<string> { "remote-context-1" });
            AssertEqual(first.LineageId, byReference.LineageId, "a reference task joins it too");
        }

        private static async Task WaitingPeerAsync(Rig rig)
        {
            A2APeer root = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "partner" })).Peer;
            A2APeer caller = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "caller" })).Peer;
            Employee judge = await rig.HireAsync("Judge one", DutyEnum.Judge);
            LineagePosition place = await rig.Peers.PlaceAsync(root, judge, 1, null, null);
            WaitingPeerReader reader = new WaitingPeerReader(rig.Db);

            Proposal proposal = new Proposal { TenantId = EmployeeFixture.TenantA, EmployeeId = judge.Id, LineageId = place.LineageId, ToolName = "dispatch", SummaryText = "Start the work" };
            AssertEqual("partner", await reader.ReadNameAsync(proposal), "the peer at the root, before a task waits");

            AgentTask task = await rig.TaskAsync(judge, AgentTaskStateEnum.AuthRequired);
            await rig.Db.A2A.CreateBindingAsync(new A2ATaskBinding
            {
                TaskId = task.Id, ProtocolTaskId = "p-1", TenantId = EmployeeFixture.TenantA, AgentId = "agent", ContextId = "c-1", Principal = WaitingPeerReader.PrincipalPrefix + caller.Id, ProposalId = proposal.Id
            });
            AssertEqual("caller", await reader.ReadNameAsync(proposal), "the caller of the waiting task");

            // The protocol side saves the copy it read before the proposal was stored, while the task is followed.
            await rig.Db.A2A.SetBindingProposalAsync(task.Id, null);
            A2ATaskBinding early = (await rig.Db.A2A.ReadBindingByTaskAsync(task.Id))!;
            await rig.Db.A2A.SetBindingProposalAsync(task.Id, proposal.Id);
            early.ProtocolState = AgentTaskStateEnum.Working;
            await rig.Db.A2A.UpdateBindingAsync(early);
            A2ATaskBinding after = (await rig.Db.A2A.ReadBindingByTaskAsync(task.Id))!;
            AssertEqual(proposal.Id, after.ProposalId, "saving an earlier copy keeps the proposal");
            AssertEqual(AgentTaskStateEnum.Working, after.ProtocolState);

            proposal.Status = ProposalStatusEnum.Approved;
            AssertNull(await reader.ReadNameAsync(proposal), "nobody waits for an answered proposal");
            AssertNull(await reader.ReadNameAsync(new Proposal { TenantId = EmployeeFixture.TenantA, ToolName = "dispatch" }), "no peer in it");
            AssertNull(await reader.ReadNameAsync(new Proposal { TenantId = "ten_other", LineageId = place.LineageId, ToolName = "dispatch" }), "another tenant's peer is not named");
        }

        private static async Task OtherTenantAsync(Rig rig)
        {
            List<A2APeerChange> changes = new List<A2APeerChange>();
            rig.Peers.OnChanged = changes.Add;
            A2APeer peer = (await rig.Peers.RegisterAsync(rig.Fx.Admin, new A2APeerRequest { Name = "partner" })).Peer;
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Peers.ReadAsync(rig.Fx.Employees.AdminB, peer.Id), "another tenant");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Peers.RemoveAsync(rig.Fx.Employees.AdminB, peer.Id), "another tenant removes nothing");
            await rig.Peers.RemoveAsync(rig.Fx.Admin, peer.Id);
            AssertEqual("registered,removed", String.Join(",", changes.Select(c => c.Change)));
            AssertTrue(changes.All(c => c.TenantId == EmployeeFixture.TenantA) && A2APeerChange.EventType == "peer.changed");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new Rig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal PeerService Peers { get; }

            internal Armada.Core.Services.Interfaces.ISecretStore Vault { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                Vault = RemoteVault.Store(fx.Db);
                Peers = new PeerService(fx.Db, Vault, new LineageContext(fx.Db, Settings, logging), logging);
            }

            internal async Task<Employee> HireAsync(string name, DutyEnum duty)
            {
                Employee employee = new Employee(name, "employee.worker") { Duties = new List<DutyEnum> { duty } };
                EmployeeWriteResult result = await Fx.Employees.Employees.CreateAsync(Fx.Admin, employee);
                AssertEqual(EmployeeWriteStatusEnum.Ok, result.Status, result.Message);
                return result.Employee!;
            }

            internal Task<AgentTask> TaskAsync(Employee employee, AgentTaskStateEnum state)
            {
                AgentTask task = new AgentTask
                {
                    TenantId = EmployeeFixture.TenantA, Kind = AgentTaskKindEnum.Question, State = state, CallerKind = AgentTaskCallerKindEnum.Peer, Title = "q", Instructions = "q",
                    EmployeeId = employee.Id, Hop = 2, Depth = 1, TriggerKind = WorkTriggerKindEnum.RemoteTask
                };
                return Db.AgentTasks.CreateAsync(task, "sent by a peer");
            }
        }
    }
}
