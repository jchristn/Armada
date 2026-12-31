namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A stubbed server with an executive that has standing orders, wakes, triggers, reports, notes and incoming items (AG-5.23).
    /// </summary>
    internal static class TuiStandingFixtures
    {
        /// <summary>
        /// A one-time wake the executive asked for itself, which waits.
        /// </summary>
        /// <param name="dueUtc">When it is due.</param>
        /// <returns>Wake.</returns>
        public static Wake Waiting(DateTime dueUtc)
        {
            return new Wake
            {
                Id = "wak_once", EmployeeId = "emp_ada", Source = WakeSourceEnum.Once, SourceReference = "emp_ada", State = WakeStateEnum.Waiting, Note = "Check release 4.", DueUtc = dueUtc,
                AskedUtc = dueUtc.AddHours(-2), ConversationId = "cnv_1", CreatedUtc = dueUtc.AddHours(-2)
            };
        }

        /// <summary>
        /// The executive.
        /// </summary>
        public const string Employee = "/api/v1/employees/emp_ada";

        /// <summary>
        /// The server.
        /// </summary>
        /// <param name="regular">Whether the signed-in person is no administrator.</param>
        public static StubHttpHandler Server(bool regular = false)
        {
            StubHttpHandler stub = regular ? TuiEntityFixtures.RegularUserServer() : TuiEntityFixtures.Server();
            Employee ada = Ada();
            stub.Page("/api/v1/employees/enumerate", List(ada));
            stub.Json("GET", Employee, ArmadaJson.Serialize(ada));
            stub.Json("GET", Employee + "/next-wake", ArmadaJson.Serialize(new NextWake { EmployeeId = "emp_ada", Drafts = 1 }));
            stub.Page(Employee + "/revisions/enumerate", "[]");
            stub.Page(Employee + "/authority/enumerate", "[]");
            stub.Page("/api/v1/trials/enumerate", "[]");
            stub.Json("GET", "/api/v1/vessels", TuiEntityFixtures.Page("{\"Id\":\"vsl_web\",\"Name\":\"storefront\"}"));
            stub.Json("GET", "/api/v1/vessels/vsl_web", "{\"Id\":\"vsl_web\",\"Name\":\"storefront\"}");
            stub.Json("GET", "/api/v1/pipelines", TuiEntityFixtures.Page("{\"Id\":\"ppl_fix\",\"Name\":\"fix\"}"));

            stub.Page("/api/v1/standing-orders/enumerate", List(Order()));
            stub.Json("GET", "/api/v1/standing-orders/sor_1", ArmadaJson.Serialize(Detail(Order(), Night())));
            stub.Json("POST", "/api/v1/standing-orders", ArmadaJson.Serialize(Order()));
            stub.Json("PUT", "/api/v1/standing-orders/sor_1", ArmadaJson.Serialize(Order()));
            foreach (string act in new[] { "pause", "resume" }) stub.Json("POST", "/api/v1/standing-orders/sor_1/" + act, ArmadaJson.Serialize(Order()));
            stub.Json("POST", "/api/v1/standing-orders/sor_1/wake", ArmadaJson.Serialize(Wake(9, null, null)));
            stub.Page("/api/v1/standing-orders/sor_1/revisions/enumerate", List(Revision(2, "Keep the nightly build green and say when it breaks."), Revision(1, "Keep the nightly build green.")));
            stub.Page("/api/v1/wakes/enumerate", List(Night().ToArray()));
            foreach (Wake wake in Night()) stub.Json("GET", "/api/v1/wakes/" + wake.Id, ArmadaJson.Serialize(wake));

            stub.Page("/api/v1/triggers/enumerate", List(Trigger()));
            stub.Json("GET", "/api/v1/triggers/trg_1", ArmadaJson.Serialize(Trigger()));
            stub.Json("POST", "/api/v1/triggers", ArmadaJson.Serialize(new TriggerWriteResult { Trigger = Trigger(), SigningSecret = "whsec_once_only" }));
            stub.Json("PUT", "/api/v1/triggers/trg_1", ArmadaJson.Serialize(new TriggerWriteResult { Trigger = Trigger() }));
            stub.Json("DELETE", "/api/v1/triggers/trg_1", "{}");
            stub.Json("POST", "/api/v1/triggers/trg_1/test", ArmadaJson.Serialize(Tried()));
            stub.Page("/api/v1/triggers/trg_1/fires/enumerate", List(Fires()));
            foreach (TriggerFire fire in Fires()) stub.Json("GET", "/api/v1/triggers/trg_1/fires/" + fire.Id, ArmadaJson.Serialize(fire));

            stub.Page("/api/v1/reports/enumerate", List(Brief(), Incident()));
            stub.Json("GET", "/api/v1/reports/rpt_1", ArmadaJson.Serialize(Brief()));
            stub.Json("GET", "/api/v1/reports/rpt_2", ArmadaJson.Serialize(Incident()));

            stub.Page(Employee + "/inbox/enumerate", List(Incoming()));
            stub.Json("GET", Employee + "/desk", ArmadaJson.Serialize(Desk()));
            stub.Json("GET", Employee + "/memory", TuiEntityFixtures.Page(Notes().Select(n => ArmadaJson.Serialize(n)).ToArray()));
            foreach (Memory note in Notes())
            {
                stub.Json("GET", Employee + "/memory/" + note.Id, ArmadaJson.Serialize(note));
                stub.Json("PUT", Employee + "/memory/" + note.Id, ArmadaJson.Serialize(note));
                stub.Json("DELETE", Employee + "/memory/" + note.Id, "{}");
            }

            stub.Json("POST", Employee + "/memory", ArmadaJson.Serialize(Notes()[0]));
            stub.Json("GET", "/api/v1/inbox/preferences", ArmadaJson.Serialize(Preferences()));
            stub.Json("PUT", "/api/v1/inbox/preferences", ArmadaJson.Serialize(Preferences()));
            stub.Page("/api/v1/notification-endpoints/enumerate", List(Endpoint()));
            stub.Json("POST", "/api/v1/notification-endpoints", ArmadaJson.Serialize(new NotificationEndpointWriteResult { Endpoint = Endpoint(), SigningSecret = "nsec_once_only" }));
            stub.Json("PUT", "/api/v1/notification-endpoints/nep_1", ArmadaJson.Serialize(new NotificationEndpointWriteResult { Endpoint = Endpoint() }));
            stub.Json("DELETE", "/api/v1/notification-endpoints/nep_1", "{}");
            stub.Json("POST", "/api/v1/notification-endpoints/nep_1/test", ArmadaJson.Serialize(new NotificationTestResult { Delivery = Delivery(NotificationDeliveryStateEnum.Delivered) }));
            stub.Page("/api/v1/notification-endpoints/nep_1/deliveries/enumerate", List(Delivery(NotificationDeliveryStateEnum.Failed), Delivery(NotificationDeliveryStateEnum.Delivered)));
            return stub;
        }

        /// <summary>
        /// Answer every list and record of these screens with an error.
        /// </summary>
        public static StubHttpHandler Broken()
        {
            StubHttpHandler stub = Server();
            const string Error = "{\"Error\":\"InternalError\",\"Message\":\"The database is busy.\"}";
            foreach (string path in Lists()) stub.Json("POST", path, Error, HttpStatusCode.InternalServerError);
            foreach (string path in new[] { "/api/v1/standing-orders/sor_1", "/api/v1/wakes/wak_2", "/api/v1/triggers/trg_1", "/api/v1/reports/rpt_1", "/api/v1/inbox/preferences", Employee + "/desk", Employee + "/memory" })
                stub.Json("GET", path, Error, HttpStatusCode.InternalServerError);
            return stub;
        }

        /// <summary>
        /// A server where nothing has been set up yet.
        /// </summary>
        /// <param name="regular">Whether the signed-in person is no administrator.</param>
        public static StubHttpHandler Empty(bool regular = false)
        {
            StubHttpHandler stub = Server(regular);
            foreach (string path in Lists()) stub.Page(path, "[]");
            stub.Json("GET", Employee + "/memory", TuiEntityFixtures.Page());
            stub.Json("GET", Employee + "/desk", ArmadaJson.Serialize(new Desk { EmployeeId = "emp_ada", Name = "Ada", Health = ReportHealthEnum.Healthy }));
            return stub;
        }

        /// <summary>
        /// An employee that takes missions: it builds images and deploys.
        /// </summary>
        /// <returns>Employee.</returns>
        public static Employee DevOps()
        {
            return new Employee("DevOps Engineer", "employee.devops") { Id = "emp_ops", TenantId = "ten_default", Duties = new List<DutyEnum> { DutyEnum.Operate } };
        }

        /// <summary>
        /// The executive.
        /// </summary>
        public static Employee Ada()
        {
            return new Employee("Ada", "employee.executive") { Id = "emp_ada", TenantId = "ten_default", Title = "Head of engineering", Duties = new List<DutyEnum> { DutyEnum.Manage } };
        }

        /// <summary>
        /// An order that looks less often while nothing happens.
        /// </summary>
        public static StandingOrder Order()
        {
            return new StandingOrder
            {
                Id = "sor_1", TenantId = "ten_default", EmployeeId = "emp_ada", EmployeeName = "Ada", State = StandingOrderStateEnum.Active, Revision = 2,
                CurrentIntervalMinutes = 240, NextDueUtc = DateTime.UtcNow.AddMinutes(185), LastWakeUtc = DateTime.UtcNow.AddMinutes(-55), LastOutcome = WakeOutcomeEnum.Quiet, LastWakeId = "wak_7", RequestedByUserId = "usr_admin",
                Definition = new StandingOrderDefinition { Title = "Nightly build", Objective = "Keep the nightly build green and say when it breaks.", Healthy = "The last nightly run passed.", MayDo = "Start a fix on storefront.", EscalateTo = "It is red two nights in a row.", MinIntervalMinutes = 15, MaxIntervalMinutes = 1440 }
            };
        }

        /// <summary>
        /// The order with its wakes.
        /// </summary>
        /// <param name="order">Order.</param>
        /// <param name="wakes">Wakes, newest first.</param>
        public static StandingOrderDetail Detail(StandingOrder order, IEnumerable<Wake> wakes)
        {
            StandingOrderDetail detail = new StandingOrderDetail { Order = order, EmployeeName = order.EmployeeName, MinIntervalMinutes = 15, MaxIntervalMinutes = 1440 };
            detail.RecentWakes.AddRange(wakes);
            return detail;
        }

        /// <summary>
        /// One night of wakes, newest first: it fixed something, then found nothing and waited longer each time.
        /// </summary>
        public static List<Wake> Night()
        {
            List<Wake> wakes = new List<Wake>
            {
                Wake(1, WakeOutcomeEnum.Quiet, "Last night's run passed."),
                Wake(2, WakeOutcomeEnum.Acted, "The checkout test was red. I started a fix; mission msn_fix."),
                Wake(3, WakeOutcomeEnum.Acted, "The fix landed. I ran the build again."),
                Wake(4, WakeOutcomeEnum.Quiet, "Green."),
                Wake(5, WakeOutcomeEnum.Quiet, "Green."),
                Wake(6, WakeOutcomeEnum.Quiet, "Green."),
                Wake(7, WakeOutcomeEnum.Quiet, "Green.")
            };
            wakes.Reverse();
            return wakes;
        }

        /// <summary>
        /// One wake.
        /// </summary>
        /// <param name="number">Its number in the night, from 1.</param>
        /// <param name="outcome">What it found, or null while it runs.</param>
        /// <param name="summary">What it said.</param>
        public static Wake Wake(int number, WakeOutcomeEnum? outcome, string? summary)
        {
            int[] waits = new[] { 30, 15, 15, 15, 30, 60, 120, 240, 480 };
            DateTime due = DateTime.UtcNow.AddMinutes(-55 - 120 * (7 - number));
            return new Wake
            {
                Id = "wak_" + number, TenantId = "ten_default", StandingOrderId = "sor_1", EmployeeId = "emp_ada", DueUtc = due, CreatedUtc = due, StartedUtc = due.AddSeconds(5), EndedUtc = outcome.HasValue ? due.AddMinutes(3) : null,
                State = outcome.HasValue ? WakeStateEnum.Ended : WakeStateEnum.Running, Outcome = outcome, Summary = summary, IntervalMinutes = waits[number - 1], Source = WakeSourceEnum.Schedule, LineageId = "lin_" + number
            };
        }

        /// <summary>
        /// One revision of the order.
        /// </summary>
        /// <param name="number">Number.</param>
        /// <param name="objective">What it asked for then.</param>
        public static StandingOrderRevision Revision(int number, string objective)
        {
            StandingOrderDefinition definition = Order().Definition;
            definition.Objective = objective;
            return new StandingOrderRevision { StandingOrderId = "sor_1", Number = number, TenantId = "ten_default", UserId = "usr_admin", Change = number == 1 ? "Created" : "Updated", Definition = definition, CreatedUtc = DateTime.UtcNow.AddDays(-number) };
        }

        /// <summary>
        /// A trigger for the issues of a repository.
        /// </summary>
        public static Trigger Trigger()
        {
            return new Trigger
            {
                Id = "trg_1", TenantId = "ten_default", Name = "Storefront issues", Kind = TriggerKindEnum.GitHub, TargetKind = TriggerTargetKindEnum.IntakeRule, IntakeAction = TriggerIntakeActionEnum.CreateObjective, EmployeeId = "emp_ada",
                EventTypes = new List<string> { "issues" }, Filter = "contoso/storefront", HasSigningSecret = true, LastFiredUtc = DateTime.UtcNow.AddMinutes(-5), LastOutcome = TriggerFireOutcomeEnum.Accepted,
                LabelMappings = new List<TriggerLabelMapping> { new TriggerLabelMapping { Label = "bug", Kind = ObjectiveKindEnum.Bug, Priority = ObjectivePriorityEnum.P1 } }
            };
        }

        /// <summary>
        /// What arrived at the trigger, newest first.
        /// </summary>
        public static TriggerFire[] Fires()
        {
            return new[]
            {
                new TriggerFire { Id = "tfr_3", TenantId = "ten_default", TriggerId = "trg_1", Kind = TriggerKindEnum.GitHub, EventName = "issues", Action = "opened", Summary = "Checkout fails on an empty cart", Result = TriggerFireResultEnum.Started, StartedKind = TriggerStartKindEnum.Objective, StartedId = "obj_7", PayloadBytes = 812, Payload = "{\"action\":\"opened\"}", CreatedUtc = DateTime.UtcNow.AddMinutes(-5) },
                new TriggerFire { Id = "tfr_2", TenantId = "ten_default", TriggerId = "trg_1", Kind = TriggerKindEnum.GitHub, Outcome = TriggerFireOutcomeEnum.BadSignature, EventName = "issues", PayloadBytes = 812, CreatedUtc = DateTime.UtcNow.AddMinutes(-25) },
                new TriggerFire { Id = "tfr_1", TenantId = "ten_default", TriggerId = "trg_1", Kind = TriggerKindEnum.GitHub, Outcome = TriggerFireOutcomeEnum.Replayed, EventName = "issues", PayloadBytes = 812, CreatedUtc = DateTime.UtcNow.AddMinutes(-45) }
            };
        }

        /// <summary>
        /// What trying the trigger says.
        /// </summary>
        public static TriggerTestResult Tried()
        {
            return new TriggerTestResult { TriggerId = "trg_1", WouldStart = TriggerStartKindEnum.Objective, EmployeeId = "emp_ada", EmployeeName = "Ada", ObjectiveTitle = "Checkout fails on an empty cart", ObjectiveSourceId = "contoso/storefront#12", ObjectiveKind = ObjectiveKindEnum.Bug, ObjectivePriority = ObjectivePriorityEnum.P1, Delivered = "An issue was opened in contoso/storefront.\n\n[outside text]\nCheckout fails on an empty cart\n[end of outside text]", Explanation = "Accepted." };
        }

        /// <summary>
        /// A brief whose figures open what they count.
        /// </summary>
        public static Report Brief()
        {
            Report report = new Report
            {
                Id = "rpt_1", TenantId = "ten_default", EmployeeId = "emp_ada", EmployeeName = "Ada", Kind = ReportKindEnum.Brief, Health = ReportHealthEnum.AtRisk, Audience = ReportAudienceEnum.Owner, Title = "The fix for checkout is in; one decision waits",
                Body = "The nightly build broke at two and I had it green again before six. The release can go out today once you say which day suits support.", WakeId = "wak_3", PeriodStartUtc = DateTime.UtcNow.AddDays(-1), CreatedUtc = DateTime.UtcNow.AddMinutes(-20)
            };
            report.Issues.Add("The nightly build depends on one runner.");
            report.Decisions.Add("Release on Thursday or wait for Monday?");
            string since = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-1).ToString("o", System.Globalization.CultureInfo.InvariantCulture));
            report.Metrics.Add(new ReportMetric { Name = "acts_without_asking", Label = "Acts", Value = 14, Counted = true, Source = "/activity?source=agent-acts&decision=Allowed&createdAfter=" + since });
            report.Metrics.Add(new ReportMetric { Name = "waiting_decision", Label = "Decisions", Value = 1, Counted = true, Source = "/inbox?tier=Decision" });
            report.Metrics.Add(new ReportMetric { Name = "coverage", Label = "Test coverage", Value = 81.5, Unit = "%", Source = "The last nightly run" });
            return report;
        }

        /// <summary>
        /// A report to a manager.
        /// </summary>
        public static Report Incident()
        {
            return new Report { Id = "rpt_2", TenantId = "ten_default", EmployeeId = "emp_ada", EmployeeName = "Ada", Kind = ReportKindEnum.Incident, Health = ReportHealthEnum.Unhealthy, Title = "Nightly build red", Body = "The checkout test fails.", CreatedUtc = DateTime.UtcNow.AddHours(-9) };
        }

        /// <summary>
        /// What others sent the executive.
        /// </summary>
        public static EmployeeInboxItem[] Incoming()
        {
            return new[]
            {
                new EmployeeInboxItem { Id = "eii_3", TenantId = "ten_default", EmployeeId = "emp_ada", Kind = InboxItemKindEnum.Escalation, Urgency = InboxUrgencyEnum.Urgent, SenderEmployeeId = "emp_ada", Body = "I may not change the release branch. Who can?", CreatedUtc = DateTime.UtcNow.AddMinutes(-3) },
                new EmployeeInboxItem { Id = "eii_2", TenantId = "ten_default", EmployeeId = "emp_ada", Kind = InboxItemKindEnum.Message, State = InboxItemStateEnum.Done, Outcome = InboxItemOutcomeEnum.Answered, SenderUserId = "usr_admin", ConversationId = "ath_1", Body = "How did the night go?", CreatedUtc = DateTime.UtcNow.AddMinutes(-40) }
            };
        }

        /// <summary>
        /// Two notes: one by a person and one that came from outside text.
        /// </summary>
        public static Memory[] Notes()
        {
            return new[]
            {
                new Memory { Id = "mem_1", TenantId = "ten_default", EmployeeId = "emp_ada", MemoryScope = MemoryScopeEnum.Employee, Pinned = true, WrittenByUserId = "usr_admin", Summary = "Releases go out on Thursdays.", Content = "Releases go out on Thursdays. Never on a Friday." },
                new Memory { Id = "mem_2", TenantId = "ten_default", EmployeeId = "emp_ada", MemoryScope = MemoryScopeEnum.Employee, FromUntrusted = true, WrittenByEmployeeId = "emp_ada", SourceDetail = "contoso/storefront#12", Summary = "The reporter wants a refund.", Content = "The reporter of issue 12 wants a refund." }
            };
        }

        /// <summary>
        /// The executive's desk.
        /// </summary>
        public static Desk Desk()
        {
            Desk desk = new Desk { EmployeeId = "emp_ada", TenantId = "ten_default", Name = "Ada", Health = ReportHealthEnum.AtRisk };
            desk.HealthReasons.Add("One escalation waits.");
            desk.Team.Add(new DeskMember { EmployeeId = "emp_bo", Name = "Bo", Duties = "Judge", Doing = new List<string> { "Reviewing the checkout fix" }, Incoming = 2 });
            desk.Escalations.Add(new DeskEntry { Id = "eii_3", Text = "I may not change the release branch. Who can?", Utc = DateTime.UtcNow.AddMinutes(-3) });
            desk.Wakes.Add(new DeskEntry { Id = "wak_7", Text = "Green.", State = "Quiet", Utc = DateTime.UtcNow.AddMinutes(-55) });
            desk.LastBrief = new DeskEntry { Id = "rpt_1", Text = "The fix for checkout is in; one decision waits", Utc = DateTime.UtcNow.AddMinutes(-20) };
            return desk;
        }

        /// <summary>
        /// What reaches the person.
        /// </summary>
        public static DeliveryPreferences Preferences()
        {
            DeliveryPreferences preferences = new DeliveryPreferences { UserId = "usr_admin", QuietHours = new QuietHours { TimeZone = "Europe/Paris", Start = "22:00", End = "07:00", FirstTierBreaks = true } };
            preferences.Tiers.Add(new DeliveryTierPreference { Tier = InboxTierEnum.Decision, Mode = DeliveryModeEnum.PushNow });
            preferences.Tiers.Add(new DeliveryTierPreference { Tier = InboxTierEnum.Problem, Mode = DeliveryModeEnum.PushNow });
            preferences.Tiers.Add(new DeliveryTierPreference { Tier = InboxTierEnum.Notice, Mode = DeliveryModeEnum.HeldForBrief });
            return preferences;
        }

        /// <summary>
        /// A webhook for the on-call chat.
        /// </summary>
        public static NotificationEndpoint Endpoint()
        {
            return new NotificationEndpoint { Id = "nep_1", TenantId = "ten_default", Name = "On-call chat", Url = "https://chat.example.com/hooks/1", Events = new List<string> { "mission.failed", "wake.attention" }, MinSeverity = NotificationEventSeverityEnum.Warning };
        }

        /// <summary>
        /// One delivery to the webhook.
        /// </summary>
        /// <param name="state">How it went.</param>
        public static NotificationDelivery Delivery(NotificationDeliveryStateEnum state)
        {
            bool failed = state == NotificationDeliveryStateEnum.Failed;
            return new NotificationDelivery { Id = failed ? "ndl_1" : "ndl_2", TenantId = "ten_default", EndpointId = "nep_1", EventName = "mission.failed", Severity = NotificationEventSeverityEnum.Warning, SubjectType = "mission", SubjectId = "msn_fix", State = state, Attempts = failed ? 6 : 1, StatusCode = failed ? 503 : 200, Error = failed ? "The receiver answered 503." : null, Payload = "{}", CreatedUtc = DateTime.UtcNow.AddMinutes(-10) };
        }

        /// <summary>
        /// A JSON array of records.
        /// </summary>
        /// <param name="records">Records.</param>
        public static string List(params object[] records)
        {
            return "[" + String.Join(",", records.Select(r => ArmadaJson.Serialize(r))) + "]";
        }

        private static string[] Lists()
        {
            return new[]
            {
                "/api/v1/standing-orders/enumerate", "/api/v1/wakes/enumerate", "/api/v1/triggers/enumerate", "/api/v1/triggers/trg_1/fires/enumerate", "/api/v1/standing-orders/sor_1/revisions/enumerate", "/api/v1/reports/enumerate",
                Employee + "/inbox/enumerate", "/api/v1/notification-endpoints/enumerate", "/api/v1/notification-endpoints/nep_1/deliveries/enumerate"
            };
        }
    }
}
