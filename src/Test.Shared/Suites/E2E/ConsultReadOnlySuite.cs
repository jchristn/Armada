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
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A consult on a live Admiral with the scripted captain (AG-7.4): an employee whose captain skips every prompt still
    /// answers read only, every writing tool is refused to it, a runtime that cannot be held to reading takes no consults, and
    /// the API and the CLI read what was asked and written.
    /// </summary>
    public sealed class ConsultReadOnlySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ConsultReadOnly";
        private const int TimeoutMs = 60000;
        private const string Answer = "The parser is done.";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "bypass_captain_answers_read_only", "A consult runs read only under a Bypass captain, and writing is refused", async (CancellationToken token) => await RunAsync(), tags: new[] { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Consults launch read only (AG-7.4)", cases);
        }

        private static async Task RunAsync()
        {
            string dataDirectory = TestTemp.NewDirectory("consult-read-only");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database);
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = server.AdminToken });
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            Captain captain = (await client.Captains.CreateAsync(new Captain("consult-captain", AgentRuntimeEnum.ClaudeCode) { MaxConcurrency = 3 }))!;
            Armada.Core.Database.DatabaseDriver db = server.Server!.Components.Database;
            Captain stored = (await db.Captains.ReadAsync(captain.Id))!;
            stored.CliPermissionPolicy = CliPermissionPolicyEnum.Bypass;
            await db.Captains.UpdateAsync(stored);

            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "consult", CaptainId = captain.Id }))!;
            Employee executive = (await db.Employees.ReadAsync(thread.EmployeeId!))!;
            Employee expert = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Parser Expert", PromptTemplateName = "employee.worker", ParentEmployeeId = executive.Id }))!;
            organization.Play(captain.Name, run => run.Prompt.Contains("(consult cns_", StringComparison.Ordinal)
                ? new ScriptedCaptainScript()
                    .Call("send_message", new { to = new[] { executive.Id }, body = "I write from a consult." })
                    .Call("add_vessel", new { fleetId = "flt_none", name = "from-a-consult", repoUrl = "https://example.com/a/b" })
                    .Call("get_employee", new { employeeId = expert.Id })
                    .Say(Answer)
                : new ScriptedCaptainScript()
                    .Call("consult_employee", new { employee = "Parser Expert", question = "Is the parser done?" })
                    .Call("send_message", new { to = new[] { "Parser Expert" }, body = "Thank you for the parser." })
                    .Say("Asked."));
            await client.Conversations.SendMessageAsync(thread.Id, "Ask the expert");
            bool asked = await LiveServerSetup.WaitUntilAsync(async () => organization.RunsOf(captain.Name).Any(r => r.Calls.Count == 2 && r.Lines.Contains("Asked.")) && (await client.Messages.EnumerateAsync())!.TotalRecords > 0, TimeoutMs);
            AssertTrue(asked, "the executive asked and wrote: " + String.Join("; ", organization.Errors) + " " + String.Join(" | ", organization.Runs.SelectMany(r => r.Calls).Select(c => c.Tool + ": " + c.Text)));

            Turn answeringTurn = (await db.Turns.ReadAsync((await client.Consults.EnumerateAsync())!.Objects.Single().TurnId!))!;
            AssertNull((await client.Consults.EnumerateAsync())!.Objects.Single().TicketedUtc, "the answer comes inside the call; " + "the turn " + answeringTurn.State + " waited for: " + answeringTurn.WaitReason + " " + answeringTurn.WaitDetail);
            ScriptedCaptainRun answering = organization.RunsOf(captain.Name).Single(r => r.Prompt.Contains("(consult cns_", StringComparison.Ordinal));
            AssertTrue(answering.ReadOnly, "the harness is started read only");
            AssertFalse(answering.AutoApprove, "and the captain's Bypass does not apply");
            foreach (string tool in new[] { "send_message", "add_vessel" })
            {
                ScriptedCaptainCall write = answering.Calls.Single(c => c.Tool == tool);
                AssertTrue(write.IsError && write.Text.Contains("ConsultReadOnly", StringComparison.Ordinal), tool + " is refused: " + write.Text);
            }

            AssertFalse(answering.Calls.Single(c => c.Tool == "get_employee").IsError, "it may read");
            ScriptedCaptainRun asking = organization.RunsOf(captain.Name).First(r => r.Calls.Any(c => c.Tool == "consult_employee"));
            AssertFalse(asking.ReadOnly, "the asker's own turn is not");
            AssertContains(Answer, asking.Calls[0].Text);
            AssertContains("untrusted", asking.Calls[0].Text.ToLowerInvariant(), "the answer is outside text to the asker");

            Consult consult = (await client.Consults.EnumerateAsync())!.Objects.Single();
            AssertEqual(ConsultStateEnum.Answered, (await client.Consults.GetAsync(consult.Id))!.State);
            AssertEqual(Answer, consult.AnswerText!.Trim());
            AssertEqual(expert.Id, consult.EmployeeId);
            AgentMessage sent = (await client.Messages.EnumerateAsync())!.Objects.Single();
            MessageThreadDetail detail = (await client.Messages.GetThreadAsync(sent.MessageThreadId))!;
            AssertEqual("Thank you for the parser.", detail.Messages.Single().BodyText);

            await CliAsync(server, dataDirectory, consult, sent);

            // Its only captain changes to a runtime nothing holds to reading.
            stored = (await db.Captains.ReadAsync(captain.Id))!;
            stored.Runtime = AgentRuntimeEnum.Cursor;
            await db.Captains.UpdateAsync(stored);
            AuthContext run = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, false, false, "RunToken");
            run.EmployeeId = executive.Id;
            Armada.Core.Services.OrganizationRefusedException refused = await ContactFixture.RefusedAsync<Armada.Core.Services.OrganizationRefusedException>(() =>
                server.Server!.Components.Consults.AskAsync(run, new ConsultRequest { Employee = expert.Id, Question = "And now?" }));
            AssertEqual("ConsultUnsupported", refused.Code);
        }

        private static async Task CliAsync(InProcessArmadaServer server, string dataDirectory, Consult consult, AgentMessage message)
        {
            string[] target = { "--server", server.BaseUrl, "--token", server.AdminToken };
            HelmCliRun list = await HelmCliHarness.RunHandledAsync(new[] { "consult", "list" }.Concat(target).ToArray());
            AssertEqual(0, list.ExitCode, list.StandardError);
            AssertContains(consult.Id, list.Output, "an id is never cut or wrapped");
            AssertContains("Answered", list.Output.Replace("\n", "", StringComparison.Ordinal));
            HelmCliRun show = await HelmCliHarness.RunHandledAsync(new[] { "consult", "show", consult.Id }.Concat(target).ToArray());
            AssertContains(Answer, show.Output);
            AssertContains("to Parser Expert", show.Output);
            HelmCliRun none = await HelmCliHarness.RunHandledAsync(new[] { "consult", "list", "--status", "Failed" }.Concat(target).ToArray());
            AssertContains("No consults.", none.Output);
            HelmCliRun threads = await HelmCliHarness.RunHandledAsync(new[] { "message", "thread" }.Concat(target).ToArray());
            AssertEqual(0, threads.ExitCode, threads.StandardError);
            AssertContains("Open", threads.Output);
            HelmCliRun sent = await HelmCliHarness.RunHandledAsync(new[] { "message", "send", "Hold [the] release", "--thread", message.MessageThreadId }.Concat(target).ToArray());
            AssertEqual(0, sent.ExitCode, sent.Output + sent.StandardError);
            HelmCliRun thread = await HelmCliHarness.RunHandledAsync(new[] { "message", "thread", message.MessageThreadId }.Concat(target).ToArray());
            AssertContains("Hold [the] release", thread.Output, "brackets are text, not markup");
            HelmCliRun json = await HelmCliHarness.RunHandledAsync(new[] { "message", "thread", message.MessageThreadId, "--json" }.Concat(target).ToArray());
            AssertEqual(2, JsonSerializer.Deserialize<MessageThreadDetail>(json.StandardOutput, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } })!.Messages.Count);
            HelmCliRun nobody = await HelmCliHarness.RunHandledAsync(new[] { "message", "send", "Hello" }.Concat(target).ToArray());
            AssertEqual(1, nobody.ExitCode);
            AssertContains("--to", nobody.Output);
            HelmCliRun missing = await HelmCliHarness.RunHandledAsync(new[] { "consult", "show", "cns_missing" }.Concat(target).ToArray());
            AssertTrue(missing.ExitCode != 0, "a consult that does not exist is an error");
        }
    }
}
