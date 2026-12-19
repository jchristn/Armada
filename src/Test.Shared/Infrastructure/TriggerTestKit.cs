namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Triggers;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Triggers on a test database with a settable clock, a real secret store and recording wakes and turns. Nothing leaves
    /// the process.
    /// </summary>
    public sealed class TriggerTestKit : IDisposable
    {
        /// <summary>
        /// The employees, tenants and people.
        /// </summary>
        public EmployeeFixture Employees { get; }

        /// <summary>
        /// The database.
        /// </summary>
        public DatabaseDriver Db => Employees.Db;

        /// <summary>
        /// The clock.
        /// </summary>
        public SettableTimeProvider Clock { get; } = new SettableTimeProvider();

        /// <summary>
        /// Settings.
        /// </summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings();

        /// <summary>
        /// The secret store.
        /// </summary>
        public SecretStore Secrets { get; }

        /// <summary>
        /// The receiver.
        /// </summary>
        public TriggerReceiver Receiver { get; }

        /// <summary>
        /// The dispatcher.
        /// </summary>
        public TriggerDispatcher Dispatcher { get; }

        /// <summary>
        /// The service.
        /// </summary>
        public TriggerService Triggers { get; }

        /// <summary>
        /// Wakes asked for.
        /// </summary>
        public RecordingWakeScheduler Wakes { get; } = new RecordingWakeScheduler();

        /// <summary>
        /// Notes filed.
        /// </summary>
        public RecordingManagementTurns Turns { get; }

        /// <summary>
        /// The executive the triggers run as, in tenant A.
        /// </summary>
        public Employee Executive { get; private set; } = new Employee();

        private TriggerTestKit(EmployeeFixture employees)
        {
            Employees = employees;
            Turns = new RecordingManagementTurns(employees.Db);
            Secrets = new SecretStore(employees.Db, new SecretProtector(new MasterKeyProvider(null, "triggers", Path.Combine(TestTemp.NewDirectory("triggers"), "master.key"))));
            TriggerIntake intake = new TriggerIntake(employees.Db, new ObjectiveService(employees.Db));
            Receiver = new TriggerReceiver(employees.Db, Secrets, Settings, new TriggerRateLimiter(Clock), intake, Clock);
            Dispatcher = new TriggerDispatcher(employees.Db, Clock)
            {
                Wakes = Wakes,
                Turns = Turns,
                Authority = new AuthorityService(employees.Db) { AuthorityLimit = new TriggerAuthorityLimit(employees.Db) },
                Lineages = new LineageContext(employees.Db, Settings, new LoggingModule { Settings = { EnableConsole = false } })
            };
            Triggers = new TriggerService(employees.Db, Secrets, Settings, Receiver, Dispatcher, intake);
        }

        /// <summary>
        /// Create the kit and hire the executive.
        /// </summary>
        /// <returns>The kit.</returns>
        public static async Task<TriggerTestKit> CreateAsync()
        {
            TriggerTestKit kit = new TriggerTestKit(await EmployeeFixture.CreateAsync().ConfigureAwait(false));
            UserMaster admin = (await kit.Db.Users.ReadByIdAsync(kit.Employees.AdminA.UserId!).ConfigureAwait(false))!;
            admin.IsTenantAdmin = true;
            await kit.Db.Users.UpdateAsync(admin).ConfigureAwait(false);
            kit.Executive = await kit.Employees.HireAsync(kit.Employees.AdminA, "Intake Exec").ConfigureAwait(false);
            return kit;
        }

        /// <summary>
        /// Give the executive an authority of a kind, over every vessel.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>The item.</returns>
        public Task<AuthorityItem> GrantAsync(AuthorityKindEnum kind)
        {
            return Db.AuthorityItems.CreateAsync(new AuthorityItem
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = Executive.Id, Kind = kind, GrantedByUserId = Employees.AdminA.UserId!,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) }
            });
        }

        /// <summary>
        /// Give an employee of tenant A a standing order.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>The order.</returns>
        public Task<StandingOrder> OrderAsync(Employee employee)
        {
            StandingOrder order = new StandingOrder
            {
                TenantId = EmployeeFixture.TenantA, EmployeeId = employee.Id, State = StandingOrderStateEnum.Active, Definition = new StandingOrderDefinition { Objective = "Keep deploys healthy" }
            };
            return Db.StandingOrders.CreateAsync(order, new StandingOrderRevision { StandingOrderId = order.Id, TenantId = EmployeeFixture.TenantA });
        }

        /// <summary>
        /// Create a trigger as tenant A's admin.
        /// </summary>
        /// <param name="request">The trigger; Employee defaults to the executive.</param>
        /// <returns>The trigger and its secret.</returns>
        public async Task<TriggerWriteResult> CreateAsync(TriggerWriteRequest request)
        {
            request.Employee ??= Executive.Id;
            return await Triggers.CreateAsync(Employees.AdminA, request).ConfigureAwait(false);
        }

        /// <summary>
        /// A webhook delivery signed now.
        /// </summary>
        /// <param name="secret">Signing secret.</param>
        /// <param name="body">Body.</param>
        /// <param name="skew">How far from the clock the signed time is.</param>
        /// <returns>The delivery.</returns>
        public TriggerInbound Signed(string secret, string body, TimeSpan skew = default)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            long t = Clock.GetUtcNow().Add(skew).ToUnixTimeSeconds();
            return new TriggerInbound { Body = bytes, ArmadaSignature = TriggerSignature.SignArmada(secret, t, bytes) };
        }

        /// <summary>
        /// A GitHub delivery signed as GitHub signs.
        /// </summary>
        /// <param name="secret">Webhook secret.</param>
        /// <param name="eventName">X-GitHub-Event.</param>
        /// <param name="body">Body.</param>
        /// <param name="deliveryId">X-GitHub-Delivery.</param>
        /// <returns>The delivery.</returns>
        public static TriggerInbound GitHub(string secret, string eventName, string body, string deliveryId)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body);
            return new TriggerInbound { Body = bytes, GitHubSignature = TriggerSignature.SignGitHub(secret, bytes), GitHubEvent = eventName, GitHubDelivery = deliveryId };
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Employees.Dispose();
        }
    }
}
