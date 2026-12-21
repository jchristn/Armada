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
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An executive on the scripted captain, driven from the command line (AG-2.37, AG-2.45): inside its limits it acts, outside
    /// them it proposes, and a person answers in the inbox; the CLI reads executives, authority, the audit and the doctor.
    /// </summary>
    public sealed class ExecutivesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Executives";
        private const int TimeoutMs = 120000;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Executives on the scripted captain and the command line", new List<TestCaseDescriptor>
            {
                Case("acts_inside_proposes_outside", "Inside its authority the executive acts, outside it proposes, and armada inbox answers the proposal", TestTags.Positive, ActsInsideAsync),
                Case("say_follows_the_turn", "armada executive say --follow waits for the answer and prints it", TestTags.Positive, SayAsync),
                Case("cli_reads", "list, show, members, conversations, authority show and audit agents answer in JSON", TestTags.Positive, ReadsAsync),
                Case("cli_grants_with_password", "authority grant previews in a dry run, is refused to a script, grants after the password and is revoked", TestTags.Positive, GrantAsync),
                Case("doctor_access_rows", "doctor --json gives the rows about approving tokens, the master key and executive captains, and names removed settings", TestTags.Positive, DoctorAsync),
                Case("token_create_approve", "token create --approve lends a harness token approvals after the password, and refuses what it cannot lend", TestTags.Positive, TokenApprovesAsync),
                Case("token_update_approve", "token update --approve replaces what a harness token holds, and what stays keeps its expiry", TestTags.Positive, TokenUpdateApprovesAsync),
                Case("login_names_what_changed", "The first sign-in of the CLI after an upgrade names the What Changed page once", TestTags.Positive, WhatChangedAsync)
            });
        }

        private static async Task ActsInsideAsync(World world)
        {
            Vessel inside = await world.VesselAsync("inside").ConfigureAwait(false);
            Vessel outside = await world.VesselAsync("outside").ConfigureAwait(false);
            await world.Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = Constants.DefaultTenantId, EmployeeId = world.Executive.Id, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = Constants.DefaultUserId,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, inside.Id) }
            }).ConfigureAwait(false);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript()
                .Call("dispatch", Dispatch(inside.Id))
                .Call("dispatch", Dispatch(outside.Id))
                .Say("Started one, asked about the other."));

            Conversation thread = await world.ThreadAsync().ConfigureAwait(false);
            await world.AskAsync(thread, "Start both", "Started one, asked about the other.").ConfigureAwait(false);
            // The same captain may already be at the mission that this turn started, so there can be a second run.
            List<ScriptedCaptainRun> runs = world.Organization.RunsOf(world.Captain.Name);
            ScriptedCaptainRun turn = runs[0];
            AssertTrue(!turn.IsMission && runs.Skip(1).All(r => r.IsMission), "one run for the message, and any other for the mission");
            AssertFalse(turn.Calls[0].IsError || turn.Calls[0].Text.Contains("Proposed as", StringComparison.Ordinal), "inside: " + turn.Calls[0].Text);
            AssertContains("Proposed as", turn.Calls[1].Text, "outside");
            AssertEqual(1, await world.VoyagesAsync().ConfigureAwait(false), "one ran");

            HelmCliRun inbox = await world.CliAsync("inbox", "--json").ConfigureAwait(false);
            InboxItem item = JsonSerializer.Deserialize<List<InboxItem>>(inbox.StandardOutput, Json)!.Single(i => i.Kind == InboxItemKinds.Proposal);
            AssertEqual(AuthorityKindEnum.Dispatch, item.MissingKind, "what is missing");
            AssertTrue(item.Options.Contains("approve") && item.Options.Contains("deny"), String.Join(",", item.Options));
            HelmCliRun unknown = await world.CliAsync("inbox", "answer", item.Id, "maybe").ConfigureAwait(false);
            AssertTrue(unknown.ExitCode != 0, "an option the item does not take");
            HelmCliRun answered = await world.CliAsync("inbox", "answer", item.Id, "approve", "--reason", "Fine", "--json").ConfigureAwait(false);
            AssertEqual(0, answered.ExitCode, answered.StandardError + answered.Output);
            AssertEqual(2, await world.VoyagesAsync().ConfigureAwait(false), "the approved one ran too");
            AssertEqual(ProposalStatusEnum.Executed, (await world.Db.Proposals.ReadAsync(Constants.DefaultTenantId, item.Id).ConfigureAwait(false))!.Status);
            AssertNoErrors(world.Organization);
        }

        private static async Task SayAsync(World world)
        {
            // Longer than one poll, so the reply is seen while it is still empty.
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Then(_ => Task.Delay(1700)).Say("Answer " + run.LaunchNumber));
            Conversation thread = await world.ThreadAsync().ConfigureAwait(false);
            HelmCliRun said = await world.CliAsync("executive", "say", world.Executive.Name, "Hello", "--conversation", thread.Id, "--follow").ConfigureAwait(false);
            AssertEqual(0, said.ExitCode, said.StandardError + said.Output);
            AssertContains("Answer 1", said.Output + said.StandardOutput, "the answer is printed");
            HelmCliRun json = await world.CliAsync("executive", "say", world.Executive.Name, "Again", "--conversation", thread.Id, "--follow", "--json").ConfigureAwait(false);
            AssertEqual(0, json.ExitCode, json.StandardError + json.Output);
            AssertContains("Answer 2", json.StandardOutput, "and in JSON");
            AssertNoErrors(world.Organization);
        }

        private static async Task ReadsAsync(World world)
        {
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Call("enumerate", new { entityType = "captains", maxResults = 5 }).Say("Read."));
            Conversation thread = await world.ThreadAsync().ConfigureAwait(false);
            await world.AskAsync(thread, "Read", "Read.").ConfigureAwait(false);
            string name = world.Executive.Name;
            foreach (string[] args in new[]
            {
                new[] { "executive", "list", "--json" }, new[] { "executive", "show", name, "--json" }, new[] { "executive", "members", "list", name, "--json" },
                new[] { "executive", "conversations", name, "--json" }, new[] { "authority", "show", name, "--json" }, new[] { "audit", "agents", "--employee", name, "--reads", "--json" }
            })
            {
                HelmCliRun run = await world.CliAsync(args).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, String.Join(" ", args) + ": " + run.StandardError + run.Output);
                using JsonDocument parsed = JsonDocument.Parse(run.StandardOutput);
                AssertFalse(String.IsNullOrWhiteSpace(run.StandardOutput), String.Join(" ", args));
            }

            AssertContains(world.Executive.Id, (await world.CliAsync("executive", "list", "--json").ConfigureAwait(false)).StandardOutput, "listed");
            AssertContains(thread.Id, (await world.CliAsync("executive", "conversations", name, "--json").ConfigureAwait(false)).StandardOutput, "its conversation");
            AssertContains("enumerate", (await world.CliAsync("audit", "agents", "--employee", name, "--reads", "--json").ConfigureAwait(false)).StandardOutput, "what it did");
            HelmCliRun missing = await world.CliAsync("executive", "show", "Nobody At All").ConfigureAwait(false);
            AssertTrue(missing.ExitCode != 0, "an unknown name");
        }

        private static async Task GrantAsync(World world)
        {
            Vessel vessel = await world.VesselAsync("grant").ConfigureAwait(false);
            string name = world.Executive.Name;
            HelmCliRun dry = await world.CliAsync("authority", "grant", name, "dispatch", "--scope", "Vessel=" + vessel.Name, "--dry-run").ConfigureAwait(false);
            AssertEqual(0, dry.ExitCode, dry.StandardError + dry.Output);
            AssertContains("Nothing was changed", dry.Output);
            HelmCliRun script = await world.CliAsync("authority", "grant", name, "dispatch", "--scope", "Vessel=" + vessel.Name, "--json").ConfigureAwait(false);
            AssertTrue(script.ExitCode != 0, "a script has nobody to type the password");
            AssertEqual(0, (await world.Db.AuthorityItems.EnumerateHeldAsync(Constants.DefaultTenantId, world.Executive.Id).ConfigureAwait(false)).Count, "nothing so far");

            FakeElevationPrompt person = PromptedAuthorityGrantCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            TextWriter previousOut = Console.Out;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            Console.SetOut(output);
            try
            {
                CommandApp<PromptedAuthorityGrantCommand> app = new CommandApp<PromptedAuthorityGrantCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { name, "dispatch", "--scope", "Vessel=" + vessel.Name, "--days", "7", "--server", world.BaseUrl, "--token", world.Session }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                Console.SetOut(previousOut);
                AnsiConsole.Console = previous;
            }

            AssertEqual(1, person.Asked, "asked for the password once");
            AuthorityItem item = (await world.Db.AuthorityItems.EnumerateHeldAsync(Constants.DefaultTenantId, world.Executive.Id).ConfigureAwait(false)).Single();
            AssertEqual(vessel.Id, item.Scopes.Single().Value, "the name became the id");
            AssertNotNull(item.ExpiresUtc, "for seven days");
            AssertContains(item.Id, (await world.CliAsync("authority", "show", name, "--json").ConfigureAwait(false)).StandardOutput, "shown");
            HelmCliRun revoked = await world.CliAsync("authority", "revoke", name, item.Id, "--yes").ConfigureAwait(false);
            AssertEqual(0, revoked.ExitCode, revoked.StandardError + revoked.Output);
            AssertNotNull((await world.Db.AuthorityItems.ReadAsync(Constants.DefaultTenantId, item.Id).ConfigureAwait(false))!.RevokedUtc, "taken back");
        }

        private static async Task DoctorAsync(World world)
        {
            HelmCliRun doctor = await world.CliAsync("doctor", "--json").ConfigureAwait(false);
            string text = doctor.StandardOutput;
            foreach (string row in new[] { DoctorCheckNames.ApprovalTokens, DoctorCheckNames.KeyReaders, DoctorCheckNames.ExecutiveCaptains })
                AssertContains(row, text, "doctor names " + row);
            using JsonDocument parsed = JsonDocument.Parse(text);

            // The settings that 2.0.0 removed are named, a nested one by its path, and nothing else.
            string settings = Path.Combine(TestTemp.NewDirectory("leftover"), "settings.json");
            File.WriteAllText(settings, "{ \"apiKey\": \"old\", \"maxEscalations\": 3, \"modelAlerts\": { \"thresholds\": { \"defaults\": { \"escalationsInARow\": 2 } } }, \"maxTierUps\": 3 }");
            AssertEqual("apiKey,maxEscalations,modelAlerts.thresholds.defaults.escalationsInARow", String.Join(",", LeftoverSettings.Find(settings).Select(e => e.Name)));
            AssertEqual(0, LeftoverSettings.Find(Path.Combine(Path.GetDirectoryName(settings)!, "missing.json")).Count, "no file");
        }

        private static async Task TokenApprovesAsync(World world)
        {
            HelmCliRun wrong = await world.CliAsync("token", "create", "--kind", "personal", "--approve", "Proposal").ConfigureAwait(false);
            AssertTrue(wrong.ExitCode != 0, "a personal token is lent nothing");
            HelmCliRun unknown = await world.CliAsync("token", "create", "--kind", "harness", "--approve", "Everything").ConfigureAwait(false);
            AssertTrue(unknown.ExitCode != 0, "an approval that does not exist");
            FakeElevationPrompt person = PromptedTokenCreateCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            TextWriter previousOut = Console.Out;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            Console.SetOut(output);
            try
            {
                CommandApp<PromptedTokenCreateCommand> app = new CommandApp<PromptedTokenCreateCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { "--kind", "harness", "--name", "lent", "--approve", "Proposal,MissionReview", "--server", world.BaseUrl, "--token", world.Session }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                Console.SetOut(previousOut);
                AnsiConsole.Console = previous;
            }

            Credential token = (await world.Db.Credentials.EnumerateAsync(new EnumerationQuery(100)).ConfigureAwait(false)).Objects.Single(c => c.Name == "lent");
            AssertEqual(CredentialKindEnum.Harness, token.Kind);
            List<LentApproval> lent = await world.Db.CredentialApprovals.EnumerateAsync(token.Id).ConfigureAwait(false);
            AssertEqual("MissionReview,Proposal", String.Join(",", lent.Select(a => a.Kind.ToString()).OrderBy(k => k, StringComparer.Ordinal)), "lent what was asked");
            AssertContains("Containment: ", output.ToString(), "what the level in use protects is stated beside the grant");
        }

        private static async Task TokenUpdateApprovesAsync(World world)
        {
            DateTime ends = DateTime.UtcNow.AddDays(3);
            Credential token = await world.Db.Credentials.CreateAsync(new Credential(Constants.DefaultTenantId, Constants.DefaultUserId) { Name = "changed", Kind = CredentialKindEnum.Harness }).ConfigureAwait(false);
            await world.Db.CredentialApprovals.ReplaceAsync(token.TenantId, token.Id, new List<LentApproval>
            {
                new LentApproval { Kind = LendableApprovalEnum.Proposal, ExpiresUtc = ends, LentByUserId = Constants.DefaultUserId, LentUtc = DateTime.UtcNow },
                new LentApproval { Kind = LendableApprovalEnum.MissionReview, LentByUserId = Constants.DefaultUserId, LentUtc = DateTime.UtcNow }
            }).ConfigureAwait(false);
            HelmCliRun nothing = await world.CliAsync("token", "update", token.Id).ConfigureAwait(false);
            AssertTrue(nothing.ExitCode != 0, "nothing to change");

            AssertContains("Deployment", await UpdateTokenAsync(world, token.Id, "Proposal,Deployment").ConfigureAwait(false));
            List<LentApproval> lent = (await world.Db.CredentialApprovals.EnumerateAsync(token.Id).ConfigureAwait(false)).OrderBy(a => a.Kind.ToString(), StringComparer.Ordinal).ToList();
            AssertEqual("Deployment,Proposal", String.Join(",", lent.Select(a => a.Kind.ToString())), "the list is replaced");
            AssertNotNull(lent[1].ExpiresUtc, "what stays keeps its expiry");
            AssertContains("may approve nothing", await UpdateTokenAsync(world, token.Id, "").ConfigureAwait(false));
            AssertEqual(0, (await world.Db.CredentialApprovals.EnumerateAsync(token.Id).ConfigureAwait(false)).Count, "everything taken back");
        }

        private static async Task<string> UpdateTokenAsync(World world, string id, string approve)
        {
            FakeElevationPrompt person = PromptedTokenUpdateCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            try
            {
                CommandApp<PromptedTokenUpdateCommand> app = new CommandApp<PromptedTokenUpdateCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { id, "--approve", approve, "--server", world.BaseUrl, "--token", world.Session }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                AnsiConsole.Console = previous;
            }

            return output.ToString();
        }

        private static async Task WhatChangedAsync(World world)
        {
            ArmadaClientOptions options = new ArmadaClientOptions(world.BaseUrl) { Token = world.Session };
            using ArmadaClient person = new ArmadaClient(options);
            AssertEqual(0, (await Armada.Helm.Infrastructure.WhatChangedNotice.ReadAsync(person, world.BaseUrl).ConfigureAwait(false)).Count, "never upgraded");
            await world.Db.UpgradeReports.ChangeAsync(report =>
            {
                report.Status = UpgradeReportStatusEnum.Completed;
                report.ToProductVersion = "2.0.0";
                report.StartedUtc = DateTime.UtcNow.AddMinutes(-1);
                report.CompletedUtc = DateTime.UtcNow;
            }).ConfigureAwait(false);
            List<string> first = await Armada.Helm.Infrastructure.WhatChangedNotice.ReadAsync(person, world.BaseUrl).ConfigureAwait(false);
            AssertContains("/dashboard/server?tab=what-changed", String.Join("\n", first), "names the page");
            AssertContains("2.0.0", first[0], "and the version");
            AssertEqual(0, (await Armada.Helm.Infrastructure.WhatChangedNotice.ReadAsync(person, world.BaseUrl).ConfigureAwait(false)).Count, "once");
            AssertTrue((await world.Client.Status.GetUpgradeReportAsync(CredentialClientEnum.Tui).ConfigureAwait(false))!.Report != null, "the page stays readable");
        }

        private static object Dispatch(string vesselId)
        {
            return new { title = "scripted", vesselId, missions = new[] { new { title = "one", description = "do one thing" } } };
        }

        private static void AssertNoErrors(ScriptedOrganization organization)
        {
            AssertTrue(organization.Errors.IsEmpty, "scripts ran without errors: " + String.Join("; ", organization.Errors));
        }

        private static readonly JsonSerializerOptions Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<World, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("executives");
                DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false);
                ArmadaClientOptions options = new ArmadaClientOptions(server.BaseUrl) { BearerToken = server.AdminToken };
                using ArmadaClient client = new ArmadaClient(options);
                World world = await World.StartAsync(server, client).ConfigureAwait(false);
                await body(world).ConfigureAwait(false);
            }, tags: new[] { tag });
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

            internal string BaseUrl
            {
                get { return Server.BaseUrl; }
            }

            internal static async Task<World> StartAsync(InProcessArmadaServer server, ArmadaClient client)
            {
                World world = new World { Server = server, Client = client, Db = server.Server!.Components.Database };
                world.Organization.Install(server.Server!);
                world.Captain = await LiveServerSetup.CreateCaptainAsync(client, "exec-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                UserMaster admin = (await world.Db.Users.ReadByIdAsync(Constants.DefaultUserId).ConfigureAwait(false))!;
                admin.PasswordSha256 = UserMaster.ComputePasswordHash(TestAdmin.Password);
                await world.Db.Users.UpdateAsync(admin).ConfigureAwait(false);
                world.Session = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session;
                await world.ThreadAsync().ConfigureAwait(false);
                return world;
            }

            internal async Task<Conversation> ThreadAsync()
            {
                Conversation thread = (await Client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "cli", CaptainId = Captain.Id }).ConfigureAwait(false))!;
                Executive = (await Db.Employees.ReadAsync(thread.EmployeeId!).ConfigureAwait(false))!;
                return thread;
            }

            internal async Task AskAsync(Conversation thread, string question, string answer)
            {
                await Client.Conversations.SendMessageAsync(thread.Id, question).ConfigureAwait(false);
                bool replied = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    ConversationMessagePage? page = await Client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false);
                    return page != null && page.Messages.Any(m => m.ContentText == answer);
                }, TimeoutMs).ConfigureAwait(false);
                AssertTrue(replied, "the executive answered: " + answer + " " + String.Join("; ", Organization.Errors));
            }

            internal async Task<Vessel> VesselAsync(string name)
            {
                return (await LiveServerSetup.CreateVesselAsync(Client, name, LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            }

            internal async Task<int> VoyagesAsync()
            {
                return (await Db.Voyages.EnumerateAsync(Constants.DefaultTenantId, new EnumerationQuery(50)).ConfigureAwait(false)).Objects.Count;
            }

            internal async Task<HelmCliRun> CliAsync(params string[] args)
            {
                return await HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", BaseUrl, "--token", Session }).ToArray()).ConfigureAwait(false);
            }
        }
    }
}
