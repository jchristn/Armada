namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using SyslogLogging;

    /// <summary>
    /// An organization whose employees consult and write to each other: VP over Director over Builder, VP over Peer over
    /// PeerBuilder, and Other alone. Answering turns run on <see cref="Runner"/> and what is filed lands in <see cref="Turns"/>.
    /// </summary>
    public sealed class ContactFixture : IDisposable
    {
        /// <summary>
        /// The organization.
        /// </summary>
        public AuthorityFixture Fx { get; }

        /// <summary>
        /// The database.
        /// </summary>
        public DatabaseDriver Db => Fx.Db;

        /// <summary>
        /// Settings, with the guards.
        /// </summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings();

        /// <summary>
        /// A quiet log.
        /// </summary>
        public LoggingModule Logging { get; } = LocalLogging.Create(true);

        /// <summary>
        /// Guards, freezes and lineages.
        /// </summary>
        public LineageContext Lineages { get; }

        /// <summary>
        /// What was filed in an inbox.
        /// </summary>
        public RecordingManagementTurns Turns { get; }

        /// <summary>
        /// The captain of every answering turn.
        /// </summary>
        public StubAskTurnRunner Runner { get; } = new StubAskTurnRunner { Reply = "The answer is 42." };

        /// <summary>
        /// Consults.
        /// </summary>
        public ConsultService Consults { get; private set; }

        /// <summary>
        /// Messages.
        /// </summary>
        public AgentMessageService Messages { get; }

        /// <summary>
        /// A second manager under the VP.
        /// </summary>
        public Employee Peer { get; private set; } = null!;

        /// <summary>
        /// A report of <see cref="Peer"/>.
        /// </summary>
        public Employee PeerBuilder { get; private set; } = null!;

        private readonly AgentTaskService _Tasks;

        private ContactFixture(AuthorityFixture fx)
        {
            Fx = fx;
            Logging.Settings.EnableConsole = false;
            StubGitService git = new StubGitService();
            DockService docks = new DockService(Logging, fx.Db, Settings, git);
            CaptainService captains = new CaptainService(Logging, fx.Db, Settings, git, docks);
            MissionService missions = new MissionService(Logging, fx.Db, Settings, docks, captains);
            AdmiralService admiral = new AdmiralService(Logging, fx.Db, Settings, captains, missions, new VoyageService(Logging, fx.Db), docks);
            Lineages = new LineageContext(fx.Db, Settings, Logging);
            Turns = new RecordingManagementTurns(fx.Db);
            _Tasks = new AgentTaskService(fx.Db, fx.Authority, Lineages, admiral, Logging) { Turns = Turns };
            Consults = NewConsults(null);
            Messages = new AgentMessageService(fx.Db, Lineages, Logging) { Turns = Turns };
            Lineages.Guard.Threads = Messages;
        }

        /// <summary>
        /// Create it on the database under test.
        /// </summary>
        /// <param name="captain">Whether a Claude Code captain may run the answering turns.</param>
        /// <returns>The fixture.</returns>
        public static async Task<ContactFixture> CreateAsync(bool captain = true)
        {
            ContactFixture fx = new ContactFixture(await AuthorityFixture.CreateAsync().ConfigureAwait(false));
            fx.Peer = await fx.Fx.Employees.HireAsync(fx.Fx.Admin, "Peer", fx.Fx.Vp).ConfigureAwait(false);
            fx.PeerBuilder = await fx.Fx.Employees.HireAsync(fx.Fx.Admin, "PeerBuilder", fx.Peer).ConfigureAwait(false);
            if (captain) await fx.CaptainAsync("answering", AgentRuntimeEnum.ClaudeCode).ConfigureAwait(false);
            return fx;
        }

        /// <summary>
        /// Create a captain of the tenant that skips every permission prompt by default.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="runtime">Runtime.</param>
        /// <returns>The captain.</returns>
        public Task<Captain> CaptainAsync(string name, AgentRuntimeEnum runtime)
        {
            return Db.Captains.CreateAsync(new Captain(name, runtime) { TenantId = EmployeeFixture.TenantA, MaxConcurrency = 4, CliPermissionPolicy = CliPermissionPolicyEnum.Bypass });
        }

        /// <summary>
        /// Replace <see cref="Consults"/> with a service whose consult time is short.
        /// </summary>
        /// <param name="timeLimit">The consult time.</param>
        public void LimitConsultsTo(TimeSpan timeLimit)
        {
            Consults = NewConsults(timeLimit);
        }

        /// <summary>
        /// Ask as an employee.
        /// </summary>
        /// <param name="asker">Who asks.</param>
        /// <param name="employee">Whom.</param>
        /// <param name="turnId">The turn the asker runs in, if one.</param>
        /// <returns>The answer.</returns>
        public Task<ConsultAnswer> AskAsync(Employee asker, string employee, string? turnId = null)
        {
            AuthContext run = Fx.RunOf(asker);
            run.TurnId = turnId;
            return Consults.AskAsync(run, new ConsultRequest { Employee = employee, Question = "What is the answer?" });
        }

        /// <summary>
        /// Send as an employee.
        /// </summary>
        /// <param name="sender">Who sends.</param>
        /// <param name="to">To whom, or null to answer a thread.</param>
        /// <param name="threadId">The thread, or null for a new one.</param>
        /// <param name="turnId">The turn the sender runs in, if one.</param>
        /// <returns>The message.</returns>
        public Task<AgentMessage> SendAsync(Employee sender, string? to, string? threadId = null, string? turnId = null)
        {
            AuthContext run = Fx.RunOf(sender);
            run.TurnId = turnId;
            MessageSendRequest request = new MessageSendRequest { MessageThreadId = threadId, Body = "The build is green." };
            if (to != null) request.To = new System.Collections.Generic.List<string> { to };
            return Messages.SendAsync(run, request);
        }

        /// <summary>
        /// Run something that has to be refused.
        /// </summary>
        /// <typeparam name="TException">How.</typeparam>
        /// <param name="action">What to run.</param>
        /// <returns>The refusal.</returns>
        /// <exception cref="AssertionException">Thrown when it is not refused.</exception>
        public static async Task<TException> RefusedAsync<TException>(Func<Task> action) where TException : Exception
        {
            ArgumentNullException.ThrowIfNull(action);
            try { await action().ConfigureAwait(false); }
            catch (TException ex) { return ex; }
            throw new AssertionException("expected " + typeof(TException).Name);
        }

        /// <summary>
        /// Wait until a consult is over.
        /// </summary>
        /// <param name="id">The consult.</param>
        /// <returns>The consult.</returns>
        public async Task<Consult> WaitForEndAsync(string id)
        {
            DateTime until = DateTime.UtcNow.AddSeconds(30);
            while (true)
            {
                Consult consult = (await Db.Consults.ReadAsync(id).ConfigureAwait(false))!;
                if (consult.CompletedUtc != null) return consult;
                if (DateTime.UtcNow > until) throw new AssertionException("consult " + id + " is still " + consult.State);
                await Task.Delay(20).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Fx.Dispose();
        }

        private ConsultService NewConsults(TimeSpan? timeLimit)
        {
            return new ConsultService(Db, Lineages, _Tasks, Logging, timeLimit)
            {
                Answerers = new ConsultTurns(Db, Runner, new StubTurnDispatcher(Db), null, null, Lineages, Settings, Logging),
                Turns = Turns,
                Wait = _ => TimeSpan.FromSeconds(20)
            };
        }
    }
}
