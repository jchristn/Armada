namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Escalations, disputes and a running mission on one database, with a clock a test moves. Vp manages Director, who manages
    /// Builder. All three run turns.
    /// </summary>
    internal sealed class EscalationRig : IDisposable
    {
        internal AuthorityFixture Fx { get; private set; } = null!;

        internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

        internal ArmadaSettings Settings { get; } = new ArmadaSettings();

        internal LoggingModule Logging { get; } = LocalLogging.Create(true);

        internal DateTime Now { get; set; } = DateTime.UtcNow;

        internal StallTestFixture Run { get; private set; } = null!;

        internal RecordingManagementTurns Turns { get; private set; } = null!;

        internal LoopGuard Guard { get; private set; } = null!;

        internal ManagerEscalationService Escalations { get; private set; } = null!;

        internal DisputeService Disputes { get; private set; } = null!;

        internal List<Escalation> Reached { get; } = new List<Escalation>();

        internal List<EscalationChange> Changes { get; } = new List<EscalationChange>();

        internal static async Task<EscalationRig> CreateAsync()
        {
            EscalationRig rig = new EscalationRig();
            rig.Logging.Settings.EnableConsole = false;
            rig.Fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            foreach (Employee employee in new[] { rig.Fx.Vp, rig.Fx.Director, rig.Fx.Builder }) await rig.ManageAsync(employee).ConfigureAwait(false);
            rig.Run = await StallTestFixture.CreateAsync(rig.Db, rig.Settings, DateTime.UtcNow).ConfigureAwait(false);
            rig.Run.Admiral.WaitingMissions.UtcNow = () => rig.Now;
            rig.Turns = new RecordingManagementTurns(rig.Db);
            rig.Run.Admiral.Waiting.Turns = rig.Turns;
            rig.Restart();
            return rig;
        }

        /// <summary>
        /// New services on the same database, as a restarted Admiral has.
        /// </summary>
        internal void Restart()
        {
            Guard = new LineageContext(Db, Settings, Logging, () => Now).Guard;
            Escalations = new ManagerEscalationService(Db, Run.Admiral.Waiting, Guard, Logging, () => Now) { Turns = Turns, OnReachedPerson = e => { lock (Reached) Reached.Add(e); }, OnChanged = c => { lock (Changes) Changes.Add(c); } };
            Disputes = new DisputeService(Db, Guard, Logging, () => Now) { Turns = Turns };
        }

        /// <summary>
        /// Let an employee run turns.
        /// </summary>
        internal async Task ManageAsync(Employee employee)
        {
            Employee stored = (await Db.Employees.ReadAsync(employee.Id).ConfigureAwait(false))!;
            if (!stored.Duties.Contains(DutyEnum.Manage)) stored.Duties.Add(DutyEnum.Manage);
            await Db.Employees.UpdateAsync(stored, null, null).ConfigureAwait(false);
            employee.Duties = stored.Duties;
        }

        /// <summary>
        /// The caller of Builder's running mission.
        /// </summary>
        internal async Task<AuthContext> MissionAsync()
        {
            Mission mission = (await Db.Missions.ReadAsync(Run.Mission.Id).ConfigureAwait(false))!;
            mission.TenantId = EmployeeFixture.TenantA;
            mission.UserId = Fx.Admin.UserId;
            mission.EmployeeId = Fx.Builder.Id;
            await Db.Missions.UpdateAsync(mission).ConfigureAwait(false);
            AuthContext run = Fx.RunOf(Fx.Builder);
            run.MissionId = mission.Id;
            return run;
        }

        internal async Task<MissionStatusEnum> StatusAsync()
        {
            return (await Db.Missions.ReadAsync(Run.Mission.Id).ConfigureAwait(false))!.Status;
        }

        internal Task<bool> UntilAsync(MissionStatusEnum status)
        {
            return AskTestHarness.WaitUntilAsync(async () => await StatusAsync().ConfigureAwait(false) == status, 20000);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Fx.Dispose();
        }
    }
}
