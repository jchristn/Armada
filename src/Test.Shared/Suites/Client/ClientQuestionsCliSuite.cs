namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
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
