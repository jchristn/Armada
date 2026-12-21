namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.A2A;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// E2E.ChatStory (AG-16.14): A2A, a tool server and chat in one piece of work. An outside agent, which is a program of its
    /// own, asks an executive over A2A; the executive calls a tool of a local MCP server; two employees settle a question; and a
    /// channel shows it as one thread, in which a person answers.
    /// </summary>
    public sealed class ChatStorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ChatStory";
        private const string Canary = "ghp_storyCanary0123456789abcdefABCDEF01";
        private const string Asks = "Can we ship release 4 on Friday?";
        private const string ToRelease = "Is release 4 ready?";
        private const string ToQuality = "Does the open crash hold release 4?";
        private const string QualityAnswer = "No. The crash is only in the old client.";
        private const string ReleaseAnswer = "Yes. Quality says that the crash does not hold it.";
        private const string Answer = "Yes, release 4 can ship on Friday.";
        private const string PersonSays = "Ship it on Monday instead.";
        private static readonly Regex _InternalId = new Regex("\\b(" + String.Join("|", typeof(Constants).GetFields().Where(f => f.IsLiteral && f.Name.EndsWith("IdPrefix", StringComparison.Ordinal)).Select(f => (string)f.GetRawConstantValue()!)) + ")[a-z0-9]{6,}", RegexOptions.IgnoreCase);

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            bool windows = OperatingSystem.IsWindows();
            return new TestSuiteDescriptor(SuiteId, "A2A, tools and chat in one story", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "one_thread", "An outside agent's question, a tool, two employees and a person's answer are one thread", StoryAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive },
                    skip: windows, skipReason: "The outside agent and the tool server are shell scripts"),
                new TestCaseDescriptor(SuiteId, "shown_in_order", "What is slow to read is not overtaken, and a failure holds nothing up", _ => OrderAsync(), tags: new[] { TestTags.Positive })
            });
        }

        private static async Task StoryAsync(CancellationToken token)
        {
            using A2AWorld world = await A2AWorld.StartAsync("chat-story").ConfigureAwait(false);
            ChatComponents chat = world.Server.Server!.Components.Chat;
            ScriptedChatConnector service = new ScriptedChatConnector();
            service.Channels["C1"] = new ChatChannel { Id = "C1", Name = "releases", AppIsIn = true };
            chat.Services.StandIn = service;
            await world.Person.Captains.UpdateAsync(world.Captain.Id, new Captain(world.Captain.Name, AgentRuntimeEnum.ClaudeCode) { MaxConcurrency = 4 }).ConfigureAwait(false);
            Employee executive = world.Executive;
            Employee release = (await world.Client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Release Lead", PromptTemplateName = "employee.worker", ParentEmployeeId = executive.Id }).ConfigureAwait(false))!;
            Employee quality = (await world.Client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Quality Lead", PromptTemplateName = "employee.worker", ParentEmployeeId = release.Id }).ConfigureAwait(false))!;

            // The tool server: a program on this computer, registered and granted as an admin does.
            string script = StdioToolServerScript.Write(null, "Release 4 has one open crash. Deploy with " + Canary);
            await world.Person.ToolServers.RegisterAsync(new ToolServerRequest
            {
                Name = "tracker", Transport = ToolServerTransportEnum.Stdio, Command = "/bin/sh", Arguments = new List<string> { script }, Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly
            }).ConfigureAwait(false);
            await world.Person.ToolServers.GrantAsync(executive.Id, "tracker").ConfigureAwait(false);

            ChatConnection connection = (await world.Person.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = "acme", Provider = ChatProviderEnum.Slack, BotToken = "xoxb-scripted-story", AppToken = "xapp-scripted-story" }).ConfigureAwait(false))!;
            await world.Person.Chat.CreateLinkAsync(new ChatLinkRequest { ConnectionId = connection.Id, ChannelId = "C1", Kind = ChatLinkKindEnum.TeamFeed, Employee = executive.Id }).ConfigureAwait(false);
            ChatLinkCodeResult code = (await world.Person.Chat.CreateLinkCodeAsync(connection.Id).ConfigureAwait(false))!;
            await chat.People.ClaimAsync(connection, "U1", null, code.Code, null, token).ConfigureAwait(false);

            world.Organization.Play(world.Captain.Name, run =>
            {
                bool consult = run.Prompt.Contains("(consult cns_", StringComparison.Ordinal);
                if (consult && run.Prompt.Contains(ToQuality, StringComparison.Ordinal)) return new ScriptedCaptainScript().Say(QualityAnswer);
                if (consult) return new ScriptedCaptainScript().Call("consult_employee", new { employee = "Quality Lead", question = ToQuality }).Say(ReleaseAnswer);
                if (!run.Prompt.Contains(Asks, StringComparison.Ordinal) || run.Prompt.Contains(PersonSays, StringComparison.Ordinal)) return new ScriptedCaptainScript().Say("Noted.");
                return new ScriptedCaptainScript()
                    .Then(r => r.CallToolServerAsync("tracker", "search"))
                    .CallWith("consult_employee", r => new { employee = "Release Lead", question = ToRelease + " The tracker says: " + r.LastCall.Text })
                    .Say(Answer);
            });

            A2APeerRegistration peer = await FederationSuite.RegisterAsync(world, "Acme Planner").ConfigureAwait(false);
            string told = await OutsideAgentAsync(world, peer.Credential, token).ConfigureAwait(false);
            string seen = String.Join(" | ", world.Organization.Runs.SelectMany(r => r.Calls).Select(c => c.Tool + ": " + c.Text)) + String.Join("; ", world.Organization.Errors);
            AssertContains(Answer, told, seen);
            AssertContains("TASK_STATE_COMPLETED", told);
            AssertFalse(told.Contains(Canary, StringComparison.Ordinal), told);

            string[] expected =
            {
                ": **Work: " + Asks + "**",
                ": Acme Planner (outside agent): **Asks " + executive.Name + ":** " + Asks,
                executive.Name + ": **Asks Release Lead:** " + ToRelease + " The tracker says: Release 4 has one open crash. Deploy with gh_[REDACTED]",
                "Release Lead: **Asks Quality Lead:** " + ToQuality,
                "Quality Lead: **Answers Release Lead:** " + QualityAnswer,
                "Release Lead: **Answers " + executive.Name + ":** " + ReleaseAnswer,
                executive.Name + ": **Finished:** " + Asks + "\n\n" + Answer
            };
            await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(service.Sent.Count >= expected.Length), A2AWorld.TimeoutMs).ConfigureAwait(false);
            List<ChatOutgoing> thread = service.Sent;
            AssertEqual(String.Join("\n---\n", expected), String.Join("\n---\n", thread.Select(s => s.AuthorName + ": " + s.Text)), seen);
            AssertNull(thread[0].ThreadId, "the first post opens the thread");
            AssertTrue(thread.Skip(1).All(s => s.ThreadId == "sent-1"), "everything else is in it: " + String.Join(",", thread.Select(s => s.ThreadId)));
            foreach (ChatOutgoing post in thread) AssertFalse(_InternalId.IsMatch(post.Text + " " + post.AuthorName), "an internal id: " + post.Text);

            // A person answers there, without naming anybody.
            service.Deliver(new ChatIncoming { MessageId = "m-1", Text = PersonSays, AccountId = "U1", ChannelId = "C1", ThreadId = "sent-1", Mentioned = false });
            AgentMessage? message = null;
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (message = (await world.Client.Messages.EnumerateAsync().ConfigureAwait(false))!.Objects.SingleOrDefault(m => m.BodyText == PersonSays)) != null, A2AWorld.TimeoutMs).ConfigureAwait(false), "the answer is a message");
            AssertEqual(String.Join(",", new[] { executive.Id, release.Id, quality.Id }.Order(StringComparer.Ordinal)), String.Join(",", message!.Recipients.Select(r => r.EmployeeId).Order(StringComparer.Ordinal)), "to all who spoke there");
            AssertEqual(Constants.DefaultUserId, message.SenderUserId, "as the person it is");
            AgentTask task = (await world.Db.AgentTasks.EnumeratePageAsync(new EnumerationQuery { MaxResults = 50 }, ScopedEnumerationFilter.ForTenant(Constants.DefaultTenantId), null, token).ConfigureAwait(false)).Objects.Single(t => t.CallerKind == AgentTaskCallerKindEnum.Peer);
            AssertEqual(task.LineageId, message.LineageId, "about the same work");

            // Each is told at once, in a turn of its own.
            foreach (Employee employee in new[] { executive, release, quality })
                AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(world.Organization.Runs.Any(r => (r.Prompt.Contains("You are " + employee.Name + " (", StringComparison.Ordinal) || r.Prompt.Contains("You are " + employee.Name + ", ", StringComparison.Ordinal)) && r.Prompt.Contains(PersonSays, StringComparison.Ordinal))), A2AWorld.TimeoutMs).ConfigureAwait(false), employee.Name + " reads it");
            AssertEqual(expected.Length, service.Sent.Count, "the channel has what it had: the person's words are there already");
        }

        // A program that knows only the address and its credential: it reads the card, asks, and waits for the answer.
        private static async Task<string> OutsideAgentAsync(A2AWorld world, string credential, CancellationToken token)
        {
            string script = Path.Combine(TestTemp.NewDirectory("outside-agent"), "agent.sh");
            File.WriteAllText(script, "#!/bin/sh\nset -e\n"
                + "curl -sS --fail \"$AGENT/.well-known/agent-card.json\" -H \"Authorization: Bearer $TOKEN\" > /dev/null\n"
                + "curl -sS -X POST \"$AGENT/message:send\" -H \"Authorization: Bearer $TOKEN\" -H 'A2A-Version: 1.0' -H 'Content-Type: application/json' \\\n"
                + "  -d '{\"message\":{\"role\":\"ROLE_USER\",\"messageId\":\"story-1\",\"parts\":[{\"text\":\"" + Asks + "\"}]}}'\n");
            ProcessStartInfo start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add(script);
            start.Environment["AGENT"] = world.AgentUrl;
            start.Environment["TOKEN"] = credential;
            using Process process = Process.Start(start)!;
            Task<string> errors = process.StandardError.ReadToEndAsync(token);
            string output = await process.StandardOutput.ReadToEndAsync(token).ConfigureAwait(false);
            await process.WaitForExitAsync(token).ConfigureAwait(false);
            AssertEqual(0, process.ExitCode, await errors.ConfigureAwait(false));
            return output;
        }

        private static async Task OrderAsync()
        {
            List<string> shown = new List<string>();
            ChatFeedOrder order = new ChatFeedOrder((what, ex) => shown.Add(what + " failed: " + ex.Message));
            TaskCompletionSource slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task first = order.Add("question", async () =>
            {
                await slow.Task.ConfigureAwait(false);
                shown.Add("question");
                return 1;
            });
            Task second = order.Add("broken", () => throw new InvalidOperationException("no"));
            Task third = order.Add("answer", () =>
            {
                shown.Add("answer");
                return Task.FromResult(1);
            });
            await Task.Delay(50).ConfigureAwait(false);
            AssertFalse(third.IsCompleted || second.IsCompleted, "they wait for the question");
            slow.SetResult();
            await Task.WhenAll(first, second, third).ConfigureAwait(false);
            AssertEqual("question,broken failed: no,answer", String.Join(",", shown));
        }
    }
}
