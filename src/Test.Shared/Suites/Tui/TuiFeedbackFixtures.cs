namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// An organization in which a reviewer and a builder argue, ask and write, and in which guards stopped some work: the
    /// records behind the TUI's Feedback and Guards screens. Thread-safe (stateless).
    /// </summary>
    internal static class TuiFeedbackFixtures
    {
        /// <summary>A moment before every test clock.</summary>
        public static readonly DateTime When = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

        /// <summary>The finding most cases use.</summary>
        public const string Scenario = "The export drops the last row when the file ends without a line break, so a customer loses an order.";

        /// <summary>
        /// A server with every record.
        /// </summary>
        /// <returns>Stub.</returns>
        public static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiEntityFixtures.Server();
            Employee[] employees = new[] { Person("emp_lead", "Lead", true), Person("emp_builder", "Builder", false), Person("emp_reviewer", "Reviewer", false) };
            stub.Page("/api/v1/employees/enumerate", List(employees));
            foreach (Employee employee in employees)
            {
                string path = "/api/v1/employees/" + employee.Id;
                stub.Json("GET", path, ArmadaJson.Serialize(employee));
                stub.Page(path + "/revisions/enumerate", "[]");
                stub.Page(path + "/authority/enumerate", "[]");
            }

            stub.Page("/api/v1/trials/enumerate", "[]");
            Add(stub, Finding(FindingStateEnum.Open));
            stub.Page("/api/v1/findings/enumerate", List(Finding(FindingStateEnum.Open), Disputed(), Settled()));
            stub.Page("/api/v1/disputes/enumerate", List(Dispute(false)));
            stub.Json("GET", "/api/v1/disputes/fnd_2", ArmadaJson.Serialize(Dispute(false)));
            stub.Json("POST", "/api/v1/disputes/fnd_2/decide", ArmadaJson.Serialize(Dispute(true)));
            Add(stub, Disputed());
            Add(stub, Settled());
            stub.Page("/api/v1/escalations/enumerate", List(Escalation()));
            stub.Json("GET", "/api/v1/escalations/esc_1", ArmadaJson.Serialize(EscalationDetail()));
            stub.Json("POST", "/api/v1/escalations/esc_1/answer", ArmadaJson.Serialize(Escalation()));
            stub.Json("POST", "/api/v1/escalations/esc_1/pass-up", ArmadaJson.Serialize(Escalation()));
            stub.Page("/api/v1/consults/enumerate", List(Consult()));
            stub.Json("GET", "/api/v1/consults/cns_1", ArmadaJson.Serialize(Consult()));
            stub.Page("/api/v1/message-threads/enumerate", List(Thread(MessageThreadStateEnum.Open)));
            stub.Json("GET", "/api/v1/message-threads/mth_1", ArmadaJson.Serialize(ThreadDetail(MessageThreadStateEnum.Open)));
            stub.Json("POST", "/api/v1/messages", ArmadaJson.Serialize(new AgentMessage { Id = "amg_9", MessageThreadId = "mth_1", BodyText = "Sent" }));
            stub.Json("POST", "/api/v1/conversations", ArmadaJson.Serialize(new Conversation { Id = "cnv_new", Title = "Talk with Builder" }));
            stub.Json("GET", "/api/v1/guards/effective", ArmadaJson.Serialize(Guards(5, 42)));
            stub.Json("PUT", "/api/v1/guards", ArmadaJson.Serialize(new GuardLimit { Setting = "hopLimit", Limit = 6 }));
            stub.Json("DELETE", "/api/v1/guards/lineageWork", ArmadaJson.Serialize(new GuardLimitInForce { Setting = "lineageWork", Limit = 200 }));
            stub.Page("/api/v1/guards/events/enumerate", List(Trip(), Trip(GuardEnum.PingPong, GuardActionEnum.FreezeThread)));
            stub.Page("/api/v1/freezes/enumerate", "[]");
            stub.Page("/api/v1/budgets/enumerate", List(Budget(), new Budget { Id = "bdg_2", TenantId = "ten_default", Scope = BudgetScopeEnum.Tenant, Measure = BudgetMeasureEnum.Cost, Period = BudgetPeriodEnum.Month, Limit = 250, Action = BudgetActionEnum.Warn }));
            stub.Json("POST", "/api/v1/budgets", ArmadaJson.Serialize(Budget()));
            stub.Json("DELETE", "/api/v1/budgets/bdg_1", ArmadaJson.Serialize(Budget()));
            stub.Json("GET", "/api/v1/lineages/lin_1", ArmadaJson.Serialize(Lineage()));
            stub.Json("GET", "/api/v1/lineages/lin_1/retrospective", ArmadaJson.Serialize(Retrospective()));
            stub.Page("/api/v1/inbox/enumerate", List(Asked(), Argued(), Frozen(), Renewal(), Warned()));
            stub.Json("POST", "/api/v1/inbox/frz_1/answer", "{\"Message\":\"The work goes on.\"}");
            stub.Json("POST", "/api/v1/inbox/frz_2/answer", "{\"Message\":\"The work goes on.\"}");
            return stub;
        }

        /// <summary>
        /// Serialize rows into an array.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="rows">Rows.</param>
        /// <returns>JSON.</returns>
        public static string List<T>(params T[] rows)
        {
            return "[" + String.Join(",", rows.Select(r => ArmadaJson.Serialize(r))) + "]";
        }

        /// <summary>
        /// A finding of the reviewer for the builder.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Finding.</returns>
        public static Finding Finding(FindingStateEnum state)
        {
            Finding finding = new Finding
            {
                Id = "fnd_1", TenantId = "ten_default", State = state, Scenario = Scenario, RequiredFix = "Read to the end of the file, and add a test without a trailing line break.", Evidence = "ExportTests fails with 41 of 42 rows.",
                File = "src/Export/CsvReader.cs", Line = 118, SubjectMissionId = "msn_build", AuthorEmployeeId = "emp_reviewer", AuthorEmployeeName = "Reviewer", AuthorMissionId = "msn_review",
                AddresseeEmployeeId = "emp_builder", AddresseeEmployeeName = "Builder", VoyageId = "vyg_1", VesselId = "vsl_1", LineageId = "lin_1", CreatedUtc = When
            };
            if (state == FindingStateEnum.Answered)
            {
                finding.Disposition = FindingDispositionEnum.Fixed;
                finding.CommitHash = "4cc08fb13";
            }

            return finding;
        }

        /// <summary>
        /// A finding in dispute.
        /// </summary>
        /// <returns>Finding.</returns>
        public static Finding Disputed()
        {
            Finding finding = Finding(FindingStateEnum.Disputed);
            finding.Id = "fnd_2";
            finding.Scenario = "The retry waits a fixed second, so a hundred agents come back at the same moment.";
            finding.Disposition = FindingDispositionEnum.Rejected;
            finding.DispositionReason = "The specification asks for one second.";
            return finding;
        }

        /// <summary>
        /// A finding that is settled.
        /// </summary>
        /// <returns>Finding.</returns>
        public static Finding Settled()
        {
            Finding finding = Finding(FindingStateEnum.Answered);
            finding.Id = "fnd_3";
            finding.State = FindingStateEnum.Closed;
            finding.Severity = HandoffFindingSeverityEnum.NonBlocking;
            finding.Scenario = "A log line names the wrong file.";
            finding.Verification = FindingVerificationEnum.Verified;
            finding.VerificationEvidence = "Read the commit.";
            finding.ClosedUtc = When.AddHours(2);
            return finding;
        }

        /// <summary>
        /// The dispute over the second finding.
        /// </summary>
        /// <param name="decided">True when it is decided.</param>
        /// <returns>Dispute.</returns>
        public static Dispute Dispute(bool decided)
        {
            Dispute dispute = new Dispute
            {
                Id = "fnd_2", TenantId = "ten_default", Subject = "The retry waits a fixed second, so a hundred agents come back at the same moment.", MissionId = "msn_build", LineageId = "lin_1",
                Author = new DisputePosition { EmployeeId = "emp_reviewer", Text = "Add a random part to the wait. The load test shows the spike.", Evidence = "load-test.csv" },
                Addressee = new DisputePosition { EmployeeId = "emp_builder", Text = "The specification says one second, and I built that." }, CreatedUtc = When, HeldSinceUtc = When
            };
            if (!decided) return dispute;
            dispute.State = DisputeStateEnum.Decided;
            dispute.Decision = DisputeDecisionEnum.AmendSpecification;
            dispute.DecisionReason = "One second was a guess. Spread the retries.";
            dispute.DecidedByUserId = "usr_admin";
            dispute.DecidedUtc = When.AddHours(1);
            return dispute;
        }

        /// <summary>
        /// A question for a person.
        /// </summary>
        /// <returns>Escalation.</returns>
        public static Escalation Escalation()
        {
            return new Escalation
            {
                Id = "esc_1", TenantId = "ten_default", EmployeeId = "emp_lead", Question = "Do we keep the old export format for one more release?", Context = "Two customers read the old format. Keeping it costs a second code path and its tests.",
                Options = new List<EscalationOption> { new EscalationOption { Label = "Keep it for one release", Detail = "We tell both customers now." }, new EscalationOption { Label = "Drop it now", Detail = "Simpler, and both customers break." } },
                Recommendation = 1, Severity = EscalationSeverityEnum.High, Blocking = true, MissionId = "msn_build", LineageId = "lin_1", CreatedUtc = When, HeldSinceUtc = When
            };
        }

        /// <summary>
        /// The question with the levels it went through.
        /// </summary>
        /// <returns>Detail.</returns>
        public static EscalationDetail EscalationDetail()
        {
            EscalationDetail detail = new EscalationDetail { Escalation = Escalation() };
            detail.Steps.Add(new EscalationStep { Id = "est_1", Sequence = 1, Step = EscalationStepEnum.Raised, ByEmployeeId = "emp_builder", ToEmployeeId = "emp_lead", Text = "I cannot decide this.", CreatedUtc = When });
            detail.Steps.Add(new EscalationStep { Id = "est_2", Sequence = 2, Step = EscalationStepEnum.PassedUp, ByEmployeeId = "emp_lead", Text = "It is a promise to customers.", CreatedUtc = When.AddMinutes(5) });
            return detail;
        }

        /// <summary>
        /// An answered question between two employees.
        /// </summary>
        /// <returns>Consult.</returns>
        public static Consult Consult()
        {
            return new Consult
            {
                Id = "cns_1", TenantId = "ten_default", State = ConsultStateEnum.Answered, AskerEmployeeId = "emp_builder", AskerName = "Builder", EmployeeId = "emp_reviewer", EmployeeName = "Reviewer", AskerMissionId = "msn_build",
                QuestionText = "Which commit is the release built from?", References = new List<string> { "msn_release" }, AnswerText = "v1.7.0, commit 317e37e25.", LineageId = "lin_1", CreatedUtc = When, CompletedUtc = When.AddMinutes(2)
            };
        }

        /// <summary>
        /// A thread of messages.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Thread.</returns>
        public static MessageThread Thread(MessageThreadStateEnum state)
        {
            return new MessageThread { Id = "mth_1", TenantId = "ten_default", Subject = "Port of the test database", State = state, MessageCount = 2, CreatedByEmployeeId = "emp_builder", LineageId = "lin_1", CreatedUtc = When, LastMessageUtc = When.AddMinutes(3) };
        }

        /// <summary>
        /// The thread with its messages.
        /// </summary>
        /// <param name="state">State.</param>
        /// <returns>Detail.</returns>
        public static MessageThreadDetail ThreadDetail(MessageThreadStateEnum state)
        {
            MessageThreadDetail detail = new MessageThreadDetail { Thread = Thread(state) };
            detail.Messages.Add(new AgentMessage { Id = "amg_1", MessageThreadId = "mth_1", Sequence = 1, SenderEmployeeId = "emp_builder", SenderName = "Builder", BodyText = "The test database moved to port 5544.", Urgency = InboxUrgencyEnum.Urgent, CreatedUtc = When, Recipients = new List<AgentMessageRecipient> { new AgentMessageRecipient { EmployeeId = "emp_reviewer", Name = "Reviewer", DeliveredUtc = When } } });
            detail.Messages.Add(new AgentMessage { Id = "amg_2", MessageThreadId = "mth_1", Sequence = 2, SenderEmployeeId = "emp_reviewer", SenderName = "Reviewer", BodyText = "Thanks. My scripts use it now.", CreatedUtc = When.AddMinutes(3), Recipients = new List<AgentMessageRecipient> { new AgentMessageRecipient { EmployeeId = "emp_builder", Name = "Builder" } } });
            return detail;
        }

        /// <summary>
        /// The guards in force, built from the server's own table, with counters of a lineage.
        /// </summary>
        /// <param name="hops">Hands used.</param>
        /// <param name="work">Turns and missions used.</param>
        /// <returns>Guards.</returns>
        public static GuardsInForce Guards(long hops, long work)
        {
            GuardSettings settings = new GuardSettings();
            GuardsInForce inForce = new GuardsInForce();
            foreach (GuardRule rule in GuardDecisionTable.Rows)
            {
                GuardExplanation guard = new GuardExplanation { Guard = rule.Guard, Counts = rule.Counts, Action = rule.Action, Escalates = rule.Escalates, TripsAtLimit = rule.TripsAtLimit, Advice = rule.Advice };
                foreach (string setting in rule.Settings)
                {
                    GuardLimitSettings limit = setting == GuardSettingCatalog.ReviewRounds ? new GuardLimitSettings { Limit = 3 } : GuardSettingCatalog.Read(settings, setting);
                    GuardLimitInForce row = new GuardLimitInForce { Setting = setting, Unit = GuardSettingCatalog.Find(setting)!.Unit, Enabled = limit.Enabled, Limit = limit.Limit };
                    if (setting == "hopLimit") row.Used = hops;
                    if (setting == "lineageWork") row.Used = work;
                    if (setting == "lineageWork") row.Source = GuardLimitScopeEnum.Tenant;
                    guard.Limits.Add(row);
                }

                inForce.Guards.Add(guard);
            }

            return inForce;
        }

        /// <summary>
        /// A guard that stopped work.
        /// </summary>
        /// <param name="guard">Guard.</param>
        /// <param name="action">What it did.</param>
        /// <returns>Trip.</returns>
        public static GuardEvent Trip(GuardEnum guard = GuardEnum.LineageWork, GuardActionEnum action = GuardActionEnum.FreezeLineage)
        {
            return new GuardEvent
            {
                Id = "gev_" + guard, TenantId = "ten_default", Guard = guard, Action = action, LineageId = "lin_1", EmployeeId = "emp_lead", FreezeId = guard == GuardEnum.LineageWork ? "frz_1" : null, Limit = 200, Used = 200,
                Detail = "LineageWork: 200 of 200 turns and missions under one root.", CreatedUtc = When,
                Chain = new List<GuardAct> { new GuardAct { Kind = GuardActKindEnum.Lineage, Id = "lin_1", CreatedUtc = When }, new GuardAct { Kind = GuardActKindEnum.Mission, Id = "msn_build", Title = "Repair the export", EmployeeId = "emp_builder", Hop = 4, CreatedUtc = When }, new GuardAct { Kind = GuardActKindEnum.Turn, Id = "trn_1", EmployeeId = "emp_lead", Hop = 5, CreatedUtc = When } }
            };
        }

        /// <summary>
        /// A budget that is used up.
        /// </summary>
        /// <returns>Budget.</returns>
        public static Budget Budget()
        {
            return new Budget { Id = "bdg_1", TenantId = "ten_default", Scope = BudgetScopeEnum.Subtree, ScopeId = "emp_lead", Measure = BudgetMeasureEnum.Tokens, Period = BudgetPeriodEnum.Week, Limit = 5000000, Action = BudgetActionEnum.Freeze, Reason = "Pilot team", SetByUserId = "usr_admin", Status = new BudgetStatus { Used = 5100000, Limit = 5000000, Reached = true, PeriodEndUtc = When.AddDays(6), FreezeId = "frz_9" } };
        }

        /// <summary>
        /// A lineage that a guard froze.
        /// </summary>
        /// <returns>Detail.</returns>
        public static LineageDetail Lineage()
        {
            LineageDetail detail = new LineageDetail { Lineage = new Lineage { Id = "lin_1", TenantId = "ten_default", RootEmployeeId = "emp_lead", CreatedUtc = When, LastActivityUtc = When }, Hold = new FreezeHold { FreezeId = "frz_1", Reason = "LineageWork" } };
            detail.RootTotals.Missions = 30;
            detail.RootTotals.Turns = 170;
            detail.RootTotals.HighestHop = 5;
            detail.Missions.Add(new LineageMission { Id = "msn_build", Title = "Repair the export", Status = MissionStatusEnum.Complete });
            detail.GuardEvents.Add(Trip());
            return detail;
        }

        /// <summary>
        /// What the lineage took so far.
        /// </summary>
        /// <returns>Retrospective.</returns>
        public static LineageRetrospective Retrospective()
        {
            LineageRetrospective retro = new LineageRetrospective { LineageId = "lin_1", Missions = 30, MissionsFailed = 2, Turns = 170, ReworkRounds = 4, Disputes = 1, Escalations = 1, GuardTrips = 1, AttentionActs = 2, AttentionWaitedMs = 5400000, Tokens = 1250000, OpenedUtc = When, ClosedUtc = When.AddHours(27) };
            retro.Findings.Recorded = true;
            retro.Findings.Total = 3;
            retro.Findings.Fixed = 1;
            retro.Findings.Rejected = 1;
            retro.Findings.Open = 1;
            return retro;
        }

        /// <summary>
        /// The escalation in Needs You.
        /// </summary>
        /// <returns>Item.</returns>
        public static InboxItem Asked()
        {
            return new InboxItem { Kind = InboxItemKinds.Escalation, Id = "esc_1", EntityId = "esc_1", EntityType = "escalation", Tier = InboxTierEnum.Decision, Severity = InboxSeverityEnum.Warning, EntityName = Escalation().Question, AskedBy = "Lead", EmployeeId = "emp_lead", LineageId = "lin_1", Recommendation = "Keep it for one release", Options = new List<string> { "choose", "answer" }, Escalation = Escalation(), WaitsKey = ServerMessages.InboxWaitsMission, Waits = ServerMessages.InboxWaitsMission, Href = "/inbox?item=esc_1" }
                .Say(new ServerMessage(ServerMessages.InboxEscalation, "employee", "Lead", "question", Escalation().Question), new ServerMessage(ServerMessages.InboxEscalationDetail, "employee", "Lead"));
        }

        /// <summary>
        /// The dispute in Needs You.
        /// </summary>
        /// <returns>Item.</returns>
        public static InboxItem Argued()
        {
            return new InboxItem { Kind = InboxItemKinds.Dispute, Id = "fnd_2", EntityId = "fnd_2", EntityType = "dispute", Tier = InboxTierEnum.Decision, Severity = InboxSeverityEnum.Warning, EntityName = Dispute(false).Subject, AskedBy = "Reviewer", LineageId = "lin_1", Options = new List<string> { "uphold", "overrule", "amend_plan", "amend_specification" }, Dispute = Dispute(false), WaitsKey = ServerMessages.InboxWaitsMission, Waits = ServerMessages.InboxWaitsMission, Href = "/inbox?item=fnd_2" }
                .Say(new ServerMessage(ServerMessages.InboxDispute, "author", "Reviewer", "addressee", "Builder", "subject", Dispute(false).Subject), new ServerMessage(ServerMessages.InboxDisputeDetail));
        }

        /// <summary>
        /// Work that a guard froze, in Needs You.
        /// </summary>
        /// <returns>Item.</returns>
        public static InboxItem Frozen()
        {
            return Held(InboxItemKinds.GuardFreeze, "frz_1", GuardEnum.LineageWork, "200", "200", ServerMessages.InboxGuardFroze, "release", "raise_limit", "close_lineage");
        }

        /// <summary>
        /// Work that ran for its longest time, in Needs You.
        /// </summary>
        /// <returns>Item.</returns>
        public static InboxItem Renewal()
        {
            return Held(InboxItemKinds.LineageRenewal, "frz_2", GuardEnum.LineageAge, "14", "14", ServerMessages.InboxLineageRenewal, "release", "raise_limit", "close_lineage");
        }

        /// <summary>
        /// A budget that is used up, as a notice.
        /// </summary>
        /// <returns>Item.</returns>
        public static InboxItem Warned()
        {
            return new InboxItem { Kind = InboxItemKinds.BudgetWarning, Id = "bdg_2", EntityId = "bdg_2", EntityType = "budget", Tier = InboxTierEnum.Notice, Severity = InboxSeverityEnum.Info, EntityName = "Default", Href = "/server?tab=guards&view=budgets" }
                .Say(new ServerMessage(ServerMessages.InboxBudgetWarning, "scope", "Default"), new ServerMessage(ServerMessages.InboxBudgetCostDetail, "limit", "250"));
        }

        /// <summary>
        /// Replace the only finding and its detail.
        /// </summary>
        /// <param name="stub">Stub.</param>
        /// <param name="finding">Finding.</param>
        public static void Add(StubHttpHandler stub, Finding finding)
        {
            FindingDetail detail = new FindingDetail { Finding = finding };
            detail.Events.Add(new FindingEvent { Id = "fev_1", Sequence = 1, Act = FindingActEnum.Filed, State = FindingStateEnum.Open, ActorEmployeeId = "emp_reviewer", Text = "Found while reading the change.", CreatedUtc = When });
            if (finding.Disposition.HasValue) detail.Events.Add(new FindingEvent { Id = "fev_2", Sequence = 2, Act = FindingActEnum.Disposed, State = FindingStateEnum.Answered, Disposition = finding.Disposition, ActorEmployeeId = "emp_builder", Text = finding.DispositionReason, CreatedUtc = When.AddMinutes(20) });
            string path = "/api/v1/findings/" + finding.Id;
            stub.Json("GET", path, ArmadaJson.Serialize(detail));
            foreach (string act in new[] { "dispose", "verify", "reopen" }) stub.Json("POST", path + "/" + act, ArmadaJson.Serialize(finding));
        }

        private static InboxItem Held(string kind, string id, GuardEnum guard, string used, string limit, string title, params string[] options)
        {
            return new InboxItem { Kind = kind, Id = id, EntityId = id, EntityType = "freeze", Tier = InboxTierEnum.Decision, Severity = InboxSeverityEnum.Critical, EntityName = "Lead", AskedBy = "Lead", LineageId = "lin_1", WaitsKey = ServerMessages.InboxWaitsFreeze, Waits = ServerMessages.InboxWaitsFreeze, Options = options.ToList(), Href = "/lineages/lin_1" }
                .Say(kind == InboxItemKinds.LineageRenewal ? new ServerMessage(title) : new ServerMessage(title, "subject", "Lead"), new ServerMessage(ServerMessages.InboxGuardFrozeDetail, "guard", guard.ToString(), "used", used, "limit", limit));
        }

        private static Employee Person(string id, string name, bool office)
        {
            return new Employee(name, "employee.worker") { Id = id, TenantId = "ten_default", Title = name, HasOffice = office, Duties = new List<DutyEnum> { name == "Reviewer" ? DutyEnum.Judge : DutyEnum.Record } };
        }
    }
}
