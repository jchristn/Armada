namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Commands;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>CLI question requests and the numbered interactive reader.</summary>
    public sealed class ClientQuestionsCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.QuestionsCli";
        private const string Path = "/api/v1/conversations/ath_question/questions/cqs_question";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "CLI conversation questions", new List<TestCaseDescriptor>
            {
                Case("Q1", "One question is asked without a position, and one answer sends it", Q1Async),
                Case("Q2", "Four questions of every kind are asked one at a time, and one request sends all", Q2Async),
                Case("Q3", "/back from question 3 shows and keeps every answer, and the changed one is sent", Q3Async),
                Case("Q4", "/dismiss on question 2 closes the set without an answer", Q4Async),
                Case("Q5", "A set closed elsewhere on question 2 is told with its outcome, and nothing is sent", Q5Async),
                Case("Q6", "A command that is cut off on question 3 starts again at question 1, and the set stays open", Q6Async),
                Case("back", "/back at each prompt, clearing a part of an answer, and a refusal that leaves the set open", BackAsync),
                Case("stop_each_prompt", "/dismiss, /cancel and EOF work at every prompt, and only /dismiss dismisses", StopEachPromptAsync),
                Case("limits", "Blank and too long words are asked again, and the longest allowed are sent", LimitsAsync),
                Case("request_failures", "A failed answer or dismissal is an error and is never told as done", RequestFailuresAsync),
                Case("cancelled", "A cancelled command sends nothing and leaves the set open", CancelledAsync),
                Case("prompt", "All kinds and Other are read with no recommended default", PromptAsync),
                Case("eof", "EOF and cancel leave open; only explicit dismiss dismisses", EofAsync),
                Case("commands", "Repeated options/text send every question, explicit conversation wins and dismiss sends no answer", CommandsAsync),
                Case("failures", "409, HTTP errors, missing and empty responses return failure", FailuresAsync),
                Case("redirected", "Follow prints questions and IDs without reading redirected input or JSON", FollowAsync),
                Case("arguments", "Repeated values merge, text keeps its colons, and wrong numbers or lengths are refused", ArgumentsAsync),
                Case("lookup", "Dismiss finds the conversation in Needs You, and an unknown set is never written to", LookupAsync)
            });
        }

        private static TestCaseDescriptor Case(string id, string text, Func<Task> run) => new TestCaseDescriptor(Suite, id, text, _ => run(), tags: new[] { TestTags.Positive });

        // Each line is what a person types; the prompts up to the next line are what they saw first.
        private sealed class Person : StringReader
        {
            internal Person(StringWriter output, params string[] lines) : base(String.Join("\n", lines) + (lines.Length > 0 ? "\n" : ""))
            {
                _Output = output;
            }

            internal List<string> Saw { get; } = new List<string>();

            internal Action<int>? BeforeLine { get; set; } = null;

            private readonly StringWriter _Output;
            private int _Seen = 0;

            public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
            {
                string all = _Output.ToString();
                Saw.Add(all.Substring(_Seen));
                _Seen = all.Length;
                BeforeLine?.Invoke(Saw.Count);
                return base.ReadLineAsync(cancellationToken);
            }
        }

        // The set on the server, and what the command did with it.
        private sealed class Server
        {
            internal ConversationQuestionSet Set { get; set; } = TuiAskQuestionsSuite.Set();

            internal List<List<ConversationQuestionAnswer>> Sent { get; } = new List<List<ConversationQuestionAnswer>>();

            internal int Dismissed { get; private set; } = 0;

            internal Func<Exception?>? Refuse { get; set; } = null;

            internal bool Unreadable { get; set; } = false;

            internal Task<ConversationQuestionSet> AskAsync(TextReader input, TextWriter output)
            {
                return QuestionPrompt.AskAsync(Copy(Set.State), input, output, () => Task.FromResult(Unreadable ? null : Copy(Set.State)), answers =>
                {
                    Sent.Add(answers);
                    if (Refuse?.Invoke() is Exception refused) throw refused;
                    Set.State = ConversationQuestionStateEnum.Answered;
                    return Task.FromResult(Copy(Set.State));
                }, () =>
                {
                    Dismissed++;
                    if (Refuse?.Invoke() is Exception refused) throw refused;
                    Set.State = ConversationQuestionStateEnum.Dismissed;
                    return Task.FromResult(Copy(Set.State));
                }, CancellationToken.None);
            }

            private ConversationQuestionSet Copy(ConversationQuestionStateEnum state)
            {
                ConversationQuestionSet copy = ArmadaJson.Deserialize<ConversationQuestionSet>(ArmadaJson.Serialize(Set))!;
                copy.State = state;
                return copy;
            }
        }

        private static string Text(List<ConversationQuestionAnswer> answers) => String.Join("|", answers.Select(a => a.Question + ":" + String.Join(",", a.Choices) + ":" + a.Text));

        private static async Task Q1Async()
        {
            Server server = new Server();
            server.Set.Questions = new List<ConversationQuestion> { server.Set.Questions[0] };
            StringWriter output = new StringWriter();
            ConversationQuestionSet result = await server.AskAsync(new Person(output, "2", "", "send"), output).ConfigureAwait(false);
            AssertEqual("1:2:", Text(server.Sent.Single()));
            AssertEqual(ConversationQuestionStateEnum.Answered, result.State);
            AssertContains("System: Pick a system", output.ToString());
            AssertFalse(output.ToString().Contains("Question 1") || output.ToString().Contains(" of 1") || output.ToString().Contains("1. System"), "no position: " + output);
        }

        private static async Task Q2Async()
        {
            Server server = new Server();
            StringWriter output = new StringWriter();
            Person person = new Person(output, "", "", "2", "other one", "1,2", "", "1", "", "", "four", "send");
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertEqual("1:2:other one|2:1,2:|3:1:|4::four", Text(server.Sent.Single()), "one request with four answers");
            string[] texts = server.Set.Questions.Select(q => q.Question).ToArray();
            int[] shownBefore = new[] { 0, 4, 6, 8 };
            for (int i = 0; i < 4; i++)
            {
                string shown = person.Saw[shownBefore[i]];
                AssertContains("Question " + (i + 1) + " of 4", shown);
                for (int j = 0; j < 4; j++) AssertEqual(i == j, shown.Contains(texts[j]), "question " + (i + 1) + ": " + texts[j]);
            }

            AssertContains("This needs one option", person.Saw[2], "the next question waits for an answer");
            AssertFalse(person.Saw[2].Contains("Question 2"), "still question 1");
            AssertContains("This needs your own words", person.Saw[9]);
            AssertContains("Type send", person.Saw[10]);
            AssertFalse(person.Saw.Take(10).Any(s => s.Contains("Type send")), "send is asked at the end only");
        }

        private static async Task Q3Async()
        {
            Server server = new Server();
            StringWriter output = new StringWriter();
            Person person = new Person(output, "1", "one", "1,2", "two", "/back", "2", "", "2", "three", "four", "send");
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertContains("Question 2 of 4", person.Saw[5]);
            AssertContains("Your answer: option 1,2 - two", person.Saw[5], "the kept answer is shown");
            AssertEqual("1:1:one|2:2:two|3:2:three|4::four", Text(server.Sent.Single()));
        }

        private static async Task Q4Async()
        {
            Server server = new Server();
            StringWriter output = new StringWriter();
            ConversationQuestionSet result = await server.AskAsync(new Person(output, "1", "", "/dismiss", "2", "send"), output).ConfigureAwait(false);
            AssertEqual(1, server.Dismissed);
            AssertEqual(0, server.Sent.Count, "no answer is sent");
            AssertEqual(ConversationQuestionStateEnum.Dismissed, result.State);
            AssertContains("Dismissed.", output.ToString());
            AssertFalse(output.ToString().Contains("already"), "closed here, not elsewhere");
        }

        private static async Task Q5Async()
        {
            Dictionary<ConversationQuestionStateEnum, string> outcomes = new Dictionary<ConversationQuestionStateEnum, string>
            {
                [ConversationQuestionStateEnum.Answered] = "already answered", [ConversationQuestionStateEnum.Dismissed] = "already dismissed", [ConversationQuestionStateEnum.Superseded] = "already closed by a message"
            };
            foreach (KeyValuePair<ConversationQuestionStateEnum, string> outcome in outcomes)
            {
                Server server = new Server();
                StringWriter output = new StringWriter();
                Person person = new Person(output, "1", "", "2", "mine", "1", "", "four", "send");
                person.BeforeLine = line => { if (line == 3) server.Set.State = outcome.Key; };
                ConversationQuestionSet result = await server.AskAsync(person, output).ConfigureAwait(false);
                AssertEqual(outcome.Key, result.State);
                AssertContains(outcome.Value, output.ToString());
                AssertContains("Nothing you entered was sent.", output.ToString());
                AssertFalse(output.ToString().Contains("Question 3"), "no further question");
                AssertEqual(0, server.Sent.Count + server.Dismissed, "nothing is sent");

                // Closed between the last look and the request: the refusal of the server is told the same way.
                foreach (string last in new[] { "send", "/dismiss" })
                {
                    server = new Server();
                    server.Refuse = () => { server.Set.State = outcome.Key; return new HttpRequestException("closed", null, HttpStatusCode.Conflict); };
                    output = new StringWriter();
                    result = await server.AskAsync(new Person(output, "1", "", "2", "", "1", "", "four", last), output).ConfigureAwait(false);
                    AssertEqual(1, server.Sent.Count + server.Dismissed, "the refused request was seen");
                    AssertEqual(outcome.Key, result.State);
                    AssertContains(outcome.Value, output.ToString());
                }
            }
        }

        private static async Task Q6Async()
        {
            Server server = new Server();
            StringWriter output = new StringWriter();
            ConversationQuestionSet result = await server.AskAsync(new Person(output, "1", "one", "2", "two", "1"), output).ConfigureAwait(false);
            AssertContains("Question 3 of 4", output.ToString());
            AssertEqual(ConversationQuestionStateEnum.Open, result.State, "still open");
            AssertContains("armada question answer cqs_question", output.ToString(), "how to answer later");
            output = new StringWriter();
            Person person = new Person(output);
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertContains("Question 1 of 4", person.Saw.Single());
            AssertFalse(person.Saw.Single().Contains("Your answer"), "nothing is kept");
            AssertEqual(0, server.Sent.Count + server.Dismissed);
        }

        private static async Task BackAsync()
        {
            Server server = new Server { Unreadable = true };
            StringWriter output = new StringWriter();
            // Question 1 has nothing before it. An option typed before /back is kept. 0 and - empty a part, and both at once do not fit.
            Person person = new Person(output, "/back", "1", "one", "2", "/back", "0", "", "", "two", "1", "three", "/back", "", "-", "four", "/back", "4", "send");
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertContains("This is the first question.", person.Saw[1]);
            AssertContains("Your answer: option 1 - one", person.Saw[5]);
            AssertContains("Your answer: option 2", person.Saw[7], "the option typed before /back");
            AssertContains("Question 3 of 4", person.Saw[12], "/back at the words of question 4");
            AssertContains("Your answer: four", person.Saw[16], "/back from the end shows the last question");
            AssertEqual("1::one|2:2:two|3:1:|4::4", Text(server.Sent.Single()));
            person = new Person(output = new StringWriter(), "1", "one", "/back", "0", "-", "", "", "1", "", "1", "", "-", "/back", "", "send");
            server = new Server();
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertContains("This needs one option", person.Saw[5], "an emptied answer does not go on");
            AssertEqual("1:1:one|2:1:|3:1:|4::-", Text(server.Sent.Single()), "a dash is an answer where there is nothing to choose");

            // A conflict that leaves the questions open, such as a retired executive, is an error with the reason of the server.
            server = new Server { Refuse = () => new HttpRequestException("Ava is retired.", null, HttpStatusCode.Conflict) };
            await AssertThrowsAsync<HttpRequestException>(() => server.AskAsync(new Person(output, "1", "", "1", "", "1", "", "four", "send"), output)).ConfigureAwait(false);
            AssertEqual(1, server.Sent.Count);
        }

        private static async Task StopEachPromptAsync()
        {
            // Two prompts for each question with options, one for the open one, and the last for send.
            string[] lines = new[] { "1", "one", "2", "two", "1", "three", "four" };
            foreach (string? stop in new[] { "/dismiss", "/cancel", null })
            {
                for (int prompt = 0; prompt <= lines.Length; prompt++)
                {
                    Server server = new Server();
                    StringWriter output = new StringWriter();
                    List<string> typed = lines.Take(prompt).ToList();
                    if (stop != null) typed.Add(stop);
                    Person person = new Person(output, typed.ToArray());
                    ConversationQuestionSet result = await server.AskAsync(person, output).ConfigureAwait(false);
                    string where = (stop ?? "EOF") + " at prompt " + (prompt + 1);
                    AssertEqual(prompt + 1, person.Saw.Count, where + ": stopped at once");
                    AssertContains("/dismiss", person.Saw.Last(), where + ": offered");
                    AssertEqual(0, server.Sent.Count, where + ": no answer");
                    AssertEqual(stop == "/dismiss" ? 1 : 0, server.Dismissed, where);
                    AssertEqual(stop == "/dismiss" ? ConversationQuestionStateEnum.Dismissed : ConversationQuestionStateEnum.Open, result.State, where);
                    AssertEqual(stop != "/dismiss", output.ToString().Contains("armada question answer cqs_question"), where + ": how to answer later");
                }
            }
        }

        private static async Task LimitsAsync()
        {
            Server server = new Server();
            server.Set.Questions = new List<ConversationQuestion> { server.Set.Questions[3], server.Set.Questions[0] };
            string longest = new string('x', ConversationQuestionAnswer.MaxTextLength);
            StringWriter output = new StringWriter();
            Person person = new Person(output, "   ", longest + "x", longest, "", longest + "x", "7", "3", "", "1", "", "send");
            await server.AskAsync(person, output).ConfigureAwait(false);
            AssertContains("This needs your own words", person.Saw[1], "blank");
            AssertContains("up to 4000 characters", person.Saw[2], "too long");
            AssertContains("Question 2 of 2", person.Saw[3], "the longest allowed goes on");
            AssertContains("This needs one option", person.Saw[5], "too long beside a choice");
            AssertContains("Options must be numbers from 1 to 6.", person.Saw[6]);
            AssertContains("This needs one option", person.Saw[8], "an option the question does not have");
            AssertEqual("1::" + longest + "|2:1:", Text(server.Sent.Single()));
        }

        private static async Task RequestFailuresAsync()
        {
            foreach (HttpStatusCode status in new[] { HttpStatusCode.InternalServerError, HttpStatusCode.Forbidden, HttpStatusCode.NotFound })
            {
                foreach (string last in new[] { "send", "/dismiss" })
                {
                    Server server = new Server { Refuse = () => new HttpRequestException("Store is down", null, status) };
                    StringWriter output = new StringWriter();
                    await AssertThrowsAsync<HttpRequestException>(() => server.AskAsync(new Person(output, "1", "", "1", "", "1", "", "four", last), output), last + " " + status).ConfigureAwait(false);
                    AssertEqual(1, server.Sent.Count + server.Dismissed, "the request was seen, once");
                    AssertFalse(output.ToString().Contains("Answered.") || output.ToString().Contains("Dismissed."), last + " " + status + ": not told as done");
                    AssertEqual(ConversationQuestionStateEnum.Open, server.Set.State);
                }
            }
        }

        private static async Task CancelledAsync()
        {
            using CancellationTokenSource source = new CancellationTokenSource();
            int reads = 0;
            int writes = 0;
            StringWriter output = new StringWriter();
            Person person = new Person(output, "1", "one", "2", "two", "1", "three", "four", "send");
            person.BeforeLine = line => { if (line == 3) source.Cancel(); };
            await AssertThrowsAsync<OperationCanceledException>(() => QuestionPrompt.AskAsync(TuiAskQuestionsSuite.Set(), person, output,
                () => { reads++; return Task.FromResult<ConversationQuestionSet?>(TuiAskQuestionsSuite.Set()); },
                _ => { writes++; return Task.FromResult(TuiAskQuestionsSuite.Set()); },
                () => { writes++; return Task.FromResult(TuiAskQuestionsSuite.Set()); }, source.Token)).ConfigureAwait(false);
            AssertEqual(1, reads, "question 1 was finished");
            AssertEqual(3, person.Saw.Count, "stopped on question 2");
            AssertEqual(0, writes, "nothing is sent or dismissed");
        }

        private static async Task PromptAsync()
        {
            ConversationQuestionSet set = TuiAskQuestionsSuite.Set();
            StringWriter output = new StringWriter();
            QuestionPrompt.Write(set, output);
            AssertContains("cqs_question", output.ToString());
            AssertContains("recommended", output.ToString());
            AssertContains("1. Yes", output.ToString());
            List<ConversationQuestionAnswer>? answers = await QuestionPrompt.ReadAsync(set, new StringReader("2\nother one\n1,2\nother two\n2\nother three\nother four\nsend\n"), output, () => throw new InvalidOperationException("not dismissed"), CancellationToken.None).ConfigureAwait(false);
            AssertNotNull(answers);
            AssertEqual(4, answers!.Count);
            AssertEqual("2", String.Join(",", answers[0].Choices));
            AssertEqual("1,2", String.Join(",", answers[1].Choices));
            AssertEqual("2", String.Join(",", answers[2].Choices));
            AssertEqual(0, answers[3].Choices.Count);
            AssertEqual("other four", answers[3].Text);
            answers = await QuestionPrompt.ReadAsync(set, new StringReader("\none\n\ntwo\n\nthree\nfour\nsend\n"), output, () => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
            AssertTrue(answers!.All(a => a.Choices.Count == 0), "Other alone never selects a recommendation");
            ConversationQuestionSet single = new ConversationQuestionSet { Questions = new List<ConversationQuestion> { set.Questions[0] } };
            answers = await QuestionPrompt.ReadAsync(single, new StringReader("\n\n1,2\n\n2\n\nsend\n"), output, () => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
            AssertEqual("2", String.Join(",", answers![0].Choices), "blank and invalid multiple selections reprompt");
            ConversationQuestionSet multiple = new ConversationQuestionSet { Questions = new List<ConversationQuestion> { set.Questions[1] } };
            StringWriter spaced = new StringWriter();
            answers = await QuestionPrompt.ReadAsync(multiple, new StringReader(" 1, 2 \n\nsend\n"), spaced, () => Task.CompletedTask, CancellationToken.None).ConfigureAwait(false);
            AssertNotNull(answers, "spaces are accepted: " + spaced);
            AssertEqual("1,2", String.Join(",", answers![0].Choices), "spaces around numbers are accepted");
            AssertFalse(spaced.ToString().Contains("Options must be"), "not asked again");
            AssertEqual("1,3", String.Join(",", QuestionPrompt.Parse(new[] { "2: 1, 3" }, Array.Empty<string>())[0].Choices));
            foreach (string wrong in new[] { "1,", "1 2", "1, 7", "-1", "," })
                AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(new[] { wrong }, Array.Empty<string>()));
            AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(new[] { "0" }, Array.Empty<string>()));
            AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(Array.Empty<string>(), new[] { "1:a", "1:b" }));
        }

        private static async Task EofAsync()
        {
            int dismissed = 0;
            foreach (string input in new[] { "", "2\n", "2\nwords\n", "/cancel\n", "2\n/dismiss\n", "/dismiss\n" })
            {
                List<ConversationQuestionAnswer>? answers = await QuestionPrompt.ReadAsync(TuiAskQuestionsSuite.Set(), new StringReader(input), new StringWriter(), () => { dismissed++; return Task.CompletedTask; }, CancellationToken.None).ConfigureAwait(false);
                AssertNull(answers, "no partial answers on EOF or cancellation");
            }
            AssertEqual(2, dismissed, "only explicit dismissal");
        }

        private static StubHttpHandler Stub()
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("GET", "/api/v1/inbox/cqs_question", ArmadaJson.Serialize(new InboxItemDetail { QuestionSet = TuiAskQuestionsSuite.Set() }));
            stub.Json("POST", Path + "/answer", ArmadaJson.Serialize(new ConversationQuestionAnswerResponse { QuestionSet = TuiAskQuestionsSuite.Set() }));
            stub.Json("POST", Path + "/dismiss", ArmadaJson.Serialize(TuiAskQuestionsSuite.Set()));
            return stub;
        }

        private static async Task CommandsAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            HelmCliRun run = await server.RunAsync("question-answer", "question", "answer", "cqs_question", "--option", "1:2", "--option", "2:1,2", "--option", "3:1", "--text", "1:Other", "--text", "4:notes", "--json").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
            AssertTrue(stub.Saw("GET", "/api/v1/inbox/cqs_question"), "capture observed lookup before write");
            ConversationQuestionAnswerRequest sent = stub.LastBody<ConversationQuestionAnswerRequest>("POST", Path + "/answer");
            AssertEqual(4, sent.Answers.Count);
            AssertEqual("1,2", String.Join(",", sent.Answers[1].Choices));
            AssertEqual("Other", sent.Answers[0].Text);
            AssertEqual("notes", sent.Answers[3].Text);
            // An explicit conversation bypasses a stale inbox association.
            stub.Json("GET", "/api/v1/inbox/cqs_question", "{}", HttpStatusCode.NotFound);
            run = await server.RunAsync("question-explicit", "question", "answer", "cqs_question", "--conversation", "ath_question", "--option", "2").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
            AssertEqual(1, stub.CountFor("GET", "/api/v1/inbox/cqs_question"));
            AssertEqual(1, stub.LastBody<ConversationQuestionAnswerRequest>("POST", Path + "/answer").Answers[0].Question);
            run = await server.RunAsync("question-dismiss", "question", "dismiss", "cqs_question", "--conversation", "ath_question").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
            AssertEqual(1, stub.CountFor("POST", Path + "/dismiss"));
            AssertEqual(2, stub.CountFor("POST", Path + "/answer"), "dismiss never answers");
            run = await server.RunAsync("question-empty", "question", "answer", "cqs_question").ConfigureAwait(false);
            AssertTrue(run.ExitCode != 0, "empty input refused without reading stdin");
            AssertEqual(2, stub.CountFor("POST", Path + "/answer"));
        }

        private static async Task FailuresAsync()
        {
            foreach (HttpStatusCode status in new[] { HttpStatusCode.Conflict, HttpStatusCode.BadRequest, HttpStatusCode.Forbidden, HttpStatusCode.NotFound, HttpStatusCode.InternalServerError, HttpStatusCode.OK })
            {
                StubHttpHandler stub = Stub();
                stub.Json("POST", Path + "/answer", status == HttpStatusCode.OK ? "null" : "{\"Message\":\"QuestionClosed\"}", status);
                stub.Json("POST", Path + "/dismiss", status == HttpStatusCode.OK ? "null" : "{\"Message\":\"QuestionClosed\"}", status);
                using HelmStubServer server = new HelmStubServer(stub);
                HelmCliRun run = await server.RunAsync("question-failure", "question", "answer", "cqs_question", "--conversation", "ath_question", "--option", "2").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "answer fails: " + status);
                AssertEqual(1, stub.CountFor("POST", Path + "/answer"), "the failure came from the captured answer request");
                run = await server.RunAsync("question-dismiss-failure", "question", "dismiss", "cqs_question", "--conversation", "ath_question").ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, "dismiss fails: " + status);
                AssertEqual(1, stub.CountFor("POST", Path + "/dismiss"), "the failure came from the captured dismiss request");
            }
        }

        private static async Task FollowAsync()
        {
            StubHttpHandler stub = Stub();
            Employee employee = new Employee("Ava", "Help") { Id = "emp_ava" };
            stub.Json("GET", "/api/v1/employees/emp_ava", ArmadaJson.Serialize(employee));
            stub.Json("POST", "/api/v1/conversations", ArmadaJson.Serialize(new Conversation { Id = "ath_question", EmployeeId = employee.Id }));
            stub.Json("POST", "/api/v1/conversations/ath_question/messages", ArmadaJson.Serialize(new ConversationMessageSendResponse { MessageId = "amg_user" }));
            stub.Json("GET", "/api/v1/conversations/ath_question", ArmadaJson.Serialize(new ConversationDetail { Conversation = new Conversation { Id = "ath_question", EmployeeId = employee.Id } }));
            stub.Json("POST", "/api/v1/conversations/ath_question/messages/enumerate", ArmadaJson.Serialize(new ConversationMessagePage { Messages = new List<ConversationMessage>
            {
                new ConversationMessage { Id = "amg_user", Sequence = 1, Role = ConversationMessageRoleEnum.User },
                new ConversationMessage { Id = "amg_question", Sequence = 2, Role = ConversationMessageRoleEnum.Assistant, Kind = ConversationMessageKindEnum.Question, QuestionSet = TuiAskQuestionsSuite.Set() }
            } }));
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (bool json in new[] { false, true })
            {
                List<string> args = new List<string> { "employee", "say", "emp_ava", "Hello", "--follow" };
                if (json) args.Add("--json");
                HelmCliRun run = await server.RunAsync("question-follow", args.ToArray()).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
                AssertContains("cqs_question", run.Output + run.StandardOutput);
                AssertContains("Pick a system", run.Output + run.StandardOutput);
            }
            AssertEqual(0, stub.CountFor("POST", Path + "/answer"), "non-interactive and JSON never answer implicitly");
        }

        private static Task ArgumentsAsync()
        {
            List<ConversationQuestionAnswer> answers = QuestionPrompt.Parse(new[] { "2:3", "2", "2:1,3" }, new[] { "2:Ratio 1:2", "3:" + new string('x', ConversationQuestionAnswer.MaxTextLength) });
            AssertEqual("1:2|2:3,1|3:", String.Join("|", answers.Select(a => a.Question + ":" + String.Join(",", a.Choices))), "in question order, a bare number answers question 1, repeats count once");
            AssertEqual("Ratio 1:2", answers[1].Text, "only the first colon separates");
            foreach (string option in new[] { "", " ", "0", "7", "-1", "a", "1:", "0:1", "5:1", "1:1,,2", ":1" })
                AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(new[] { option }, Array.Empty<string>()));
            foreach (string text in new[] { "", "  ", "2:", "2:  ", "5:words", "note: words", "1:" + new string('x', ConversationQuestionAnswer.MaxTextLength + 1) })
                AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(Array.Empty<string>(), new[] { text }));
            AssertThrows<ArgumentException>(() => QuestionPrompt.Parse(Array.Empty<string>(), Array.Empty<string>()));
            return Task.CompletedTask;
        }

        private static async Task LookupAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string conversation in new[] { "", "  " })
            {
                HelmCliRun found = await server.RunAsync("question-dismiss-lookup", "question", "dismiss", "cqs_question", "--conversation", conversation, "--json").ConfigureAwait(false);
                AssertEqual(0, found.ExitCode, found.Output + found.StandardError);
                AssertContains("cqs_question", found.Output + found.StandardOutput, "--json prints the set");
            }

            AssertEqual(2, stub.CountFor("GET", "/api/v1/inbox/cqs_question"), "a blank conversation is looked up like an absent one");
            AssertEqual(2, stub.CountFor("POST", Path + "/dismiss"));
            HelmCliRun run = await server.RunAsync("question-dismiss-option", "question", "dismiss", "cqs_question", "--option", "1").ConfigureAwait(false);
            AssertTrue(run.ExitCode != 0, "dismiss refuses an answer");
            stub.Json("GET", "/api/v1/inbox/cqs_question", "{\"Message\":\"Not found\"}", HttpStatusCode.NotFound);
            foreach (string[] args in new[] { new[] { "question", "answer", "cqs_question", "--option", "1" }, new[] { "question", "dismiss", "cqs_question" } })
            {
                run = await server.RunAsync("question-unknown", args).ConfigureAwait(false);
                AssertTrue(run.ExitCode != 0, args[1] + " of an unknown set fails");
            }

            stub.Json("GET", "/api/v1/inbox/cqs_question", ArmadaJson.Serialize(new InboxItemDetail()));
            run = await server.RunAsync("question-other-kind", "question", "answer", "cqs_question", "--option", "1").ConfigureAwait(false);
            AssertTrue(run.ExitCode != 0, "an item without questions fails");
            AssertEqual(2, stub.CountFor("POST", Path + "/dismiss"), "nothing more is dismissed");
            AssertEqual(0, stub.CountFor("POST", Path + "/answer"), "nothing is answered");
        }
    }
}
