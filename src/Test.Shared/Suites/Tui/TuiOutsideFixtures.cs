namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A stubbed server with employees that are open to the outside, a peer, a remote employee, tasks and secrets (AG-4.27).
    /// </summary>
    internal static class TuiOutsideFixtures
    {
        /// <summary>
        /// Where the remote agent is.
        /// </summary>
        public const string RemoteAddress = "https://agents.example.com/a2a/reviewer";

        /// <summary>
        /// The server.
        /// </summary>
        /// <param name="regular">Whether the signed-in person is no administrator.</param>
        public static StubHttpHandler Server(bool regular = false)
        {
            StubHttpHandler stub = regular ? TuiEntityFixtures.RegularUserServer() : TuiEntityFixtures.Server();
            Employee[] employees = new[] { Closed(), Open(), Remote() };
            stub.Page("/api/v1/employees/enumerate", "[" + String.Join(",", employees.Select(e => ArmadaJson.Serialize(e))) + "]");
            stub.Json("GET", "/api/v1/directory", TuiEntityFixtures.Page(employees.Select(e => ArmadaJson.Serialize(new DirectoryEntry { EmployeeId = e.Id, Name = e.Name, Title = e.Title, Duties = e.Duties, Reach = new DirectoryReach { Text = "Through Lead, its manager" } })).ToArray()));
            foreach (Employee employee in employees)
            {
                string path = "/api/v1/employees/" + employee.Id;
                stub.Json("GET", path, ArmadaJson.Serialize(employee));
                stub.Json("PUT", path + "/exposure", ArmadaJson.Serialize(employee));
                stub.Json("GET", path + "/agent-card", ArmadaJson.Serialize(Card(employee)));
                stub.Page(path + "/revisions/enumerate", "[]");
                stub.Page(path + "/authority/enumerate", "[]");
            }

            stub.Page("/api/v1/trials/enumerate", "[]");
            stub.Page("/api/v1/a2a/peers/enumerate", "[" + ArmadaJson.Serialize(Peer()) + "]");
            stub.Json("GET", "/api/v1/a2a/peers/per_1", ArmadaJson.Serialize(Peer()));
            stub.Json("PUT", "/api/v1/a2a/peers/per_1", ArmadaJson.Serialize(Peer()));
            stub.Json("DELETE", "/api/v1/a2a/peers/per_1", ArmadaJson.Serialize(Peer()));
            stub.Json("POST", "/api/v1/a2a/peers", ArmadaJson.Serialize(new A2APeerRegistration { Peer = Peer(), Credential = "peer_once_only" }));
            stub.Json("GET", "/api/v1/remote-employees/emp_remote", ArmadaJson.Serialize(RemoteRecord()));
            foreach (string act in new[] { "refresh", "accept-card", "hire" }) stub.Json("POST", "/api/v1/remote-employees/emp_remote/" + act, ArmadaJson.Serialize(RemoteRecord()));
            stub.Json("POST", "/api/v1/remote-employees", ArmadaJson.Serialize(RemoteRecord()));
            stub.Page("/api/v1/agent-tasks/enumerate", "[" + ArmadaJson.Serialize(Task(AgentTaskStateEnum.Working)) + "]");
            stub.Json("POST", "/api/v1/agent-tasks", ArmadaJson.Serialize(Task(AgentTaskStateEnum.Submitted)));
            stub.Json("GET", "/api/v1/agent-tasks/tsk_1", ArmadaJson.Serialize(Detail(AgentTaskStateEnum.Working)));
            stub.Json("POST", "/api/v1/agent-tasks/tsk_1/cancel", ArmadaJson.Serialize(Task(AgentTaskStateEnum.Canceled)));
            stub.Page("/api/v1/secrets/enumerate", "[" + ArmadaJson.Serialize(Secret()) + "]");
            stub.Json("GET", "/api/v1/secrets/sec_1", ArmadaJson.Serialize(Secret()));
            stub.Json("PUT", "/api/v1/secrets/sec_1", ArmadaJson.Serialize(Secret()));
            stub.Json("DELETE", "/api/v1/secrets/sec_1", "{}");
            stub.Json("POST", "/api/v1/secrets", ArmadaJson.Serialize(Secret()));
            stub.Json("POST", "/api/v1/secrets/sec_1/reveal", ArmadaJson.Serialize(new RevealedSecret { RevealId = "rvl_2", SecretId = "sec_1", Name = "partner-token", Value = "value-of-the-secret" }));
            stub.Page("/api/v1/reveals/enumerate", "[" + ArmadaJson.Serialize(new Reveal { Id = "rvl_1", SubjectKind = Reveal.SecretKind, SubjectId = "sec_1", RevealedByUserId = "usr_admin", Reason = "Moving the partner to a new host", CreatedUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc) })
                + "," + ArmadaJson.Serialize(new Reveal { Id = "rvl_0", SubjectId = "crd_9", RevealedByUserId = "usr_admin", Reason = "Another thing" }) + "]");
            stub.Json("GET", "/api/v1/credentials", TuiEntityFixtures.Page("{\"Id\":\"crd_1\",\"Name\":\"Deploy bot\",\"UserId\":\"usr_admin\",\"TenantId\":\"ten_default\",\"Active\":true}"));
            stub.Json("GET", "/api/v1/users", TuiEntityFixtures.Page("{\"Id\":\"usr_admin\",\"TenantId\":\"ten_default\",\"Email\":\"admin@armada\"}"));
            string keys = "[" + ArmadaJson.Serialize(Key("ask_2", A2ASigningKeyStateEnum.Active)) + "," + ArmadaJson.Serialize(Key("ask_1", A2ASigningKeyStateEnum.Previous)) + "]";
            stub.Json("GET", "/api/v1/a2a/signing-keys", keys);
            stub.Json("POST", "/api/v1/a2a/signing-keys/rotate", keys);
            return stub;
        }

        /// <summary>
        /// An employee that nobody outside reaches.
        /// </summary>
        public static Employee Closed()
        {
            return new Employee("Reviewer", "employee.worker") { Id = "emp_closed", TenantId = "ten_default", Title = "Code reviewer", Duties = new List<DutyEnum> { DutyEnum.Judge } };
        }

        /// <summary>
        /// An employee the tenant's callers reach.
        /// </summary>
        public static Employee Open()
        {
            return new Employee("Researcher", "employee.worker") { Id = "emp_open", TenantId = "ten_default", Title = "Answers questions", Duties = new List<DutyEnum> { DutyEnum.Record }, Exposure = EmployeeExposureEnum.Tenant };
        }

        /// <summary>
        /// An employee that runs somewhere else.
        /// </summary>
        public static Employee Remote()
        {
            return new Employee("Partner Reviewer", "employee.worker") { Id = "emp_remote", TenantId = "ten_default", Title = "Reviews for the partner", RuntimeKind = EmployeeRuntimeKindEnum.Remote, Duties = new List<DutyEnum> { DutyEnum.Judge } };
        }

        /// <summary>
        /// The remote employee with its agent.
        /// </summary>
        public static RemoteEmployee RemoteRecord()
        {
            return new RemoteEmployee
            {
                Employee = Remote(),
                Agent = new RemoteAgent { EmployeeId = "emp_remote", Endpoint = RemoteAddress, State = RemoteAgentStateEnum.Available, CardJson = "{\"name\":\"Partner Reviewer\"}", CardSigned = true, CardVerified = true, CardFetchedUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc), CredentialSecretId = "sec_1", AcceptedUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc) }
            };
        }

        /// <summary>
        /// A peer whose scope covers one open and one closed employee.
        /// </summary>
        public static A2APeer Peer()
        {
            return new A2APeer { Id = "per_1", TenantId = "ten_default", Name = "Northwind agents", Description = "The agents of our partner", Employees = new List<string> { "emp_open" }, Duties = new List<DutyEnum> { DutyEnum.Judge }, TasksPerHour = 60, TasksAtOnce = 5, TasksPerDay = 500, State = A2APeerStateEnum.Active, CredentialPreview = "****only", CreatedByUserId = "usr_admin" };
        }

        /// <summary>
        /// A task of a peer.
        /// </summary>
        /// <param name="state">Where it stands.</param>
        public static AgentTask Task(AgentTaskStateEnum state)
        {
            return new AgentTask { Id = "tsk_1", TenantId = "ten_default", Title = "Compare the two proposals", Instructions = "Say which one costs less.", State = state, Kind = AgentTaskKindEnum.Question, CallerKind = AgentTaskCallerKindEnum.Peer, EmployeeId = "emp_open", LineageId = "lin_1", VoyageId = "vyg_1", MissionId = "msn_1" };
        }

        /// <summary>
        /// The task with its steps.
        /// </summary>
        /// <param name="state">Where it stands.</param>
        public static AgentTaskDetail Detail(AgentTaskStateEnum state)
        {
            AgentTaskDetail detail = new AgentTaskDetail { Task = Task(state) };
            detail.Events.Add(new AgentTaskEvent { Id = "tev_1", TaskId = "tsk_1", Sequence = 1, State = AgentTaskStateEnum.Submitted, Kind = AgentTaskEventKindEnum.State, Text = "Received." });
            detail.Events.Add(new AgentTaskEvent { Id = "tev_2", TaskId = "tsk_1", Sequence = 2, State = state, Kind = AgentTaskEventKindEnum.State, Text = "Reading both." });
            detail.Events.Add(new AgentTaskEvent { Id = "tev_3", TaskId = "tsk_1", Sequence = 3, State = state, Kind = AgentTaskEventKindEnum.Artifact, Text = "Cost table", Payload = "{\"rows\":12}" });
            return detail;
        }

        /// <summary>
        /// A secret that one token may show.
        /// </summary>
        public static Secret Secret()
        {
            Secret secret = new Secret { Id = "sec_1", TenantId = "ten_default", Name = "partner-token", Description = "Opens the partner's agent", HasValue = true, ValuePreview = "****oken", ValueSetByUserId = "usr_admin", CreatedByUserId = "usr_admin", ValueSetUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc) };
            secret.RevealScopes = new List<SecretRevealScope> { new SecretRevealScope { CredentialId = "crd_1", SecretId = "sec_1", ScopedByUserId = "usr_admin", ScopedUtc = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc) } };
            return secret;
        }

        /// <summary>
        /// The form on top.
        /// </summary>
        /// <param name="host">Host.</param>
        public static FormModal Form(TuiTestHost host)
        {
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top is FormModal), "form\n" + host.Screen());
            return (FormModal)host.App.Modals.Top!;
        }

        /// <summary>
        /// A field of a form by its label.
        /// </summary>
        /// <typeparam name="T">Field type.</typeparam>
        /// <param name="form">Form.</param>
        /// <param name="label">English label.</param>
        public static T Field<T>(FormModal form, string label) where T : class
        {
            return (form.Form.Rows.First(r => r.Label == label).Field as T) ?? throw new AssertionException("field " + label);
        }

        /// <summary>
        /// The text of the confirmation or the value on top, without the line breaks of the screen.
        /// </summary>
        /// <param name="host">Host.</param>
        public static string Flat(TuiTestHost host)
        {
            if (host.App.Modals.Top is ConfirmDialog confirm) return confirm.Message.Replace("\n", " ");
            return host.Screen();
        }

        private static AgentCardDetail Card(Employee employee)
        {
            AgentCardDetail detail = new AgentCardDetail { Handle = employee.Name.ToLowerInvariant(), Exposure = employee.Exposure };
            detail.Card.Name = employee.Name;
            detail.Card.Description = "Reads changes and says what is wrong with them.";
            detail.Card.Skills.Add(new AgentCardSkill { Id = "review", Name = "Review code" });
            detail.Card.SupportedInterfaces.Add(new AgentCardInterface { Url = "https://armada.example.com/a2a/ten_default/" + employee.Name.ToLowerInvariant() });
            return detail;
        }

        private static A2ASigningKey Key(string id, A2ASigningKeyStateEnum state)
        {
            return new A2ASigningKey { Id = id, TenantId = "ten_default", PublicJwk = "{\"kty\":\"EC\",\"kid\":\"" + id + "\"}", State = state, CreatedByUserId = "usr_admin", ValidUntilUtc = state == A2ASigningKeyStateEnum.Previous ? new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc) : null };
        }
    }
}
