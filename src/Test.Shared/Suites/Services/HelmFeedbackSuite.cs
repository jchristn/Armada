namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The CLI's lists of findings, disputes, escalations, consults, messages, guard trips and budgets fit 80 columns, and an
    /// ID is never broken over two lines, so that it can be copied into the next command (AG-7.32).
    /// </summary>
    public sealed class HelmFeedbackSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmFeedback";
        private const string Tail = "_0123456789abcdefghijklmnop";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (string[] list in new[]
            {
                new[] { "findings", "fnd" + Tail, "Blocks the work.", "finding", "list" }, new[] { "disputes", "fnd" + Tail, "Reviewer against Builder", "dispute", "list" }, new[] { "escalations", "esc" + Tail, "Waits for a person", "escalation", "list" },
                new[] { "consults", "cns" + Tail, "Builder asked Reviewer", "consult", "list" }, new[] { "messages", "mth" + Tail, "Last message 2026-12-01", "message", "thread" }, new[] { "trips", "lin" + Tail, "200 of 200", "guard", "events" },
                new[] { "budgets", "bdg" + Tail, "Subtree Lead", "budget", "list" }
            })
            {
                cases.Add(Case("list_" + list[0], "armada " + list[3] + " " + list[4] + " fits 80 columns and keeps the ID whole", async () =>
                {
                    using RecordingAdmiralStub stub = Stub();
                    string text = await RunAsync(stub, list[3], list[4]).ConfigureAwait(false);
                    AssertContains(list[1], text, "the ID in one piece");
                    AssertContains(list[2], Flat(text), "who and what, in names");
                }));
            }

            cases.Add(Case("list_voyages", "armada voyage list fits 80 columns and keeps the ID whole", async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                stub.Replies["GET /api/v1/voyages"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EnumerationResult<Voyage> { Objects = new List<Voyage> { new Voyage("Add partial refunds to the payments API and say why each one was refused") { Id = "vyg" + Tail, Status = VoyageStatusEnum.InProgress } }, TotalRecords = 1 }));
                string text = await RunAsync(stub, "voyage", "list").ConfigureAwait(false);
                AssertContains("vyg" + Tail, text, "the ID in one piece");
                AssertContains("Add partial refunds", Flat(text), "the title");
            }));
            cases.Add(Case("order_words_weekday", "a weekly order on any weekday reads in words, as on the dashboard", () =>
            {
                AssertEqual("Every Friday at 15:00 (UTC)", StandingOrderScheduleWords.Cron("0 15 * * 5", null));
                AssertEqual("Every Sunday at 09:30 (Europe/Berlin)", StandingOrderScheduleWords.Cron("30 9 * * 0", "Europe/Berlin"));
                AssertEqual("Every Sunday at 09:30 (UTC)", StandingOrderScheduleWords.Cron("30 9 * * 7", ""));
                AssertEqual("Every Monday at 06:00 (UTC)", StandingOrderScheduleWords.Cron("0 6 * * 1", null));
                AssertEqual("Cron 0 15 * * 1,5 (UTC)", StandingOrderScheduleWords.Cron("0 15 * * 1,5", null));
                return Task.CompletedTask;
            }));
            cases.Add(Case("order_words", "armada order list and wake list use the dashboard's words for what a wake found and when an order wakes", async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                StandingOrder order = new StandingOrder { Id = "sor" + Tail, EmployeeId = "emp_lead", EmployeeName = "Lead", State = StandingOrderStateEnum.Active, LastOutcome = WakeOutcomeEnum.Quiet, NextDueUtc = DateTime.UtcNow.AddDays(2) };
                order.Definition.Title = "Weekly dependency check";
                order.Definition.Schedule = StandingOrderScheduleEnum.Cron;
                order.Definition.CronExpression = "0 6 * * 1";
                Reply(stub, "standing-orders", order);
                Reply(stub, "wakes", new Wake { Id = "wak" + Tail, StandingOrderId = order.Id, EmployeeId = "emp_lead", Source = WakeSourceEnum.Schedule, State = WakeStateEnum.Ended, Outcome = WakeOutcomeEnum.Quiet, DueUtc = DateTime.UtcNow });
                string orders = Flat(await RunAsync(stub, "order", "list").ConfigureAwait(false));
                AssertContains("Every Monday at 06:00 (UTC)", orders, "the schedule in words");
                // At 80 columns "Nothing found" wraps between its words, in its own column.
                AssertTrue(System.Text.RegularExpressions.Regex.IsMatch(orders, @"\bNothing\b.*\bfound\b"), "what the last wake found: " + orders);
                AssertContains("Next wake", orders, "the column");
                AssertFalse(orders.Contains("Quiet", StringComparison.Ordinal), "not the code: " + orders);
                string wakes = Flat(await RunAsync(stub, "wake", "list").ConfigureAwait(false));
                AssertTrue(System.Text.RegularExpressions.Regex.IsMatch(wakes, @"\bNothing\b.*\bfound\b") && !wakes.Contains("Quiet", StringComparison.Ordinal), "what the wake found: " + wakes);
            }));
            cases.Add(Case("guard_show", "armada guard show fits 80 columns", async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                AssertContains("lineageWork", await RunAsync(stub, "guard", "show").ConfigureAwait(false), "the limit");
            }));
            cases.Add(Case("inbox_options", "armada inbox says what each option of a failed landing does", async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                Reply(stub, "inbox", new InboxItem { Id = "msn" + Tail, EntityId = "msn" + Tail, Kind = InboxItemKinds.LandingFailed, Title = "Landing failed: Ship it", Detail = "Closed", Options = new List<string> { "retry_landing", "cancel" } });
                AssertContains("cancel: Cancel Mission", Flat(await RunAsync(stub, "inbox").ConfigureAwait(false)), "what is cancelled");
            }));
            cases.Add(Case("budget_release", "A budget that froze work says how to release it", async () =>
            {
                using RecordingAdmiralStub stub = Stub();
                AssertContains("armada unfreeze frz" + Tail, Flat(await RunAsync(stub, "budget", "list").ConfigureAwait(false)), "the command");
            }));
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "CLI feedback and guards at 80 columns", cases: cases);
        }

        private static RecordingAdmiralStub Stub()
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Finding finding = TuiFeedbackFixtures.Finding(FindingStateEnum.Open);
            finding.Id = "fnd" + Tail;
            Dispute dispute = TuiFeedbackFixtures.Dispute(false);
            dispute.Id = "fnd" + Tail;
            Escalation escalation = TuiFeedbackFixtures.Escalation();
            escalation.Id = "esc" + Tail;
            Consult consult = TuiFeedbackFixtures.Consult();
            consult.Id = "cns" + Tail;
            MessageThread thread = TuiFeedbackFixtures.Thread(MessageThreadStateEnum.Open);
            thread.Id = "mth" + Tail;
            GuardEvent trip = TuiFeedbackFixtures.Trip();
            trip.LineageId = "lin" + Tail;
            trip.FreezeId = "frz" + Tail;
            Budget budget = TuiFeedbackFixtures.Budget();
            budget.Id = "bdg" + Tail;
            budget.Status!.FreezeId = "frz" + Tail;
            Reply(stub, "findings", finding);
            Reply(stub, "disputes", dispute);
            Reply(stub, "escalations", escalation);
            Reply(stub, "consults", consult);
            Reply(stub, "message-threads", thread);
            Reply(stub, "guards/events", trip);
            Reply(stub, "budgets", budget);
            Reply(stub, "employees", new Employee("Lead", "employee.worker") { Id = "emp_lead" }, new Employee("Builder", "employee.worker") { Id = "emp_builder" }, new Employee("Reviewer", "employee.worker") { Id = "emp_reviewer" });
            // The person who runs the list may release the budget's freeze, so the hint names the command (AG-13.1).
            stub.Replies["GET /api/v1/freezes/frz" + Tail] = StubAdmiralReply.Json(ArmadaJson.Serialize(new FreezeDetail { Freeze = new Freeze { Id = "frz" + Tail, Scope = FreezeScopeEnum.Subtree, PlacedBy = FreezePlacerEnum.Guard, MayRelease = true } }));
            stub.Replies["GET /api/v1/guards/effective"] = StubAdmiralReply.Json(ArmadaJson.Serialize(TuiFeedbackFixtures.Guards(5, 42)));
            return stub;
        }

        private static void Reply<T>(RecordingAdmiralStub stub, string path, params T[] rows)
        {
            stub.Replies["POST /api/v1/" + path + "/enumerate"] = StubAdmiralReply.Json(ArmadaJson.Serialize(new EnumerationResult<T> { Objects = rows.ToList(), TotalRecords = rows.Length }));
        }

        private static async Task<string> RunAsync(RecordingAdmiralStub stub, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "feedback-token" }).ToArray()).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertTrue(run.Output.Split('\n').All(l => l.TrimEnd().Length <= 80), "80 columns\n" + run.Output);
            return run.Output;
        }

        // The words of a cell, without the borders and line breaks of the table.
        private static string Flat(string text)
        {
            return String.Join(" ", text.Split(new[] { ' ', '\n', '\r', (char)0x2502 }, StringSplitOptions.RemoveEmptyEntries));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
