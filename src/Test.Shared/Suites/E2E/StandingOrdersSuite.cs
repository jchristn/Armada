namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Standing orders on the scripted captain (AG-5.5, AG-5.9): a wake is a turn of the executive that reads the wake prompt
    /// and reports its outcome through armada_submit_wake_outcome; a turn that reports nothing ends Unreported; the CLI sets,
    /// wakes, pauses and lists orders and wakes.
    /// </summary>
    public sealed class StandingOrdersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.StandingOrders";
        private const int TimeoutMs = 120000;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Standing orders on the scripted captain", new List<TestCaseDescriptor>
            {
                Case("wake_turn_reports_outcome", "A manual wake runs a turn of the executive with the wake prompt, and its Attention outcome holds the order", TestTags.Positive, ReportsAsync),
                Case("waiting_wake_says_why", "A wake whose turn no captain can take says what it waits for", TestTags.Negative, WaitingAsync),
                Case("silent_turn_unreported", "A wake turn that reports nothing ends Unreported, and a second outcome of the same turn is refused", TestTags.Negative, SilentAsync),
                Case("cli_order_and_wake", "armada order create, wake, pause and list, and armada wake list, answer in JSON", TestTags.Positive, CliAsync)
            });
        }

        private static async Task ReportsAsync(World world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("armada_submit_wake_outcome", new { outcome = "Attention", summary = "Build 41 failed", condition = "main is red" })
                .Say("Raised it."));
            StandingOrder order = (await world.Client.StandingOrders.CreateAsync(new StandingOrderRequest
            {
                EmployeeId = world.Executive.Id, Objective = "Keep the main branch green", Healthy = "The last build passed", MaxIntervalMinutes = 240
            }).ConfigureAwait(false))!;
            AssertEqual(StandingOrderStateEnum.Active, order.State);
            Wake wake = (await world.Client.StandingOrders.WakeAsync(order.Id, "check now").ConfigureAwait(false))!;
            AssertEqual(WakeSourceEnum.Manual, wake.Source);
            Wake ended = await world.EndedAsync(wake.Id).ConfigureAwait(false);
            AssertEqual(WakeOutcomeEnum.Attention, ended.Outcome, ended.Summary);
            AssertEqual("main is red", ended.Condition);
            AssertNotNull(ended.TurnId, "the turn that reported it");

            ScriptedCaptainRun turn = world.Organization.RunsOf(world.Captain.Name).Single();
            AssertContains("Keep the main branch green", turn.Prompt, "the wake prompt");
            AssertContains("check now", turn.Prompt);
            await world.SpokenAsync(turn).ConfigureAwait(false);
            AssertFalse(turn.Calls[0].IsError, turn.Calls[0].Text);

            StandingOrderDetail detail = (await world.Client.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!;
            AssertTrue(detail.Order.IsHeld, "held");
            AssertEqual("main is red", detail.Order.HeldCondition);
            AssertEqual(15, detail.Order.CurrentIntervalMinutes, "a manual wake does not move the schedule");
            AssertEqual(wake.Id, detail.RecentWakes.First().Id);
            AssertTrue(world.Organization.Errors.IsEmpty, String.Join("; ", world.Organization.Errors));
        }

        private static async Task SilentAsync(World world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Nothing to say."));
            StandingOrder order = (await world.Client.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = world.Executive.Id, Objective = "Watch the queue" }).ConfigureAwait(false))!;
            Wake wake = (await world.Client.StandingOrders.WakeAsync(order.Id).ConfigureAwait(false))!;
            Wake ended = await world.EndedAsync(wake.Id).ConfigureAwait(false);
            AssertEqual(WakeOutcomeEnum.Unreported, ended.Outcome, ended.Summary);
            StandingOrder after = (await world.Client.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!.Order;
            AssertEqual(1, after.ConsecutiveFailures);
            AssertEqual(StandingOrderStateEnum.Active, after.State);

            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "fine" })
                .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "again" })
                .Say("Done."));
            Wake second = (await world.Client.StandingOrders.WakeAsync(order.Id).ConfigureAwait(false))!;
            Wake quiet = await world.EndedAsync(second.Id).ConfigureAwait(false);
            AssertEqual(WakeOutcomeEnum.Quiet, quiet.Outcome);
            ScriptedCaptainRun run = world.Organization.RunsOf(world.Captain.Name).Last();
            await world.SpokenAsync(run).ConfigureAwait(false);
            AssertTrue(run.Calls[1].IsError, "a second outcome: " + run.Calls[1].Text);
            AssertContains("WakeOutcomeRefused", run.Calls[1].Text);
            AssertEqual(0, (await world.Client.StandingOrders.GetAsync(order.Id).ConfigureAwait(false))!.Order.ConsecutiveFailures, "a report resets the count");
        }

        private static async Task WaitingAsync(World world)
        {
            world.Captain.Active = false;
            await world.Client.Captains.UpdateAsync(world.Captain.Id, world.Captain).ConfigureAwait(false);
            StandingOrder order = (await world.Client.StandingOrders.CreateAsync(new StandingOrderRequest { EmployeeId = world.Executive.Id, Objective = "Keep the main branch green" }).ConfigureAwait(false))!;
            Wake wake = (await world.Client.StandingOrders.WakeAsync(order.Id).ConfigureAwait(false))!;
            bool said = await LiveServerSetup.WaitUntilAsync(async () => (await world.Client.Wakes.GetAsync(wake.Id).ConfigureAwait(false))!.Summary?.StartsWith("Waiting to start.", StringComparison.Ordinal) == true, 30000).ConfigureAwait(false);
            AssertTrue(said, "the wake says it waits for a captain");
        }

        private static async Task CliAsync(World world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "All green" })
                .Say("Quiet."));
            HelmCliRun created = await world.CliAsync("order", "create", "--employee", world.Executive.Id, "--objective", "Keep the docs current", "--min-minutes", "30", "--json").ConfigureAwait(false);
            AssertEqual(0, created.ExitCode, created.StandardError + created.Output);
            StandingOrder order = JsonSerializer.Deserialize<StandingOrder>(created.StandardOutput, Json)!;
            AssertStartsWith("sor_", order.Id);
            AssertEqual(30, order.CurrentIntervalMinutes);

            HelmCliRun woken = await world.CliAsync("order", "wake", order.Id, "--reason", "release went out", "--json").ConfigureAwait(false);
            AssertEqual(0, woken.ExitCode, woken.StandardError + woken.Output);
            Wake wake = JsonSerializer.Deserialize<Wake>(woken.StandardOutput, Json)!;
            AssertStartsWith("wak_", wake.Id);
            await world.EndedAsync(wake.Id).ConfigureAwait(false);

            HelmCliRun wakes = await world.CliAsync("wake", "list", "--order", order.Id, "--json").ConfigureAwait(false);
            AssertEqual(0, wakes.ExitCode, wakes.StandardError + wakes.Output);
            AssertContains(wake.Id, wakes.StandardOutput);
            AssertContains("Quiet", wakes.StandardOutput);

            HelmCliRun paused = await world.CliAsync("order", "pause", order.Id, "--reason", "holiday", "--json").ConfigureAwait(false);
            AssertEqual(0, paused.ExitCode, paused.StandardError + paused.Output);
            AssertEqual(StandingOrderStateEnum.Paused, JsonSerializer.Deserialize<StandingOrder>(paused.StandardOutput, Json)!.State);
            HelmCliRun listed = await world.CliAsync("order", "list", "--status", "Paused", "--json").ConfigureAwait(false);
            AssertEqual(0, listed.ExitCode, listed.StandardError + listed.Output);
            AssertContains(order.Id, listed.StandardOutput);
            HelmCliRun shown = await world.CliAsync("order", "show", order.Id).ConfigureAwait(false);
            AssertEqual(0, shown.ExitCode, shown.StandardError + shown.Output);
            AssertContains("Keep the docs current", shown.Output + shown.StandardOutput);
        }

        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<World, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("standing-orders");
                DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false);
                ArmadaClientOptions options = new ArmadaClientOptions(server.BaseUrl) { BearerToken = server.AdminToken };
                using ArmadaClient client = new ArmadaClient(options);
                World world = await World.StartAsync(server, client).ConfigureAwait(false);
                await body(world).ConfigureAwait(false);
            }, tags: new[] { TestTags.EndToEnd, tag });
        }

        // One Admiral with a scripted captain, the built-in executive and a signed-in person.
        private sealed class World
        {
            internal InProcessArmadaServer Server { get; private set; } = null!;

            internal ArmadaClient Client { get; private set; } = null!;

            internal DatabaseDriver Db { get; private set; } = null!;

            internal ScriptedOrganization Organization { get; } = new ScriptedOrganization();

            internal Captain Captain { get; private set; } = null!;

            internal Employee Executive { get; private set; } = null!;

            internal string Session { get; private set; } = "";

            internal static async Task<World> StartAsync(InProcessArmadaServer server, ArmadaClient client)
            {
                World world = new World { Server = server, Client = client, Db = server.Server!.Components.Database };
                world.Organization.Install(server.Server!);
                world.Captain = await LiveServerSetup.CreateCaptainAsync(client, "wake-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                UserMaster admin = (await world.Db.Users.ReadByIdAsync(Constants.DefaultUserId).ConfigureAwait(false))!;
                admin.PasswordSha256 = UserMaster.ComputePasswordHash(TestAdmin.Password);
                await world.Db.Users.UpdateAsync(admin).ConfigureAwait(false);
                world.Session = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session;
                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "wakes", CaptainId = world.Captain.Id }).ConfigureAwait(false))!;
                world.Executive = (await world.Db.Employees.ReadAsync(thread.EmployeeId!).ConfigureAwait(false))!;
                return world;
            }

            internal async Task<Wake> EndedAsync(string wakeId)
            {
                Wake? wake = null;
                bool ended = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    wake = await Client.Wakes.GetAsync(wakeId).ConfigureAwait(false);
                    return wake != null && wake.State == WakeStateEnum.Ended;
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(ended, "wake " + wakeId + " ended: " + (wake == null ? "missing" : wake.State + " " + wake.Summary) + " " + String.Join("; ", Organization.Errors));
                return wake!;
            }

            // The Admiral stores an outcome before the captain has its answer, so a wake can end before the run has recorded the
            // call. Every script here speaks after its last call: once it spoke, its calls are recorded.
            internal async Task SpokenAsync(ScriptedCaptainRun run)
            {
                bool spoke = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(run.Lines.Count > 0), TimeoutMs).ConfigureAwait(false);
                AssertTrue(spoke, "the scripted run spoke after its calls; it recorded " + run.Calls.Count + " " + String.Join("; ", Organization.Errors));
            }

            internal async Task<HelmCliRun> CliAsync(params string[] args)
            {
                return await HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", Server.BaseUrl, "--token", Session }).ToArray()).ConfigureAwait(false);
            }
        }
    }
}
