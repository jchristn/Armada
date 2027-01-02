namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The questions an executive asks the person in a conversation: what may be asked and answered, who may answer, and how
    /// the answer reaches the next turn.
    /// </summary>
    public sealed class ConversationQuestionsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ConversationQuestions";

        // case | questions | answers | step | can go on, next, back, is last, restored
        // The same rows are in conversationQuestions.test.ts of the dashboard. An answer is "-" for none, option numbers joined
        // by "+", a word for text, or both joined by "&". The step "none" is the start, and answers kept without a step.
        private static readonly string[] _Steps = new[]
        {
            "one_question_empty | 1 | - | 1 | no 1 1 yes 1",
            "one_question_answered | 1 | 2 | 1 | yes 1 1 yes 1",
            "first_waits_for_an_answer | 4 | - - - - | 1 | no 1 1 no 1",
            "first_answered | 4 | 2 - - - | 1 | yes 2 1 no 1",
            "second_waits_for_an_answer | 4 | 2 - - - | 2 | no 2 1 no 2",
            "second_with_several_choices | 4 | 2 1+3 - - | 2 | yes 3 1 no 2",
            "third_answered | 4 | 2 1+3 1 - | 3 | yes 4 2 no 3",
            "last_waits_for_an_answer | 4 | 2 1+3 1 - | 4 | no 4 3 yes 4",
            "last_answered | 4 | 2 1+3 1 words | 4 | yes 4 3 yes 4",
            "back_at_second_with_later_answers | 4 | 2 1+3 1 words | 2 | yes 3 1 no 2",
            "own_words_in_place_of_a_choice | 4 | words - - - | 1 | yes 2 1 no 1",
            "own_words_beside_a_choice | 4 | 2&words - - - | 1 | yes 2 1 no 1",
            "blank_words_are_no_answer | 4 | 2 blank - - | 2 | no 2 1 no 2",
            "longest_words | 4 | longest - - - | 1 | yes 2 1 no 1",
            "words_too_long | 4 | toolong - - - | 1 | no 1 1 no 1",
            "choice_outside_the_options | 4 | 3 - - - | 1 | no 1 1 no 1",
            "several_choices_where_one_counts | 4 | 1+2 - - - | 1 | no 1 1 no 1",
            "choice_for_open_text | 4 | 2 1+3 1 1 | 4 | no 4 3 yes 4",
            "restore_stops_at_an_unanswered_question | 4 | 2 - 1 words | 4 | yes 4 3 yes 2",
            "restore_without_a_step | 4 | 2 1+3 1 - | none | yes 2 1 no 1",
            "step_before_the_first | 4 | 2 - - - | 0 | yes 2 1 no 1",
            "step_after_the_last | 4 | 2 1+3 1 words | 9 | yes 4 3 yes 4",
            "one_choice_outside_among_several | 4 | 2 1+4 - - | 2 | no 2 1 no 2",
            "yes_or_no_outside_the_two | 4 | 2 1+3 3 - | 3 | no 3 2 no 3",
            "yes_or_no_in_own_words | 4 | 2 1+3 words - | 3 | yes 4 2 no 3",
            "back_from_an_unanswered_question | 4 | 2 1+3 - - | 3 | no 3 2 no 3",
            "restore_stops_at_words_too_long | 4 | 2 toolong 1 words | 3 | yes 4 2 no 2",
            "step_below_zero | 4 | - - - - | -3 | no 1 1 no 1"
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Rule("kinds", "Every kind is kept with its options and recommendation, and reads as a numbered list", TestTags.Positive, Kinds),
                Rule("question_limits", "What cannot be asked is refused, and the limits themselves are allowed", TestTags.Negative, QuestionLimits),
                Rule("answer_limits", "Option numbers, one choice, a missing answer and free text are checked for every kind", TestTags.Negative, AnswerLimits),
                Rule("instructions", "The built-in prompt, the text of every turn and the tool lists name ask_user", TestTags.Positive, Instructions),
                Case("result_of_the_tool", "The result of ask_user says that the person sees the questions one at a time", TestTags.Positive, ToolResultAsync),
                Case("refused_result_of_the_tool", "A call of ask_user that is refused never says that the person sees questions", TestTags.Negative, ToolRefusalAsync),
                Rule("rule_in_every_turn", "The one-question rule reaches every turn once, after an edited, an earlier or a missing prompt", TestTags.Positive, RuleInEveryTurn),
                Case("asked_and_answered", "A turn asks, ends, and the answer is a readable message that starts the next turn", TestTags.Positive, AnsweredAsync),
                Case("one_open_set", "A second set is refused while one is open, and allowed after it closed", TestTags.Negative, OneOpenAsync),
                Case("outside_a_conversation", "A mission run, a consultation and a person cannot ask, and escalate is named", TestTags.Negative, OutsideAsync),
                Case("vice_president_asks_the_person", "The question of an executive with a manager goes to the person and raises no escalation", TestTags.Positive, NoManagerAsync),
                Case("who_may_answer", "Tokens, runs, other people, other tenants and other conversations answer nothing", TestTags.Negative, WhoMayAnswerAsync),
                Case("first_answer_wins", "Of many answers at once one counts, and the others are told that it is closed", TestTags.Negative, FirstAnswerAsync),
                Case("dismissed", "A dismissed set starts no turn and takes no answer", TestTags.Positive, DismissedAsync),
                Case("superseded", "A typed message closes the set, and its turn is told which questions were open", TestTags.Positive, SupersededAsync),
                Case("answer_during_a_turn", "An answer that arrives while a turn runs waits and starts the next one", TestTags.Positive, DuringTurnAsync),
                Case("answer_after_restart", "A set survives a restart, and its answer starts a turn", TestTags.Reliability, AfterRestartAsync),
                Case("stopped_while_answering", "An answer that closed the set before the Admiral stopped is delivered once at the start", TestTags.Reliability, StoppedWhileAnsweringAsync),
                Case("stopped_while_typing", "A typed message that was stored before the Admiral stopped closes the set at the start, before its turn runs once", TestTags.Reliability, StoppedWhileTypingAsync),
                Case("stopped_before_the_message", "A typed message that never arrived leaves the set open, and it can still be answered or replied to", TestTags.Reliability, StoppedBeforeMessageAsync),
                Case("close_cut_off", "A set that a stored message replied to closes before the next turn reads that message, without a restart", TestTags.Reliability, CloseCutOffAsync),
                Case("needs_you", "The open set waits in Needs You with a link to its conversation and leaves when it closes", TestTags.Positive, NeedsYouAsync),
                Case("conversation_deleted", "Deleting the conversation takes its questions along and clears what announced them", TestTags.Positive, DeletedAsync),
                Rule("steps_table_matches_typescript", "The dashboard's tests run the same table of steps", TestTags.Positive, StepsMatchTypeScript),
                Rule("steps_walk_through_four_questions", "From the first question to the last, one at a time, each waiting for its answer", TestTags.Positive, StepsWalk),
                Rule("steps_back_change_and_go_on", "Going back and changing an answer keeps the others", TestTags.Positive, StepsBackAndChange),
                Rule("steps_answers_by_number", "An answer belongs to the question it names, in any order, and two for one question do not fit", TestTags.Negative, StepsAnswersByNumber),
                Rule("steps_bad_input", "A set without questions goes nowhere, and a missing set or list of answers is refused", TestTags.Negative, StepsBadInput)
            };
            cases.AddRange(_Steps.Select(row => Rule("steps_" + row.Split(" | ")[0], "One question at a time: " + row.Split(" | ")[0].Replace('_', ' '), TestTags.Positive, () => Step(row))));
            return new TestSuiteDescriptor(SuiteId, "Questions in a conversation", cases);
        }

        private static void Step(string row)
        {
            string[] cells = row.Split(" | ");
            ConversationQuestionSet set = StepSet(Int32.Parse(cells[1]));
            List<ConversationQuestionAnswer> answers = cells[2].Split(' ').Select((cell, index) => StepAnswer(index + 1, cell)).Where(a => a != null).Select(a => a!).ToList();
            int? kept = cells[3] == "none" ? null : Int32.Parse(cells[3]);
            int step = kept ?? ConversationQuestionSteps.Start();
            AssertEqual(cells[4], String.Join(' ',
                ConversationQuestionSteps.CanGoOn(set, answers, step) ? "yes" : "no",
                ConversationQuestionSteps.Next(set, answers, step),
                ConversationQuestionSteps.Back(set, step),
                ConversationQuestionSteps.IsLast(set, step) ? "yes" : "no",
                ConversationQuestionSteps.Restore(set, answers, kept)), row);
        }

        private static ConversationQuestionSet StepSet(int questions)
        {
            return new ConversationQuestionSet
            {
                Questions = new List<ConversationQuestion>
                {
                    Choice(ConversationQuestionKindEnum.SingleChoice, "SQLite", "PostgreSQL"),
                    Choice(ConversationQuestionKindEnum.MultiChoice, "Linux", "macOS", "Windows"),
                    new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Ship today?" },
                    Open("What is it called?")
                }.Take(questions).ToList()
            };
        }

        private static void StepsWalk()
        {
            ConversationQuestionSet set = StepSet(4);
            List<ConversationQuestionAnswer> answers = new List<ConversationQuestionAnswer>();
            int step = ConversationQuestionSteps.Start();
            List<int> seen = new List<int> { step };
            foreach (string cell in new[] { "2", "1+3", "1", "words" })
            {
                AssertEqual(step, ConversationQuestionSteps.Next(set, answers, step), "waits at " + step);
                answers.Add(StepAnswer(step, cell)!);
                AssertEqual(step == 4, ConversationQuestionSteps.IsLast(set, step), "last at " + step);
                step = ConversationQuestionSteps.Next(set, answers, step);
                seen.Add(step);
            }

            AssertEqual("1 2 3 4 4", String.Join(' ', seen));
            AssertTrue(ConversationQuestionSteps.CanGoOn(set, answers, step));
            AssertEqual(4, ConversationQuestionRules.Normalize(set.Questions, answers).Count);
        }

        private static void StepsBackAndChange()
        {
            ConversationQuestionSet set = StepSet(4);
            List<ConversationQuestionAnswer> answers = new[] { "2", "1+3", "1", "words" }.Select((cell, index) => StepAnswer(index + 1, cell)!).ToList();
            int step = ConversationQuestionSteps.Back(set, 3);
            AssertEqual(2, step);
            answers[1] = Answer(2, null);
            AssertEqual(2, ConversationQuestionSteps.Next(set, answers, step));
            answers[1] = Answer(2, null, 2);
            AssertEqual(3, ConversationQuestionSteps.Next(set, answers, step));
            AssertEqual(3, ConversationQuestionSteps.Restore(set, answers, 3));
            AssertEqual("1:2: 2:2: 3:1: 4::own words", String.Join(' ', answers.Select(a => a.Question + ":" + String.Join('+', a.Choices) + ":" + a.Text)));
        }

        private static void StepsAnswersByNumber()
        {
            ConversationQuestionSet set = StepSet(4);
            List<ConversationQuestionAnswer> answers = new List<ConversationQuestionAnswer> { Answer(3, null, 1), Answer(1, null, 2) };
            AssertTrue(ConversationQuestionSteps.CanGoOn(set, answers, 1));
            AssertFalse(ConversationQuestionSteps.CanGoOn(set, answers, 2));
            AssertTrue(ConversationQuestionSteps.CanGoOn(set, answers, 3));
            AssertEqual(2, ConversationQuestionSteps.Restore(set, answers, 3));
            answers.Add(Answer(1, "again"));
            AssertFalse(ConversationQuestionSteps.CanGoOn(set, answers, 1));
            AssertEqual(1, ConversationQuestionSteps.Restore(set, answers, 3));
        }

        private static ConversationQuestionAnswer? StepAnswer(int question, string cell)
        {
            if (cell == "-") return null;
            ConversationQuestionAnswer answer = Answer(question, null);
            foreach (string part in cell.Split('&'))
            {
                if (Char.IsDigit(part[0])) answer.Choices = part.Split('+').Select(Int32.Parse).ToList();
                else answer.Text = part switch
                {
                    "words" => "own words",
                    "blank" => " \n",
                    "longest" => " " + new string('t', ConversationQuestionAnswer.MaxTextLength) + " ",
                    "toolong" => new string('t', ConversationQuestionAnswer.MaxTextLength + 1),
                    _ => throw new InvalidOperationException("Unknown answer " + part)
                };
            }

            return answer;
        }

        private static void StepsMatchTypeScript()
        {
            string source = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Dashboard", "src", "lib", "conversationQuestions.test.ts"));
            string table = source.Split("const STEPS = [")[1].Split("];")[0];
            AssertEqual(String.Join("\n", _Steps), String.Join("\n", table.Split('\'').Where((_, index) => index % 2 == 1)));
        }

        private static void StepsBadInput()
        {
            ConversationQuestionSet empty = new ConversationQuestionSet();
            List<ConversationQuestionAnswer> none = new List<ConversationQuestionAnswer>();
            AssertFalse(ConversationQuestionSteps.CanGoOn(empty, none, 1));
            AssertEqual(1, ConversationQuestionSteps.Next(empty, none, 1));
            AssertEqual(1, ConversationQuestionSteps.Back(empty, 1));
            AssertEqual(1, ConversationQuestionSteps.Restore(empty, none, 3));
            AssertContains("set", Refusal(() => ConversationQuestionSteps.CanGoOn(null!, none, 1)));
            AssertContains("set", Refusal(() => ConversationQuestionSteps.Next(null!, none, 1)));
            AssertContains("set", Refusal(() => ConversationQuestionSteps.Back(null!, 1)));
            AssertContains("set", Refusal(() => ConversationQuestionSteps.IsLast(null!, 1)));
            AssertContains("set", Refusal(() => ConversationQuestionSteps.Restore(null!, none, 1)));
            AssertContains("answers", Refusal(() => ConversationQuestionSteps.CanGoOn(empty, null!, 1)));
            AssertContains("answers", Refusal(() => ConversationQuestionSteps.Restore(empty, null!, null)));
        }

        private static void Kinds()
        {
            List<ConversationQuestion> asked = ConversationQuestionRules.Normalize(new List<ConversationQuestion?>
            {
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.SingleChoice, Header = " Data\nbase ", Question = " Which one? ", Options = Options("SQLite", "PostgreSQL"), Recommendation = 2 },
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.MultiChoice, Question = "Which targets?", Options = Options("macOS", "Linux", "Windows") },
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Ship it?", Recommendation = 1 },
                new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = "What is it called?" }
            });
            asked[0].Options[0].Detail = "One file";
            AssertEqual("Data base", asked[0].Header);
            AssertEqual("**Data base**\nQuestion 1 of 4: Which one?\n\n1. SQLite: One file\n2. PostgreSQL (recommended)\n\n"
                + "Question 2 of 4: Which targets? (choose one or more)\n\n1. macOS\n2. Linux\n3. Windows\n\n"
                + "Question 3 of 4: Ship it?\n\n1. Yes (recommended)\n2. No\n\nQuestion 4 of 4: What is it called?", ConversationQuestionText.Ask(asked));

            List<ConversationQuestionAnswer> answers = ConversationQuestionRules.Normalize(asked, new List<ConversationQuestionAnswer?>
            {
                Answer(4, "Harbor"), Answer(2, null, 3, 1, 3), Answer(1, "but not yet", 2), Answer(3, null, 2)
            });
            AssertEqual("> Which one?\n\nPostgreSQL\n\nbut not yet\n\n> Which targets?\n\n- macOS\n- Windows\n\n> Ship it?\n\nNo\n\n> What is it called?\n\nHarbor", ConversationQuestionText.Answer(asked, answers), "labels, not numbers");
        }

        private static void QuestionLimits()
        {
            RefusesList("1 to 4", null);
            RefusesList("1 to 4", new List<ConversationQuestion?>());
            RefusesList("at most 4", Enumerable.Repeat<ConversationQuestion?>(Open("Why?"), 5).ToList());
            RefusesList("empty", new List<ConversationQuestion?> { null });
            RefusesToAsk("no question text", Open("  "));
            RefusesToAsk("longer than", Open(new string('q', ConversationQuestion.MaxQuestionLength + 1)));
            RefusesToAsk("header", new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = "Why?", Header = new string('h', ConversationQuestion.MaxHeaderLength + 1) });
            RefusesToAsk("kind must be", new ConversationQuestion { Kind = (ConversationQuestionKindEnum)99, Question = "Why?" });
            foreach (ConversationQuestionKindEnum kind in new[] { ConversationQuestionKindEnum.SingleChoice, ConversationQuestionKindEnum.MultiChoice })
            {
                RefusesToAsk("needs 2 to 6 options", Choice(kind, "one"));
                RefusesToAsk("needs 2 to 6 options", Choice(kind));
                RefusesToAsk("needs 2 to 6 options", Choice(kind, "1", "2", "3", "4", "5", "6", "7"));
                RefusesToAsk("same label", Choice(kind, "Go", "go"));
                RefusesToAsk("no label", Choice(kind, "Go", " "));
                RefusesToAsk("label is longer", Choice(kind, "Go", new string('l', ConversationQuestion.MaxLabelLength + 1)));
                foreach (int recommendation in new[] { 0, -1, 3 })
                {
                    ConversationQuestion wrong = Choice(kind, "a", "b");
                    wrong.Recommendation = recommendation;
                    RefusesToAsk("1 to 2", wrong);
                }

                AssertEqual(6, ConversationQuestionRules.Normalize(new List<ConversationQuestion?> { Choice(kind, "1", "2", "3", "4", "5", "6") })[0].Options.Count);
            }

            ConversationQuestion detailed = Choice(ConversationQuestionKindEnum.SingleChoice, "a", "b");
            detailed.Options[1].Detail = new string('d', ConversationQuestion.MaxDetailLength + 1);
            RefusesToAsk("detail is longer", detailed);
            RefusesToAsk("takes no options", Choice(ConversationQuestionKindEnum.YesNo, "a", "b"));
            RefusesToAsk("takes no options", Choice(ConversationQuestionKindEnum.OpenText, "a", "b"));
            RefusesToAsk("1 to 2", new ConversationQuestion { Kind = ConversationQuestionKindEnum.YesNo, Question = "Go?", Recommendation = 3 });
            RefusesToAsk("no option to recommend", new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = "Go?", Recommendation = 1 });
            AssertEqual(4, ConversationQuestionRules.Normalize(Enumerable.Repeat<ConversationQuestion?>(Open(new string('q', ConversationQuestion.MaxQuestionLength)), 4).ToList()).Count, "the limits themselves");
        }

        private static void AnswerLimits()
        {
            foreach (ConversationQuestionKindEnum kind in Enum.GetValues<ConversationQuestionKindEnum>())
            {
                bool choices = kind != ConversationQuestionKindEnum.OpenText;
                ConversationQuestion question = kind == ConversationQuestionKindEnum.SingleChoice || kind == ConversationQuestionKindEnum.MultiChoice ? Choice(kind, "a", "b") : new ConversationQuestion { Kind = kind, Question = "Go?" };
                RefusesAnswer("no answer", question);
                RefusesAnswer("needs a choice or text", question, Answer(1, " "));
                RefusesAnswer("names its question", question, Answer(0, "x"));
                RefusesAnswer("names its question", question, Answer(2, "x"));
                RefusesAnswer("answered twice", question, Answer(1, "x"), Answer(1, "y"));
                RefusesAnswer("longer than", question, Answer(1, new string('t', ConversationQuestionAnswer.MaxTextLength + 1)));
                RefusesAnswer(choices ? "1 to 2" : "has no options", question, Answer(1, null, 3));
                RefusesAnswer(choices ? "1 to 2" : "has no options", question, Answer(1, "x", 0));
                AssertEqual("other", Accepts(question, Answer(1, " other ")).Text, kind + " takes free text alone");
                if (choices) AssertEqual(2, Accepts(question, Answer(1, null, 2)).Choices.Single());
                if (kind == ConversationQuestionKindEnum.MultiChoice) AssertEqual("1,2", String.Join(",", Accepts(question, Answer(1, null, 2, 1)).Choices));
                else if (choices) RefusesAnswer("takes one choice", question, Answer(1, null, 1, 2));
            }
        }

        private static void Instructions()
        {
            foreach (string text in new[] { PromptTemplateService.ExecutiveSystemDefault, ExecutiveTurnBuilder.ConversationInstructions })
            {
                AssertContains("ask_user", text);
                AssertContains("do not write the options as text", text);

                int without = text.IndexOf("Without ask_user", StringComparison.Ordinal);
                AssertTrue(without > 0, "both kinds of session are told");
                string withTool = text.Substring(0, without);
                AssertContains("Put all the questions you need into one call: the person sees them one at a time.", withTool, "with the tool");
                AssertContains("then end your turn", withTool, "with the tool");
                AssertFalse(withTool.Contains("numbered list", StringComparison.Ordinal), "a card needs no list");
                string withoutTool = text.Substring(without).Split('\n')[0];
                AssertContains("ask one question as text, with its options as a numbered list, then end your turn. Ask the next one after the answer.", withoutTool, "without the tool");
            }

            AssertFalse(PromptTemplateService.ExecutiveSystemDefault.Contains("Then ask one short question", StringComparison.Ordinal), "the old wording is gone");
        }

        private static async Task ToolResultAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            object result = await CallToolAsync(h, owner, thread.Id, "{\"questions\":[{\"question\":\"Ship today?\",\"kind\":\"YesNo\"},{\"question\":\"What is it called?\",\"kind\":\"OpenText\"}]}").ConfigureAwait(false);

            AssertTrue(result is AskUserResult, JsonHelper.Serialize(result));
            AskUserResult asked = (AskUserResult)result;
            AssertEqual(2, (await h.Threads.Questions.ReadOpenAsync(thread).ConfigureAwait(false))!.Questions.Count, "one call asks both");
            AssertContains("The person sees your questions one at a time", asked.Next);
            AssertContains("End your turn now", asked.Next);
        }

        private static async Task ToolRefusalAsync(AskTestHarness h)
        {
            const string one = "{\"questions\":[{\"question\":\"Ship today?\",\"kind\":\"YesNo\"}]}";
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            string five = "{\"questions\":[" + String.Join(",", Enumerable.Repeat("{\"question\":\"Ship today?\",\"kind\":\"YesNo\"}", ConversationQuestionSet.MaxQuestions + 1)) + "]}";
            foreach (string arguments in new[] { "{}", "{\"questions\":null}", "{\"questions\":[]}", "{\"questions\":[{\"question\":\" \",\"kind\":\"YesNo\"}]}", "{\"questions\":[{\"question\":\"Ship today?\",\"kind\":\"Maybe\"}]}", five })
                AssertRefusedResult(await CallToolAsync(h, owner, thread.Id, arguments).ConfigureAwait(false), arguments);
            AssertRefusedResult(await CallToolAsync(h, owner, null, one).ConfigureAwait(false), "outside a conversation");
            AssertEqual(0, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count, "nothing was stored");

            // The same call is accepted once, so the refusals above are about their own input.
            AssertTrue(await CallToolAsync(h, owner, thread.Id, one).ConfigureAwait(false) is AskUserResult, "a valid call is accepted");
            AssertRefusedResult(await CallToolAsync(h, owner, thread.Id, one).ConfigureAwait(false), "a second set while one is open");
            AssertEqual(1, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count(m => m.Kind == ConversationMessageKindEnum.Question), "no second card");
        }

        private static void RuleInEveryTurn()
        {
            const string rule = "Without ask_user, ask one question as text, with its options as a numbered list, then end your turn. Ask the next one after the answer.";
            const string oneCall = "Put all the questions you need into one call: the person sees them one at a time. Without ask_user,";
            string earlier = PromptTemplateService.ExecutiveSystemBeforeOneQuestion;
            List<ConversationMessage> history = new List<ConversationMessage> { new ConversationMessage { Role = ConversationMessageRoleEnum.User, ContentText = "Set up the database" } };
            foreach (string? template in new[] { null, "", " \n", "You are our own executive.", earlier + "- Operator note\n", PromptTemplateService.ExecutiveSystemDefault })
            {
                string prompt = ExecutiveTurnBuilder.BuildPrompt(new Conversation(), new Captain("one"), history, null, template);
                string label = "template: " + (template == null ? "null" : template.Length + " characters");
                AssertEqual(2, prompt.Split(rule).Length, label + ", the rule is there once");
                AssertContains(oneCall, prompt, label);
                int at = prompt.IndexOf(rule, StringComparison.Ordinal);
                AssertTrue(at < prompt.IndexOf("Set up the database", StringComparison.Ordinal), label + ", before the conversation");
                // An edited copy of the earlier default still has the short wording, so the rule has to come after it.
                int stale = prompt.IndexOf("Without ask_user in this session, write a numbered list.", StringComparison.Ordinal);
                AssertEqual(template != null && template.StartsWith(earlier, StringComparison.Ordinal), stale >= 0, label + ", the earlier wording");
                AssertTrue(stale < at, label + ", the rule has the last word");
            }
        }

        private static void AssertRefusedResult(object result, string label)
        {
            AssertFalse(result is AskUserResult, label);
            string text = JsonHelper.Serialize(result);
            AssertContains("error", text.ToLowerInvariant(), label);
            AssertFalse(text.Contains("one at a time", StringComparison.Ordinal), label + ": " + text);
            AssertFalse(text.Contains("The person sees", StringComparison.Ordinal), label + ": " + text);
        }

        private static async Task<object> CallToolAsync(AskTestHarness h, AuthContext owner, string? conversationId, string json)
        {
            McpQuestionTools.Register((name, description, schema, handler) => h.Gated[name] = handler, h.Threads.Questions);
            Dictionary<string, string> claims = new Dictionary<string, string>
            {
                ["tenantId"] = owner.TenantId!, ["userId"] = owner.UserId!, ["isAdmin"] = "false", ["isTenantAdmin"] = "false"
            };
            if (conversationId != null)
            {
                claims["conversationId"] = conversationId;
                claims["turnId"] = "trn_x";
            }

            using JsonDocument arguments = JsonDocument.Parse(json);
            using (RpcCallContext.Push(new RpcCallContext(owner.UserId, claims)))
                return await h.Gated[McpQuestionTools.AskTool](arguments.RootElement.Clone()).ConfigureAwait(false);
        }

        private static async Task AnsweredAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            TaskCompletionSource<bool> gate = Hold(h);
            await SendAsync(h, owner, thread, "Set up the database").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            ConversationQuestionSet set = await h.Threads.Questions.AskAsync(Run(thread, h.Turns.ActiveTurnId(thread.Id)), Database()).ConfigureAwait(false);
            AssertTrue(set.Id.StartsWith(Constants.ConversationQuestionSetIdPrefix, StringComparison.Ordinal));
            AssertEqual(1, h.EventsFor(owner.UserId!, ConversationQuestionService.AskedEvent).Count, "clients are told");
            await ReleaseAsync(h, gate, thread).ConfigureAwait(false);
            AssertEqual(1, h.Runner.Calls.Count, "nothing waits for the answer");

            ConversationDetail detail = (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!;
            AssertEqual(set.Id, detail.OpenQuestions!.Id);
            ConversationMessage card = (await MessagesAsync(h, thread).ConfigureAwait(false)).Single(m => m.Kind == ConversationMessageKindEnum.Question);
            AssertEqual(set.Id, card.QuestionSet!.Id);
            AssertEqual(ConversationQuestionStateEnum.Open, card.QuestionSet.State);
            AssertEqual("PostgreSQL", card.QuestionSet.Questions[0].Options[1].Label);
            AssertContains("2. PostgreSQL (recommended)", card.ContentText, "what an older client shows");

            ConversationQuestionAnswerResponse answered = await Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, "with backups", 2))).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Answered, answered.QuestionSet.State);
            AssertNotNull(answered.TurnId, "it starts the turn");
            await UntilCallsAsync(h, 2).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertContains("> Which database?\n\nPostgreSQL\n\nwith backups", h.Runner.Calls[1].Prompt, "the turn reads the answer");
            List<ConversationMessage> messages = await MessagesAsync(h, thread).ConfigureAwait(false);
            ConversationMessage said = messages.Single(m => m.Id == answered.MessageId);
            AssertEqual(ConversationMessageRoleEnum.User, said.Role, "the person's words");
            AssertEqual("> Which database?\n\nPostgreSQL\n\nwith backups", said.ContentText);
            ConversationQuestionSet closed = messages.Single(m => m.Kind == ConversationMessageKindEnum.Question).QuestionSet!;
            AssertEqual(ConversationQuestionStateEnum.Answered, closed.State);
            AssertEqual(owner.UserId, closed.ClosedByUserId);
            AssertEqual(2, closed.Answers.Single().Choices.Single());
            AssertEqual(said.Id, closed.AnswerMessageId);
            AssertEqual(1, h.EventsFor(owner.UserId!, ConversationQuestionService.ClosedEvent).Count);
            AssertNull((await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!.OpenQuestions);
        }

        private static async Task OneOpenAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            Conversation other = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet first = await AskAsync(h, thread).ConfigureAwait(false);
            ConversationQuestionRefusedException refused = await CaughtAsync<ConversationQuestionRefusedException>(() => AskAsync(h, thread)).ConfigureAwait(false);
            AssertEqual(ConversationQuestionRefusedException.OpenCode, refused.Code);
            AssertContains(first.Id, refused.Message);
            AssertEqual(1, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count(m => m.Kind == ConversationMessageKindEnum.Question), "no second card");
            await AskAsync(h, other).ConfigureAwait(false);
            await Answers(h).DismissAsync(owner, thread.Id, first.Id).ConfigureAwait(false);
            AssertFalse(first.Id == (await AskAsync(h, thread).ConfigureAwait(false)).Id);
        }

        private static async Task OutsideAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            AuthContext mission = AskTestHarness.User(owner.UserId!);
            mission.MissionId = "msn_x";
            AuthContext reporting = Run(thread, "trn_x");
            reporting.MissionId = "msn_x";
            AuthContext consulted = AskTestHarness.User(owner.UserId!);
            consulted.TurnId = "trn_x";
            AuthContext foreign = Run(thread, "trn_x");
            foreign.TenantId = "ten_other";
            foreach (AuthContext caller in new[] { mission, reporting, consulted, foreign, owner, AskTestHarness.User(owner.UserId!) })
            {
                ConversationQuestionRefusedException refused = await CaughtAsync<ConversationQuestionRefusedException>(() => h.Threads.Questions.AskAsync(caller, Database())).ConfigureAwait(false);
                AssertEqual(ConversationQuestionRefusedException.NoConversationCode, refused.Code);
                AssertContains("escalate", refused.Message);
            }

            AssertEqual(0, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count, "nothing was stored");
        }

        private static async Task NoManagerAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Employee chief = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
            Employee vp = await h.Db.Driver.Employees.CreateAsync(new Employee("Vice", "executive.system") { TenantId = Constants.DefaultTenantId, OwnerUserId = owner.UserId, HasOffice = true, ParentEmployeeId = chief.Id }).ConfigureAwait(false);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            AuthContext run = Run(thread, "trn_x");
            run.EmployeeId = vp.Id;
            ConversationQuestionSet set = await h.Threads.Questions.AskAsync(run, Database()).ConfigureAwait(false);
            AssertEqual(vp.Id, set.EmployeeId);
            AssertEqual(owner.UserId, set.UserId, "the person of the conversation");
            AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false), "no turn of a manager");
            AssertEqual(0, (await h.Db.Driver.Escalations.EnumerateOpenAsync(100).ConfigureAwait(false)).Count, "nothing went up");
        }

        private static async Task WhoMayAnswerAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            Conversation elsewhere = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            QuestionAnswerService answers = Answers(h);
            foreach (CredentialKindEnum? kind in new CredentialKindEnum?[] { null, CredentialKindEnum.Personal, CredentialKindEnum.Harness, CredentialKindEnum.Harbor })
            {
                AuthContext token = AskTestHarness.User(owner.UserId!);
                token.CredentialKind = kind;
                await AssertThrowsAsync<PersonOnlyException>(() => answers.AnswerAsync(token, thread.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);
                await AssertThrowsAsync<PersonOnlyException>(() => answers.DismissAsync(token, thread.Id, set.Id)).ConfigureAwait(false);
            }

            AuthContext run = Run(thread, "trn_x");
            run.CredentialKind = CredentialKindEnum.Session;
            await AssertThrowsAsync<PersonOnlyException>(() => answers.AnswerAsync(run, thread.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);

            AuthContext colleague = await h.CreatePersonAsync("colleague").ConfigureAwait(false);
            colleague.CredentialKind = CredentialKindEnum.Session;
            AuthContext foreigner = AuthContext.Authenticated("ten_other", owner.UserId!, false, true, "Test");
            foreigner.CredentialKind = CredentialKindEnum.Session;
            foreach (AuthContext stranger in new[] { colleague, foreigner })
            {
                await AssertThrowsAsync<KeyNotFoundException>(() => answers.AnswerAsync(stranger, thread.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);
                await AssertThrowsAsync<KeyNotFoundException>(() => answers.DismissAsync(stranger, thread.Id, set.Id)).ConfigureAwait(false);
                AssertEqual(0, (await ConversationQuestionService.WaitingForAsync(h.Db.Driver, stranger, 100).ConfigureAwait(false)).Count, "not in their Needs You");
            }

            await AssertThrowsAsync<KeyNotFoundException>(() => answers.AnswerAsync(owner, elsewhere.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => answers.AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 7)))).ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => answers.AnswerAsync(owner, thread.Id, set.Id, null)).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State, "it still waits");
            AssertEqual(0, h.Runner.Calls.Count);
        }

        private static async Task FirstAnswerAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            QuestionAnswerService answers = Answers(h);
            Task<bool>[] all = Enumerable.Range(0, 6).Select(i => Task.Run(async () =>
            {
                try
                {
                    await answers.AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, "answer " + i))).ConfigureAwait(false);
                    return true;
                }
                catch (ConversationQuestionRefusedException ex)
                {
                    AssertEqual(ConversationQuestionRefusedException.ClosedCode, ex.Code);
                    return false;
                }
            })).ToArray();
            AssertEqual(1, (await Task.WhenAll(all).ConfigureAwait(false)).Count(won => won), "one counts");
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertEqual(1, h.Runner.Calls.Count);
            AssertEqual(1, (await MessagesAsync(h, thread).ConfigureAwait(false)).Count(m => m.Role == ConversationMessageRoleEnum.User));
            await AssertThrowsAsync<ConversationQuestionRefusedException>(() => answers.DismissAsync(owner, thread.Id, set.Id)).ConfigureAwait(false);
        }

        private static async Task DismissedAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Dismissed, (await Answers(h).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false)).State);
            ConversationQuestionRefusedException late = await CaughtAsync<ConversationQuestionRefusedException>(() => Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);
            AssertContains("dismissed", late.Message);
            AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false));
            AssertEqual(0, h.Runner.Calls.Count, "no turn");
            AssertEqual(1, h.EventsFor(owner.UserId!, ConversationQuestionService.ClosedEvent).Count);
        }

        private static async Task SupersededAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            await SendAsync(h, owner, thread, "the second one please").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Superseded, (await StoredAsync(h, set).ConfigureAwait(false)).State);
            AssertContains("the second one please", h.Runner.Calls[0].Prompt);
            AssertContains("Your questions (" + set.Id + ") were open", h.Runner.Calls[0].Prompt, "which questions the words may answer");
            await AssertThrowsAsync<ConversationQuestionRefusedException>(() => Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 1)))).ConfigureAwait(false);
            await SendAsync(h, owner, thread, "and now something else").ConfigureAwait(false);
            await UntilCallsAsync(h, 2).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertFalse(h.Runner.Calls[1].Prompt.Contains("were open when the person wrote", StringComparison.Ordinal), "said once");
        }

        private static async Task DuringTurnAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            TaskCompletionSource<bool> gate = Hold(h);
            await SendAsync(h, owner, thread, "begin").ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            ConversationQuestionSet set = await h.Threads.Questions.AskAsync(Run(thread, h.Turns.ActiveTurnId(thread.Id)), Database()).ConfigureAwait(false);
            ConversationQuestionAnswerResponse answered = await Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 1))).ConfigureAwait(false);
            AssertNull(answered.TurnId, "a turn runs");
            AssertEqual(1, answered.QueuePosition);
            AssertEqual(1, h.Runner.Calls.Count);
            await ReleaseAsync(h, gate, null).ConfigureAwait(false);
            await UntilCallsAsync(h, 2).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            AssertContains("> Which database?\n\nSQLite", h.Runner.Calls[1].Prompt);
        }

        private static async Task AfterRestartAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            ConversationService threads = new ConversationService(h.Db.Driver, h.Settings, h.Logging);
            AskTurnCoordinator turns = Restarted(h, threads);
            await turns.ResumeAsync().ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State, "it still waits");
            AssertEqual(0, h.Runner.Calls.Count);
            await new QuestionAnswerService(h.Db.Driver, threads, turns).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 2))).ConfigureAwait(false);
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(turns.ActiveTurnId(thread.Id) == null), 30000).ConfigureAwait(false));
            AssertContains("> Which database?\n\nPostgreSQL", h.Runner.Calls[0].Prompt);
        }

        private static async Task StoppedWhileAnsweringAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            // As far as an answer got when the process ended right after the set closed: no message and no item in the queue.
            set.Answers = new List<ConversationQuestionAnswer> { Answer(1, null, 2) };
            AssertTrue(await h.Threads.Questions.CloseAsync(thread, set, ConversationQuestionStateEnum.Answered, owner.UserId, new ConversationMessage().Id).ConfigureAwait(false));
            AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false));

            for (int start = 0; start < 2; start++)
            {
                AskTurnCoordinator turns = Restarted(h, new ConversationService(h.Db.Driver, h.Settings, h.Logging));
                await turns.ResumeAsync().ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false));
            }

            AssertEqual(1, h.Runner.Calls.Count, "delivered once");
            AssertContains("> Which database?\n\nPostgreSQL", h.Runner.Calls[0].Prompt);
            ConversationMessage said = (await MessagesAsync(h, thread).ConfigureAwait(false)).Single(m => m.Role == ConversationMessageRoleEnum.User);
            AssertEqual(set.AnswerMessageId, said.Id);
        }

        private static async Task StoppedWhileTypingAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            string[] kind = new[] { InboxItemKinds.Question };
            InboxService inbox = new InboxService(h.Db.Driver, h.Logging, h.Settings);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            Conversation other = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            ConversationQuestionSet untouched = await AskAsync(h, other).ConfigureAwait(false);
            AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxMessageStored, () => SendAsync(h, owner, thread, "No, wait for tomorrow.")).ConfigureAwait(false));
            ConversationQuestionSet left = await StoredAsync(h, set).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Open, left.State, "as far as it got");
            AssertNull(left.AnswerMessageId, "an open set shows no answer");
            AssertNull(left.ClosedByUserId);
            AssertEqual(2L, await inbox.CountAsync(owner, kind).ConfigureAwait(false));

            List<string> closed = new List<string>();
            ConversationQuestionStateEnum? whenRun = null;
            h.Runner.BeforeGate = options => whenRun = StoredAsync(h, set).GetAwaiter().GetResult().State;
            for (int start = 0; start < 2; start++)
            {
                ConversationService threads = new ConversationService(h.Db.Driver, h.Settings, h.Logging);
                threads.Questions.OnClosed = gone => closed.Add(gone.Id + " " + gone.State);
                AskTurnCoordinator turns = Restarted(h, threads);
                await turns.RecoverAsync().ConfigureAwait(false);
                await turns.ResumeAsync().ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false));
            }

            AssertEqual(1, h.Runner.Calls.Count, "the reply runs once");
            AssertContains("No, wait for tomorrow.", h.Runner.Calls[0].Prompt);
            AssertContains("Your questions (" + set.Id + ") were open", h.Runner.Calls[0].Prompt);
            AssertEqual(ConversationQuestionStateEnum.Superseded, whenRun, "closed before the reply is read");
            AssertEqual(set.Id + " Superseded", String.Join(",", closed), "told once, for this set only");
            ConversationQuestionSet stored = await StoredAsync(h, set).ConfigureAwait(false);
            ConversationMessage said = (await MessagesAsync(h, thread).ConfigureAwait(false)).Single(m => m.Role == ConversationMessageRoleEnum.User);
            AssertEqual(said.Id, stored.AnswerMessageId);
            AssertEqual(owner.UserId, stored.ClosedByUserId);
            AssertNotNull(stored.ClosedUtc);
            AssertEqual(untouched.Id, (await inbox.EnumerateAsync(owner, new EnumerationQuery { MaxResults = 100 }, kind).ConfigureAwait(false)).Objects.Single().Id, "only the other conversation still waits");
            AssertEqual(ConversationQuestionStateEnum.Open, (await AskAsync(h, thread).ConfigureAwait(false)).State, "the next questions can be asked");
        }

        private static async Task StoppedBeforeMessageAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            foreach (bool type in new[] { false, true })
            {
                Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
                ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
                int calls = h.Runner.Calls.Count;
                AssertEqual(CrashRunOutcomeEnum.Crashed, await CrashRun.RunAsync(CrashPointNames.InboxItemFiled, () => SendAsync(h, owner, thread, "lost words")).ConfigureAwait(false));
                ConversationService threads = new ConversationService(h.Db.Driver, h.Settings, h.Logging);
                AskTurnCoordinator turns = Restarted(h, threads);
                await turns.ResumeAsync().ConfigureAwait(false);
                AssertEqual(ConversationQuestionStateEnum.Open, (await StoredAsync(h, set).ConfigureAwait(false)).State, "nobody replied");
                AssertEqual(0, await h.PendingAsync(thread.Id).ConfigureAwait(false), "the item without a message is dropped");
                AssertEqual(calls, h.Runner.Calls.Count, "no turn");

                if (type) AssertEqual(202, (await turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "said again" }).ConfigureAwait(false)).StatusCode);
                else await new QuestionAnswerService(h.Db.Driver, threads, turns).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 1))).ConfigureAwait(false);
                await UntilCallsAsync(h, calls + 1).ConfigureAwait(false);
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(turns.ActiveTurnId(thread.Id) == null), 30000).ConfigureAwait(false));
                ConversationQuestionSet stored = await StoredAsync(h, set).ConfigureAwait(false);
                AssertEqual(type ? ConversationQuestionStateEnum.Superseded : ConversationQuestionStateEnum.Answered, stored.State);
                AssertEqual((await MessagesAsync(h, thread).ConfigureAwait(false)).Single(m => m.Role == ConversationMessageRoleEnum.User).Id, stored.AnswerMessageId, "the message that did arrive");
                AssertFalse(h.Runner.Calls[calls].Prompt.Contains("lost words", StringComparison.Ordinal));
            }
        }

        private static async Task CloseCutOffAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            // As far as a typed message got when closing the set failed: recorded, stored and queued.
            ConversationMessage reply = new ConversationMessage { UserId = owner.UserId, Role = ConversationMessageRoleEnum.User, ContentText = "neither" };
            await h.Db.Driver.ConversationQuestions.SetReplyAsync(set.Id, reply.Id, owner.UserId).ConfigureAwait(false);
            await h.Turns.Queue.FileMessageAsync(thread, reply, false, default, ConversationQuestionText.SupersededNote(set)).ConfigureAwait(false);
            AssertTrue(await h.Turns.StartNextAsync(thread.Id).ConfigureAwait(false));
            await UntilCallsAsync(h, 1).ConfigureAwait(false);
            await UntilIdleAsync(h, thread).ConfigureAwait(false);
            ConversationQuestionSet stored = await StoredAsync(h, set).ConfigureAwait(false);
            AssertEqual(ConversationQuestionStateEnum.Superseded, stored.State);
            AssertEqual(reply.Id, stored.AnswerMessageId);
            AssertEqual(1, h.EventsFor(owner.UserId!, ConversationQuestionService.ClosedEvent).Count);
        }

        private static async Task NeedsYouAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            InboxService inbox = new InboxService(h.Db.Driver, h.Logging, h.Settings);
            string[] kind = new[] { InboxItemKinds.Question };
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            foreach (bool answer in new[] { true, false })
            {
                ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
                InboxItem item = (await inbox.EnumerateAsync(owner, new EnumerationQuery { MaxResults = 100 }, kind).ConfigureAwait(false)).Objects.Single();
                AssertEqual(set.Id, item.Id);
                AssertEqual("/conversations/" + thread.Id, item.Href);
                AssertEqual("Which database?", item.QuestionSet!.Questions[0].Question);
                AssertEqual(InboxTierEnum.Decision, InboxKindCatalog.Find(InboxItemKinds.Question)!.Tier);
                AssertEqual(1L, await inbox.CountAsync(owner, kind).ConfigureAwait(false));
                if (answer) await Answers(h).AnswerAsync(owner, thread.Id, set.Id, Request(Answer(1, null, 1))).ConfigureAwait(false);
                else await Answers(h).DismissAsync(owner, thread.Id, set.Id).ConfigureAwait(false);
                AssertEqual(0L, await inbox.CountAsync(owner, kind).ConfigureAwait(false), "gone when it closes");
            }

            await UntilIdleAsync(h, thread).ConfigureAwait(false);
        }

        private static async Task DeletedAsync(AskTestHarness h)
        {
            AuthContext owner = Person(Constants.DefaultUserId);
            Conversation thread = await ThreadAsync(h, owner).ConfigureAwait(false);
            ConversationQuestionSet set = await AskAsync(h, thread).ConfigureAwait(false);
            List<string> closed = new List<string>();
            h.Threads.Questions.OnClosed = gone => closed.Add(gone.Id);
            await h.Threads.DeleteConversationAsync(owner, thread.Id).ConfigureAwait(false);
            AssertNull(await h.Db.Driver.ConversationQuestions.ReadAsync(Constants.DefaultTenantId, set.Id).ConfigureAwait(false));
            AssertEqual(set.Id, String.Join(",", closed), "the notification is taken back");
        }

        private static ConversationQuestion Open(string question)
        {
            return new ConversationQuestion { Kind = ConversationQuestionKindEnum.OpenText, Question = question };
        }

        private static ConversationQuestion Choice(ConversationQuestionKindEnum kind, params string[] labels)
        {
            return new ConversationQuestion { Kind = kind, Question = "Which?", Options = Options(labels) };
        }

        private static List<ConversationQuestionOption> Options(params string[] labels)
        {
            return labels.Select(label => new ConversationQuestionOption { Label = label }).ToList();
        }

        private static List<ConversationQuestion?> Database()
        {
            return new List<ConversationQuestion?> { new ConversationQuestion { Kind = ConversationQuestionKindEnum.SingleChoice, Question = "Which database?", Options = Options("SQLite", "PostgreSQL"), Recommendation = 2 } };
        }

        private static ConversationQuestionAnswer Answer(int question, string? text, params int[] choices)
        {
            return new ConversationQuestionAnswer { Question = question, Text = text, Choices = choices.ToList() };
        }

        private static ConversationQuestionAnswerRequest Request(params ConversationQuestionAnswer[] answers)
        {
            return new ConversationQuestionAnswerRequest { Answers = answers.ToList() };
        }

        private static void RefusesToAsk(string because, ConversationQuestion question)
        {
            RefusesList(because, new List<ConversationQuestion?> { question });
        }

        private static void RefusesList(string because, List<ConversationQuestion?>? questions)
        {
            AssertContains(because, Refusal(() => ConversationQuestionRules.Normalize(questions)));
        }

        private static void RefusesAnswer(string because, ConversationQuestion question, params ConversationQuestionAnswer?[] answers)
        {
            AssertContains(because, Refusal(() => ConversationQuestionRules.Normalize(new List<ConversationQuestion> { question }, answers)), question.Kind.ToString());
        }

        private static string Refusal(Action act)
        {
            try
            {
                act();
            }
            catch (ArgumentException ex)
            {
                return ex.Message;
            }

            throw new InvalidOperationException("Nothing was refused.");
        }

        private static async Task<TException> CaughtAsync<TException>(Func<Task> act) where TException : Exception
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (TException ex)
            {
                return ex;
            }

            throw new InvalidOperationException("Nothing was refused.");
        }

        private static ConversationQuestionAnswer Accepts(ConversationQuestion question, ConversationQuestionAnswer answer)
        {
            return ConversationQuestionRules.Normalize(new List<ConversationQuestion> { question }, new List<ConversationQuestionAnswer?> { answer }).Single();
        }

        private static AuthContext Person(string userId)
        {
            AuthContext person = AskTestHarness.User(userId);
            person.CredentialKind = CredentialKindEnum.Session;
            return person;
        }

        private static AuthContext Run(Conversation thread, string? turnId)
        {
            AuthContext run = AskTestHarness.User(thread.UserId!);
            run.ConversationId = thread.Id;
            run.TurnId = turnId;
            return run;
        }

        private static Task<ConversationQuestionSet> AskAsync(AskTestHarness h, Conversation thread)
        {
            return h.Threads.Questions.AskAsync(Run(thread, "trn_x"), Database());
        }

        private static QuestionAnswerService Answers(AskTestHarness h)
        {
            return new QuestionAnswerService(h.Db.Driver, h.Threads, h.Turns);
        }

        private static AskTurnCoordinator Restarted(AskTestHarness h, ConversationService threads)
        {
            return new AskTurnCoordinator(h.Db.Driver, threads, h.Runner, new StubTurnDispatcher(h.Db.Driver), new RunTokenService(h.Db.Driver, h.Logging), null, h.Settings, h.Logging);
        }

        private static async Task<ConversationQuestionSet> StoredAsync(AskTestHarness h, ConversationQuestionSet set)
        {
            return (await h.Db.Driver.ConversationQuestions.ReadAsync(set.TenantId, set.Id).ConfigureAwait(false))!;
        }

        private static async Task<List<ConversationMessage>> MessagesAsync(AskTestHarness h, Conversation thread)
        {
            return (await h.Threads.EnumerateMessagesAsync(Person(thread.UserId!), thread.Id, null).ConfigureAwait(false))!.Messages;
        }

        private static async Task<Conversation> ThreadAsync(AskTestHarness h, AuthContext owner)
        {
            Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("ask-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            return await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
        }

        private static async Task SendAsync(AskTestHarness h, AuthContext who, Conversation thread, string text)
        {
            AskTurnStart start = await h.Turns.SendMessageAsync(who, thread.Id, new ConversationMessageSendRequest { Content = text }).ConfigureAwait(false);
            AssertEqual(202, start.StatusCode, start.Message ?? text);
        }

        private static TaskCompletionSource<bool> Hold(AskTestHarness h)
        {
            TaskCompletionSource<bool> gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            h.Runner.Gate = gate;
            return gate;
        }

        private static async Task ReleaseAsync(AskTestHarness h, TaskCompletionSource<bool> gate, Conversation? untilIdle)
        {
            h.Runner.Gate = null;
            gate.SetResult(true);
            if (untilIdle != null) await UntilIdleAsync(h, untilIdle).ConfigureAwait(false);
        }

        private static async Task UntilCallsAsync(AskTestHarness h, int count)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count >= count), 30000).ConfigureAwait(false), "call " + count);
        }

        private static async Task UntilIdleAsync(AskTestHarness h, Conversation thread)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => h.Turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false), "the conversation is idle");
        }

        private static TestCaseDescriptor Rule(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<AskTestHarness, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                await body(h).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
