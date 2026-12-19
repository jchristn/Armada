namespace Test.Shared.Suites.Client
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for moving, retiring and restoring employees, retunes, locks and trials
    /// (AG-3.3, AG-3.6, AG-3.7).
    /// </summary>
    public sealed class ClientContractTreeSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractTree";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "move_retire_restore", "An employee is moved, retired and restored, each previewed first", TreeAsync),
                ClientContract.Case(Suite, this, "retune_locks_trials", "A retune is previewed and made, fields are locked and unlocked, trials and evaluation sets are listed", RetuneAsync),
                ClientContract.Case(Suite, this, "envelopes_and_fit", "An envelope is set and read, a plan is previewed against it, and the target of an unknown plan's slice is 404", EnvelopesAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: tree operations and retunes", cases: cases);
        }

        private static async Task TreeAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee manager = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tree manager " + suffix }))!;
            Employee report = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tree report " + suffix }))!;
            MovePreview preview = (await c.Employees.PreviewMoveAsync(report.Id, new MoveRequest { ManagerId = manager.Id }))!;
            AssertEqual(manager.Id, preview.ToManagerId, "preview names the new manager");
            TreeOperationResult moved = (await c.Employees.MoveAsync(report.Id, new MoveRequest { ManagerId = manager.Id, Reason = "contract" }))!;
            AssertEqual(manager.Id, moved.Employee!.ParentEmployeeId, "moved");
            RetirePreview retire = (await c.Employees.PreviewRetireTreeAsync(report.Id, new RetireRequest { Reason = "contract" }))!;
            AssertEqual(report.Id, retire.EmployeeId);
            TreeOperationResult retired = (await c.Employees.RetireWithReasonAsync(report.Id, new RetireRequest { Reason = "contract" }))!;
            AssertEqual(TreeOperationKindEnum.Retire, retired.Kind);
            TreeOperationResult restored = (await c.Employees.RestoreAsync(report.Id, new RestoreRequest { ManagerId = manager.Id, Reason = "contract" }))!;
            AssertEqual(TreeOperationKindEnum.Restore, restored.Kind);
            AssertEqual(manager.Id, restored.Employee!.ParentEmployeeId, "restored under the manager");
        }

        private static async Task EnvelopesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Sliced " + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
            await c.Envelopes.SetAsync(employee.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, MaxFiles = 3 });
            AssertEqual(3, (await c.Envelopes.ReadAsync(employee.Id))!.Configured.Single().MaxFiles);
            ArchitectPlan plan = PlanFitHarness.PlanOf(9);
            plan.Missions[0].Employee = employee.Name;
            AssertEqual(SliceFitResultEnum.TooLarge, (await c.Envelopes.PreviewFitAsync(new PlanFitPreviewRequest { Plan = plan }))!.Result);
            await ClientContract.ExpectErrorAsync(() => c.Envelopes.ReadFitAsync("msn_missing"), "unknown plan", 404, 404);
            await ClientContract.ExpectErrorAsync(() => c.Envelopes.SetSliceTargetAsync("msn_missing", 1, new SliceTargetRequest { Tier = CaptainTierEnum.Economy }), "unknown plan", 404, 404);
        }

        private static async Task RetuneAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string suffix = ClientContract.Suffix();
            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Retuned " + suffix, Duties = new List<DutyEnum> { DutyEnum.Build } }))!;
            RetunePreview preview = (await c.Retune.PreviewAsync(employee.Id, new RetuneRequest { Instructions = "Run the tests first.", Reason = "contract" }))!;
            AssertEqual(employee.Id, preview.EmployeeId);
            RetuneResult retuned = (await c.Retune.RetuneAsync(employee.Id, new RetuneRequest
            {
                Instructions = "Run the tests first.", Reason = "contract", Trial = new RetuneTrialOptions { SharePercent = 100, WindowMissions = 1 }
            }))!;
            RetuneTrial trial = retuned.Trial!;
            AssertEqual(trial.Id, (await c.Retune.GetTrialAsync(trial.Id))!.Id, "read");
            AssertTrue((await c.Retune.EnumerateTrialsAsync(new TrialEnumerateRequest { EmployeeId = employee.Id }))!.Objects.Any(t => t.Id == trial.Id), "listed");
            AssertEqual(RetuneTrialStateEnum.Stopped, (await c.Retune.StopTrialAsync(trial.Id, new TrialStopRequest { Reason = "contract" }))!.State);
            string refused = "";
            try
            {
                await c.Retune.StartTrialAsync(employee.Id, new TrialStartRequest
                {
                    RevisionNumber = trial.RevisionNumber, Options = new RetuneTrialOptions { SharePercent = 100, WindowMissions = 1 }, Reason = "contract"
                });
            }
            catch (ArmadaApiException e)
            {
                refused = e.Message;
            }

            AssertContains("Only a draft is tried", refused, "a stopped trial's revision is rolled back");

            AssertTrue((await c.Retune.GetLocksAsync(employee.Id))!.LockableFields.Count > 0, "lockable fields");
            string field = (await c.Retune.GetLocksAsync(employee.Id))!.LockableFields.First();
            AssertTrue((await c.Retune.LockAsync(employee.Id, new EmployeeLockRequest { Fields = new List<string> { field }, Reason = "contract" }))!.Locks.Count > 0, "locked");
            AssertEqual(0, (await c.Retune.UnlockAsync(employee.Id, new List<string> { field }))!.Locks.Count(l => l.Field == field), "unlocked");

            string pack = "contract-pack-" + suffix;
            AssertEqual(pack, (await c.Retune.ApproveEvaluationSetAsync(pack, new EvaluationSetApprovalRequest { Reason = "contract" }))!.PackId);
            AssertTrue((await c.Retune.ListEvaluationSetsAsync())!.Any(a => a.PackId == pack), "listed");
            await c.Retune.WithdrawEvaluationSetAsync(pack);
            AssertFalse((await c.Retune.ListEvaluationSetsAsync())!.Any(a => a.PackId == pack), "withdrawn");
        }
    }
}
