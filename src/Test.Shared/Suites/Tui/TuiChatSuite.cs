namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.ChatSetup;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Slack and Teams in the terminal (AG-16.17): connections and their state, channels, the person's own account, and the mark on a message.
    /// </summary>
    public sealed class TuiChatSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Chat";
        private const string BotToken = "xoxb-1-secret-value";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;
                cases.Add(TuiCase.Sync(Suite, "pages_" + suffix, "The connections, one of them and its channels say what works and what helps at " + suffix, () =>
                {
                    StubHttpHandler stub = TuiChatFixtures.Server();
                    using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=chat", width, height);
                    AssertTrue(host.WaitForText("acme"), "listed\n" + host.Screen());
                    string list = TuiUxCaptureSuite.Save(host, "chat-connections-" + suffix);
                    foreach (string text in new[] { "Needs you to act", "Microsoft refused" }) TuiCase.Contains(list, text, "the list");
                    TuiCase.NotContains(list, "invalid_auth", "no codes");
                    host.Press("n");
                    TuiUxCaptureSuite.Save(host, "chat-connect-" + suffix);
                    host.Press("esc").Press("enter");
                    AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "chat-connection-" + suffix);
                    ChatConnectionScreen screen = (ChatConnectionScreen)host.Tui.Shell.Screen!;
                    screen.ShowPanel("channels");
                    AssertTrue(host.WaitForText("#builds"), "channels\n" + host.Screen());
                    string channels = TuiUxCaptureSuite.Save(host, "chat-channels-" + suffix);
                    TuiCase.Contains(channels, "Direct messages", "the link for direct messages");
                    host.Press("n");
                    TuiUxCaptureSuite.Save(host, "chat-link-" + suffix);
                    host.Press("esc");
                    screen.ShowPanel("messages");
                    AssertTrue(host.WaitForText("Not delivered"), "posts\n" + host.Screen());
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "chat-posts-" + suffix), "The app is not in", "why it did not arrive");
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "connect", "Connecting hides what is typed, refuses the wrong token before it is sent, and sends both", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=chat");
                AssertTrue(host.WaitForText("acme"), "listed\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Name in Armada").Value = "acme";
                InputField app = TuiOutsideFixtures.Field<InputField>(form, "App-level token");
                InputField bot = TuiOutsideFixtures.Field<InputField>(form, "Bot token");
                app.Value = BotToken;
                bot.Value = BotToken;
                host.Pump();
                TuiCase.NotContains(host.Screen(), BotToken, "a token is not shown");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error != null), "refused\n" + host.Screen());
                TuiCase.Contains(form.Error!, "This is the bot token", "which one it is");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/chat/connections"), "nothing was sent");
                app.Value = "xapp-1-value";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/chat/connections") == 1), "sent\n" + host.Screen());
                ChatConnectionRequest sent = stub.LastBody<ChatConnectionRequest>("POST", "/api/v1/chat/connections");
                AssertEqual(ChatProviderEnum.Slack, sent.Provider, "service");
                AssertEqual(BotToken, sent.BotToken, "bot token");
                AssertEqual("xapp-1-value", sent.AppToken, "app-level token");
            }));

            cases.Add(TuiCase.Sync(Suite, "channel", "A channel is linked from its copied link, and a test says what became of it", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                InputField channel = TuiOutsideFixtures.Field<InputField>(form, "Which channel?");
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Executive or manager");
                AssertTrue(host.PumpUntil(() => employee.Options.Count > 1), "employees");
                employee.Choose(employee.Options.Last());
                channel.Value = "https://acme.slack.com/archives/C0123456789";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error != null), "what is in the way is said first\n" + host.Screen());
                TuiCase.Contains(form.Error!, "The app is not in this channel", "the reason");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/chat/links"), "not yet");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/chat/links") == 1), "sent\n" + host.Screen());
                ChatLinkRequest sent = stub.LastBody<ChatLinkRequest>("POST", "/api/v1/chat/links");
                AssertEqual("C0123456789", sent.ChannelId, "channel");
                AssertEqual(ChatLinkKindEnum.Office, sent.Kind, "kind");
                AssertEqual(ChatListenEnum.Mentions, sent.Listen, "only mentions at first");
                ((ChatConnectionScreen)host.Tui.Shell.Screen!).ShowPanel("channels");
                AssertTrue(host.WaitForText("#builds"), "channels\n" + host.Screen());
                host.Press("k");
                AssertTrue(host.WaitForText("The test arrived in the channel."), "test\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "listen_everything", "An office that reads every message can let people who have not linked an account wake it; other kinds offer neither", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<string> kind = TuiOutsideFixtures.Field<SelectField<string>>(form, "What is it for?");
                SelectField<string> listen = TuiOutsideFixtures.Field<SelectField<string>>(form, "It listens to");
                ToggleField strangers = TuiOutsideFixtures.Field<ToggleField>(form, "People who have not linked an account may wake it");
                AssertTrue(listen.Visible && strangers.Visible, "an office listens");
                kind.Choose(kind.Options.First(o => o.Value == nameof(ChatLinkKindEnum.NeedsYou)));
                AssertTrue(host.PumpUntil(() => !strangers.Visible), "Needs You wakes nobody");
                AssertFalse(listen.Visible, "and listens to nothing");
                AssertTrue(TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "Answered in chat").Visible, "Needs You chooses what chat may answer");
                kind.Choose(kind.Options.First(o => o.Value == nameof(ChatLinkKindEnum.Office)));
                AssertTrue(host.PumpUntil(() => strangers.Visible), "an office again");
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Executive or manager");
                AssertTrue(host.PumpUntil(() => employee.Options.Count > 1), "employees");
                employee.Choose(employee.Options.Last());
                TuiOutsideFixtures.Field<InputField>(form, "Which channel?").Value = "C0123456789";
                listen.Choose(listen.Options.First(o => o.Value == nameof(ChatListenEnum.Everything)));
                strangers.SetValue(true);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error != null), "the check comes first\n" + host.Screen());
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/chat/links") == 1), "sent\n" + host.Screen());
                ChatLinkRequest sent = stub.LastBody<ChatLinkRequest>("POST", "/api/v1/chat/links");
                AssertEqual(ChatListenEnum.Everything, sent.Listen, "every message");
                AssertEqual(true, sent.OutsidersMayWake, "people who have not linked may wake it");
                AssertTrue(sent.AnswerKinds == null, "an office answers no cards");
            }));

            cases.Add(TuiCase.Sync(Suite, "answer_kinds", "An admin chooses which kinds of Needs You can be answered in chat, from the kinds the server lets chat answer; the table says it, and whether outsiders may wake an office", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                List<ChatLink> links = TuiChatFixtures.Links();
                links[0].OutsidersMayWake = true;
                links[1].AnswerKinds = new List<string> { InboxItemKinds.Failed };
                stub.Page("/api/v1/chat/links/enumerate", TuiChatFixtures.Pages(links));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                ChatConnectionScreen screen = (ChatConnectionScreen)host.Tui.Shell.Screen!;
                screen.ShowPanel("channels");
                AssertTrue(host.WaitForText("#builds"), "channels\n" + host.Screen());
                GridColumn<ChatLink> wake = screen.Links.VisibleColumns().Single(c => c.Key == "wake");
                GridColumn<ChatLink> answers = screen.Links.VisibleColumns().Single(c => c.Key == "answers");
                AssertEqual("Yes", wake.Value(links[0]), "outsiders may wake the office");
                AssertEqual("-", wake.Value(links[1]), "Needs You wakes nobody");
                AssertEqual("1 kind", answers.Value(links[1]), "what chat may answer");
                AssertEqual("-", answers.Value(links[0]), "an office answers nothing");
                links[1].AnswerKinds.Clear();
                AssertEqual("None", answers.Value(links[1]), "nothing by default");
                AssertEqual("Answered only in Armada", ChatWords.Answers(host.Tui.Context.Loc, links[1]), "in a sentence");

                // The choices are exactly the kinds the server lets chat answer.
                List<string> possible = InboxKindCatalog.All.Where(k => InboxKindCatalog.ForChat(k).Count > 0).Select(k => k.Name).OrderBy(n => n, StringComparer.Ordinal).ToList();
                AssertEqual(String.Join(",", possible), String.Join(",", ChatWords.AnswerKinds.Select(k => k.Key).OrderBy(n => n, StringComparer.Ordinal)), "the kinds of InboxKindCatalog.ForChat");
                foreach (KeyValuePair<string, string[]> kind in ChatWords.AnswerKinds)
                {
                    InboxKind found = InboxKindCatalog.Find(kind.Key)!;
                    AssertFalse(InboxKindCatalog.ForChat(found).Any(o => o.Name.StartsWith("approve", StringComparison.Ordinal)), kind.Key + ": chat never approves");
                }

                host.Press("down");
                host.Press("w");
                FormModal form = TuiOutsideFixtures.Form(host);
                MultiSelectField<string> chosen = TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "Answered in chat");
                AssertTrue(chosen.Visible, "a NeedsYou link offers the choice\n" + host.Screen());
                AssertEqual(InboxItemKinds.Failed, String.Join(",", chosen.Values), "the stored kinds");
                AssertEqual(ChatWords.AnswerKinds.Count, chosen.Options.Count, "every kind chat can answer");
                AssertEqual("Buttons: Deny", chosen.Options.Single(o => o.Value == InboxItemKinds.Review).Detail, "what the card offers");
                chosen.SetValues(new[] { InboxItemKinds.Failed, InboxItemKinds.Review }, true);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => stub.CountFor("PUT", "/api/v1/chat/links/" + TuiChatFixtures.Direct) == 1), "saved\n" + host.Screen());
                ChatLinkRequest sent = stub.LastBody<ChatLinkRequest>("PUT", "/api/v1/chat/links/" + TuiChatFixtures.Direct);
                AssertEqual(InboxItemKinds.Review + "," + InboxItemKinds.Failed, String.Join(",", sent.AnswerKinds!), "the kinds are sent, in the order of the form");
            }));

            cases.Add(TuiCase.Sync(Suite, "edit_keeps_executive", "Changing a linked channel shows the executive it talks to, also when the list of employees arrives after the form", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                stub.Page("/api/v1/employees/enumerate", TuiStandingFixtures.List(new Employee { Id = "emp_ada", Name = "Ada" }, new Employee { Id = "emp_reviewer", Name = "Reviewer" }));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                ((ChatConnectionScreen)host.Tui.Shell.Screen!).ShowPanel("channels");
                AssertTrue(host.WaitForText("#builds"), "channels\n" + host.Screen());
                host.Press("w");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Executive or manager");
                AssertTrue(host.PumpUntil(() => employee.Options.Count > 1), "employees");
                AssertEqual("emp_reviewer", employee.Value, "the stored executive");
            }));

            cases.Add(TuiCase.Sync(Suite, "edit_opens_clean", "Changing a linked channel opens without unsaved changes after the employees arrive, and a change made while they load stays a change", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                stub.Page("/api/v1/employees/enumerate", TuiStandingFixtures.List(new Employee { Id = "emp_ada", Name = "Ada" }, new Employee { Id = "emp_reviewer", Name = "Reviewer" }));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                ((ChatConnectionScreen)host.Tui.Shell.Screen!).ShowPanel("channels");
                AssertTrue(host.WaitForText("#builds"), "channels\n" + host.Screen());
                host.Press("w");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Executive or manager");
                AssertTrue(host.PumpUntil(() => employee.Options.Count > 1), "employees");
                AssertEqual("emp_reviewer", employee.Value, "the stored executive");
                AssertFalse(form.Form.IsDirty, "nothing was changed");
                TuiCase.NotContains(host.Screen(), "Unsaved changes", "no mark");
                employee.Choose(employee.Options.First(o => o.Value == "emp_ada"));
                AssertTrue(form.Form.IsDirty, "a real change shows");

                FormView alone = new FormView();
                SelectField<string> late = alone.AddField("Late", new SelectField<string> { Options = new List<SelectOption<string>> { new SelectOption<string>("", "None") } });
                SelectField<string> touched = alone.AddField("Touched", new SelectField<string> { Options = new List<SelectOption<string>> { new SelectOption<string>("a", "A"), new SelectOption<string>("b", "B") } });
                touched.SetValue("a");
                alone.MarkClean();
                touched.Choose(touched.Options[1]);
                alone.Fill(() =>
                {
                    late.Options = new List<SelectOption<string>> { new SelectOption<string>("x", "X") };
                    late.SetValue("x");
                });
                AssertTrue(alone.IsDirty, "the change made before the fill stays");
                touched.Choose(touched.Options[0]);
                AssertFalse(alone.IsDirty, "the filled field is clean with its new value");
            }));

            cases.Add(TuiCase.Sync(Suite, "own_account", "A person links their own account with a code and unlinks it after a question; only an admin sets up", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/chat/connections/" + TuiChatFixtures.Slack);
                AssertTrue(host.WaitForText("Acme Corporation"), "page\n" + host.Screen());
                host.Press("c");
                AssertTrue(host.WaitForText("link " + TuiChatFixtures.Code), "code\n" + host.Screen());
                host.Press("esc");
                ((ChatConnectionScreen)host.Tui.Shell.Screen!).ShowPanel("people");
                AssertTrue(host.WaitForText("dana"), "people\n" + host.Screen());
                host.Press("x");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "asked\n" + host.Screen());
                AssertEqual(0, stub.CountFor("DELETE", "/api/v1/chat/people/" + TuiChatFixtures.Person), "not yet");
                host.Press("y");
                AssertTrue(host.PumpUntil(() => stub.CountFor("DELETE", "/api/v1/chat/people/" + TuiChatFixtures.Person) == 1), "unlinked\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "grant", "Writing first in a channel is given for chosen channels and a pace; a channel that outsiders read is not offered", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                List<ChatLink> links = TuiChatFixtures.Links();
                links.Add(new ChatLink { Id = "chl_inside", ConnectionId = TuiChatFixtures.Slack, ChannelId = "C2", ChannelName = "team-of-the-nightly-release-builds", Kind = ChatLinkKindEnum.TeamFeed, EmployeeId = "emp_reviewer" });
                stub.Page("/api/v1/chat/links/enumerate", TuiChatFixtures.Pages(links));
                string path = "/api/v1/employees/emp_1/authority";
                stub.Json("POST", path + "/preview", "{\"Lines\":[{\"Kind\":\"UseChat\",\"WithoutAsking\":true,\"Grants\":[{\"Limits\":[{\"Text\":\"In #team-of-the-nightly-release-builds.\"},{\"Text\":\"At most 3 posts an hour on each channel.\"}]}]}],\"NotCovered\":[]}");
                stub.Json("POST", path, "{\"Id\":\"aut_1\"}");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=chat");
                FormModal form = new AuthorityDialogs(host.Tui.Context).Grant("emp_1", "Scout", AuthorityKindEnum.UseChat);
                MultiSelectField<string> channels = TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "In which channels?");
                AssertTrue(host.PumpUntil(() => channels.Options.Count > 0), "read\n" + host.Screen());
                AssertEqual("#team-of-the-nightly-release-builds (acme)|Every linked channel of acme", String.Join("|", channels.Options.Select(o => o.Label)), "never #builds, which outsiders read");
                channels.SetValues(new[] { "chl_inside" }, false);
                TuiOutsideFixtures.Field<InputField>(form, "Posts an hour").Value = "3";
                host.Pump();
                TuiUxCaptureSuite.Save(host, "chat-grant");
                form.RunSubmit();
                AssertTrue(host.WaitForText("At most 3 posts an hour"), "what it means\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, "chat-grant-confirm");
                host.Press("y");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", path) == 1), "given\n" + host.Screen());
                AuthorityGrantRequest sent = stub.LastBody<AuthorityGrantRequest>("POST", path);
                AssertEqual("Channel,chl_inside,3", sent.Scopes.Single().Kind + "," + sent.Scopes.Single().Value + "," + sent.RatePerHour, "where and how often");
            }));

            cases.Add(TuiCase.Sync(Suite, "apps", "The Slack manifest is shown to copy; the Teams package is saved, and what is left to do is said", () =>
            {
                StubHttpHandler stub = TuiChatFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=chat");
                AssertTrue(host.WaitForText("acme"), "listed\n" + host.Screen());
                host.Press("m");
                AssertTrue(host.WaitForText("display_information"), "manifest\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, "chat-slack-app");
                host.Press("esc");
                host.Tui.Context.Navigate("/chat/connections/" + TuiChatFixtures.Teams);
                AssertTrue(host.WaitForText("The client secret ends on"), "page\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, "chat-teams");
                host.Press("m");
                FormModal form = TuiOutsideFixtures.Form(host);
                string folder = System.IO.Directory.CreateTempSubdirectory("armada-chat-").FullName;
                string path = System.IO.Path.Combine(folder, "app.zip");
                TuiOutsideFixtures.Field<InputField>(form, "Save to").Value = path;
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Enter this as the messaging endpoint"), "steps\n" + host.Screen());
                AssertEqual(4, System.IO.File.ReadAllBytes(path).Length, "saved");
                System.IO.Directory.Delete(folder, true);
            }));

            cases.Add(TuiCase.Sync(Suite, "source", "A message says where it was written and what became of it there", () =>
            {
                LocalizationService loc = new LocalizationService();
                ChatMessageSource source = new ChatMessageSource { Provider = ChatProviderEnum.Slack, ChannelName = "builds" };
                AssertEqual("Written in Slack, #builds", ChatWords.Source(loc, source), "a channel");
                source.DeletedUtc = DateTime.UtcNow;
                AssertEqual("Written in Slack, #builds (deleted there since). Armada keeps the text as it was first written.", ChatWords.Source(loc, source), "deleted");
                AssertEqual("Written in Microsoft Teams", ChatWords.Source(loc, new ChatMessageSource { Provider = ChatProviderEnum.Teams, IsDirect = true }), "a direct message");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Slack and Teams", cases: cases);
        }
    }
}
