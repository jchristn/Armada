namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using AgentTask = Armada.Core.Models.AgentTask;

    /// <summary>
    /// E2E.Federation (AG-4.16): two Admirals in one process, each with its own database. One exposes an employee and registers
    /// the other as a peer; the other adds that employee as a remote employee, with the card's signature checked and the peer
    /// credential in its vault, and work goes there and back. A chain between two Admirals stops at the hop limit.
    /// </summary>
    public sealed class FederationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Federation";
        private static readonly Regex _Asked = new Regex(@"asks you \(task (tsk_[A-Za-z0-9_]+)\)", RegexOptions.Compiled);

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Two Admirals that work for each other over A2A", new List<TestCaseDescriptor>
            {
                Case("work_there_and_back", "One Admiral's employee works for another: verified card, vault credential, answer, records on both sides, and a suspended peer is out", 8, ThereAndBackAsync),
                Case("loop_stops_at_the_sender", "A chain that bounces between two Admirals keeps one lineage and its count of hands, and the hop limit refuses the next assignment", 4, LoopStopsAtSenderAsync),
                Case("loop_stops_at_the_receiver", "Work that comes back over the hop limit is refused by the Admiral that receives it", 3, LoopStopsAtReceiverAsync)
            });
        }

        private static async Task ThereAndBackAsync(A2AWorld alpha, A2AWorld bravo)
        {
            A2APeerRegistration peer = await RegisterAsync(bravo, "alpha").ConfigureAwait(false);
            RemoteEmployee remote = await AddAsync(alpha, bravo, peer.Credential).ConfigureAwait(false);
            AssertEqual(RemoteAgentStateEnum.Available, remote.Agent.State, remote.Agent.LastError);
            AssertTrue(remote.Agent.CardSigned && remote.Agent.CardVerified, "the signature verifies with the published key set: " + remote.Agent.CardNote);

            alpha.Organization.Play(alpha.Captain.Name, run => run.Prompt.Contains("ended Completed", StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Say("It is done.")
                : new ScriptedCaptainScript().Call("assign_work", new { employee = remote.Employee.Id, kind = "Question", instructions = "What does bravo know?" }).Say("Asked."));
            bravo.Organization.Play(bravo.Captain.Name, run => new ScriptedCaptainScript().Say("Bravo knows the answer."));
            await SayAsync(alpha, "Ask the other organization").ConfigureAwait(false);

            AgentTask sent = await EndedAsync(alpha, t => t.EmployeeId == remote.Employee.Id).ConfigureAwait(false);
            AssertEqual(AgentTaskStateEnum.Completed, sent.State, sent.ErrorText);
            AssertContains("Bravo knows the answer.", sent.ResultText ?? "");
            AssertEqual(2, sent.ResultText!.Split("Bravo knows the answer.").Length, "the answer is there once, though the stream gives it as an artifact and again in the last status");
            AssertTrue(UntrustedContent.HasBlock(sent.ResultText), "another organization's words arrive marked as such");
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(alpha.Organization.Runs.Any(r => r.Prompt.Contains("ended Completed", StringComparison.Ordinal) && r.Prompt.Contains("Bravo knows the answer.", StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false), "the executive that asked is told");

            AgentTask taken = await EndedAsync(bravo, t => t.CallerKind == AgentTaskCallerKindEnum.Peer).ConfigureAwait(false);
            AssertEqual(bravo.Executive.Id, taken.EmployeeId, "the exposed employee did it");
            AssertEqual("What does bravo know?", taken.Instructions);
            AssertEqual(1, sent.Hop, "the first hand");
            AssertEqual(2, taken.Hop, "the second, on the other side");
            AssertEqual(sent.LineageId, taken.ContextId, "both sides name one chain");
            Lineage lineage = (await bravo.Db.Lineages.ReadAsync(taken.LineageId!).ConfigureAwait(false))!;
            AssertEqual(LineageRootKindEnum.Peer, lineage.RootKind);
            AssertEqual(peer.Peer.Id, lineage.RootReference, "the lineage names the peer");
            Turn turn = (await bravo.Db.Turns.ReadAsync(taken.TurnId!).ConfigureAwait(false))!;
            AssertEqual(2, turn.Hop, "the turn stands where its task stands");
            AssertEqual(taken.LineageId, turn.LineageId);
            AssertEqual(1, await bravo.Db.A2APeers.CountTasksSinceAsync(peer.Peer.Id, DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false), "counted for the peer");

            await bravo.Person.A2AManagement.UpdatePeerAsync(peer.Peer.Id, new A2APeerRequest { State = A2APeerStateEnum.Suspended }).ConfigureAwait(false);
            await SayAsync(alpha, "Ask them again").ConfigureAwait(false);
            AgentTask refused = await EndedAsync(alpha, t => t.EmployeeId == remote.Employee.Id && t.Id != sent.Id).ConfigureAwait(false);
            AssertTrue(refused.State != AgentTaskStateEnum.Completed, "a suspended peer gets no work done: " + refused.State);
            AssertFalse((refused.ErrorText ?? "").Contains(peer.Credential, StringComparison.Ordinal), "the credential is in no record");
        }

        private static async Task LoopStopsAtSenderAsync(A2AWorld alpha, A2AWorld bravo)
        {
            await HireEachOtherAsync(alpha, bravo).ConfigureAwait(false);
            await SayAsync(alpha, "LOOP").ConfigureAwait(false);
            GuardEvent trip = await TripAsync(alpha).ConfigureAwait(false);
            AssertEqual(5L, trip.Used, "the fifth hand");
            AssertEqual(GuardActionEnum.Refuse, trip.Action);

            List<AgentTask> tasks = await TasksAsync(alpha).ConfigureAwait(false);
            AgentTask first = tasks.Single(t => t.CallerKind == AgentTaskCallerKindEnum.Employee);
            AgentTask back = tasks.Single(t => t.CallerKind == AgentTaskCallerKindEnum.Peer);
            AssertEqual(first.LineageId, back.LineageId, "work that comes back joins the lineage it left");
            AssertEqual(first.LineageId, trip.LineageId);
            AssertEqual(1, first.Hop);
            AssertEqual(4, back.Hop, "each Admiral adds to the count and neither starts again");
            AssertTrue(back.Depth > first.Depth, "deeper in the chain");
            AssertEqual(2, (await TasksAsync(bravo).ConfigureAwait(false)).Count, "bravo took one and handed one on");
        }

        private static async Task LoopStopsAtReceiverAsync(A2AWorld alpha, A2AWorld bravo)
        {
            bravo.Server.Settings.Guards.HopLimit.Limit = 8;
            await HireEachOtherAsync(alpha, bravo).ConfigureAwait(false);
            await SayAsync(alpha, "LOOP").ConfigureAwait(false);
            GuardEvent trip = await TripAsync(alpha).ConfigureAwait(false);
            AssertEqual(4L, trip.Used);
            AgentTask handed = await EndedAsync(bravo, t => t.CallerKind == AgentTaskCallerKindEnum.Employee).ConfigureAwait(false);
            AssertTrue(handed.State == AgentTaskStateEnum.Failed || handed.State == AgentTaskStateEnum.Rejected, "bravo is told: " + handed.State);
            AssertContains("limit is 3", handed.ErrorText ?? "");
            AssertEqual(0, (await TasksAsync(alpha).ConfigureAwait(false)).Count(t => t.CallerKind == AgentTaskCallerKindEnum.Peer), "no task was made of it");
        }

        internal static async Task HireEachOtherAsync(A2AWorld alpha, A2AWorld bravo)
        {
            RemoteEmployee bravoAtAlpha = await AddAsync(alpha, bravo, (await RegisterAsync(bravo, "alpha").ConfigureAwait(false)).Credential).ConfigureAwait(false);
            RemoteEmployee alphaAtBravo = await AddAsync(bravo, alpha, (await RegisterAsync(alpha, "bravo").ConfigureAwait(false)).Credential).ConfigureAwait(false);
            PassOn(alpha, bravoAtAlpha.Employee.Id);
            PassOn(bravo, alphaAtBravo.Employee.Id);
        }

        // Hands on every request it has not seen, and answers everything else.
        private static void PassOn(A2AWorld world, string toEmployeeId)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            world.Organization.Play(world.Captain.Name, run =>
            {
                List<string> asked = _Asked.Matches(run.Prompt).Select(m => m.Groups[1].Value).ToList();
                if (asked.Count == 0 && !run.Prompt.Contains("you assigned to", StringComparison.Ordinal) && run.Prompt.Contains("LOOP", StringComparison.Ordinal)) asked.Add("start");
                bool added = false;
                lock (seen)
                {
                    foreach (string id in asked) added |= seen.Add(id);
                }

                return added
                    ? new ScriptedCaptainScript().Call("assign_work", new { employee = toEmployeeId, kind = "Question", instructions = "LOOP" }).Say("Passed on.")
                    : new ScriptedCaptainScript().Say("Noted.");
            });
        }

        internal static Task<A2APeerRegistration> RegisterAsync(A2AWorld at, string name)
        {
            return RequiredAsync(at.Person.A2AManagement.RegisterPeerAsync(new A2APeerRequest { Name = name, Employees = new List<string> { at.Executive.Id } }));
        }

        private static async Task<RemoteEmployee> AddAsync(A2AWorld at, A2AWorld other, string credential)
        {
            await RemoteVault.AllowAsync(at.Db, at.Server.Server!.Components.OutboundPolicy, Constants.DefaultTenantId, "127.0.0.0/8").ConfigureAwait(false);
            at.Server.Server!.Components.RemoteOutbound.TrustedKeys = new FetchedCardKeys(other.TenantUrl + "/.well-known/jwks.json");
            Secret secret = await RequiredAsync(at.Person.Secrets.CreateAsync("other-admiral", credential)).ConfigureAwait(false);
            RemoteEmployee remote = await RequiredAsync(at.Person.A2AManagement.AddRemoteEmployeeAsync(new RemoteEmployeeRequest
            {
                Name = "Other organization", Endpoint = other.AgentUrl, CredentialSecretId = secret.Id, Duties = new List<DutyEnum> { DutyEnum.Judge }, ParentEmployeeId = at.Executive.Id
            })).ConfigureAwait(false);
            await at.Person.Authority.GrantAsync(at.Executive.Id, new AuthorityGrantRequest
            {
                Kind = AuthorityKindEnum.ConsultOutside, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.RemoteEmployee, remote.Employee.Id) }
            }).ConfigureAwait(false);
            return remote;
        }

        internal static async Task SayAsync(A2AWorld world, string text)
        {
            Conversation thread = await RequiredAsync(world.Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "federation", CaptainId = world.Captain.Id })).ConfigureAwait(false);
            await world.Client.Conversations.SendMessageAsync(thread.Id, text).ConfigureAwait(false);
        }

        internal static async Task<List<AgentTask>> TasksAsync(A2AWorld world)
        {
            return (await RequiredAsync(world.Client.AgentTasks.EnumerateAsync(new AgentTaskEnumerateRequest { MaxResults = 50 })).ConfigureAwait(false)).Objects;
        }

        private static async Task<AgentTask> EndedAsync(A2AWorld world, Func<AgentTask, bool> match)
        {
            AgentTask? found = null;
            bool ended = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                found = (await TasksAsync(world).ConfigureAwait(false)).FirstOrDefault(match);
                return found != null && AgentTaskStates.IsFinal(found.State);
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertTrue(ended, "the task ended: " + found?.State + " " + found?.ErrorText + "; " + String.Join("; ", world.Organization.Errors));
            return (await world.Db.AgentTasks.ReadAsync(found!.Id).ConfigureAwait(false))!;
        }

        internal static async Task<GuardEvent> TripAsync(A2AWorld world)
        {
            GuardEvent? trip = null;
            bool tripped = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                trip = (await world.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.HopLimit }).ConfigureAwait(false)).Objects.FirstOrDefault();
                return trip != null;
            }, A2AWorld.TimeoutMs).ConfigureAwait(false);
            AssertTrue(tripped, "the hop limit tripped; " + await DescribeAsync(world).ConfigureAwait(false));
            return trip!;
        }

        // How far a chain came at one Admiral, for the message of a check that failed.
        internal static async Task<string> DescribeAsync(A2AWorld world)
        {
            List<GuardEvent> trips = (await world.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria()).ConfigureAwait(false)).Objects;
            return "tasks: " + String.Join(", ", (await TasksAsync(world).ConfigureAwait(false)).OrderBy(t => t.Hop).Select(t => t.CallerKind + " hop " + t.Hop + " " + t.State + " created " + t.CreatedUtc.ToString("HH:mm:ss.f") + " " + t.ErrorText))
                + "; guards: " + String.Join(", ", trips.Select(t => t.Guard + " " + t.Used + "/" + t.Limit))
                + "; " + world.Organization.Runs.Count + " runs; errors: " + String.Join("; ", world.Organization.Errors);
        }

        private static async Task<T> RequiredAsync<T>(Task<T?> call) where T : class
        {
            return await call.ConfigureAwait(false) ?? throw new AssertionException("the Admiral gave no " + typeof(T).Name);
        }

        private static TestCaseDescriptor Case(string id, string name, int hopLimit, Func<A2AWorld, A2AWorld, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                void Limit(ArmadaSettings settings) => settings.Guards.HopLimit = new GuardLimitSettings(hopLimit);
                using A2AWorld alpha = await A2AWorld.StartAsync("federation-alpha", Limit).ConfigureAwait(false);
                using A2AWorld bravo = await A2AWorld.StartAsync("federation-bravo", Limit, "federation").ConfigureAwait(false);
                await alpha.ExposeAsync(alpha.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
                await bravo.ExposeAsync(bravo.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
                await body(alpha, bravo).ConfigureAwait(false);
            }, tags: new[] { TestTags.Positive });
        }
    }
}
