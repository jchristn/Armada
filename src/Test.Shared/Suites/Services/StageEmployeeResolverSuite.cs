namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.12: who does a stage. An assignment comes before the employee the stage names, which comes before the built-in
    /// employee for the duty.
    /// </summary>
    public sealed class StageEmployeeResolverSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.StageEmployeeResolver";
        private static readonly Employee _Assigned = Of("Assigned", DutyEnum.Build);
        private static readonly Employee _Stage = Of("Stage", DutyEnum.Test);
        private static readonly Employee _BuiltIn = Of("Built in", DutyEnum.Judge);

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            Row(cases, "assignment_wins", new StageEmployeeFacts { AssignedName = "Assigned", Assigned = _Assigned, AssignedDuty = DutyEnum.Build, StageEmployee = _Stage, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.Assignment, "Assigned", DutyEnum.Build);
            Row(cases, "assigned_name_stands_for_a_duty", new StageEmployeeFacts { AssignedName = "Judge", AssignedDuty = DutyEnum.Judge, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.BuiltIn, "Built in", DutyEnum.Judge);
            Row(cases, "assigned_name_unknown", new StageEmployeeFacts { AssignedName = "Nobody", AssignedDuty = DutyEnum.Build, StageEmployee = _Stage }, StageEmployeeSourceEnum.None, "Nobody", DutyEnum.Build);
            Row(cases, "assigned_duty", new StageEmployeeFacts { AssignedDuty = DutyEnum.Judge, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.BuiltIn, "Built in", DutyEnum.Judge);
            Row(cases, "stage_names_the_employee", new StageEmployeeFacts { StageName = "Stage", StageEmployee = _Stage, StageDuty = DutyEnum.Test, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.Stage, "Stage", DutyEnum.Test);
            Row(cases, "stage_falls_back_to_the_duty", new StageEmployeeFacts { StageName = "Gone", StageDuty = DutyEnum.Judge, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.BuiltIn, "Built in", DutyEnum.Judge);
            Row(cases, "stage_name_unknown", new StageEmployeeFacts { StageName = "Gone", StageDuty = DutyEnum.Judge }, StageEmployeeSourceEnum.None, "Gone", DutyEnum.Judge);
            Row(cases, "nothing_named", new StageEmployeeFacts(), StageEmployeeSourceEnum.None, null, null);
            cases.Add(new TestCaseDescriptor(_Suite, "stored_employees", "Stored employees: an id and a name resolve, a retired stage employee gives way to the built-in one, and a retired, unknown or unfit assignment is refused", StoredAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }));
            return new TestSuiteDescriptor(_Suite, "Who does a stage (AG-1.12)", cases);
        }

        private static async Task StoredAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("stageemployee", token: ct);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging);
            await db.InitializeAsync(ct);
            StageEmployeeResolver resolver = new StageEmployeeResolver(db);
            Employee builtIn = await db.Employees.CreateAsync(new Employee("Judge", "employee.judge") { IsBuiltIn = true, Duties = new List<DutyEnum> { DutyEnum.Judge } }, ct);
            Employee own = await db.Employees.CreateAsync(new Employee("Strict Judge", "employee.judge") { Duties = new List<DutyEnum> { DutyEnum.Judge } }, ct);
            PipelineStage stage = new PipelineStage(1, "Strict Judge") { EmployeeId = own.Id, Duty = DutyEnum.Judge };

            AssertEqual(own.Id, (await ResolveAsync(resolver, own.Id, null, null, ct)).Employee!.Id, "by id");
            AssertEqual(own.Id, (await ResolveAsync(resolver, " Strict Judge ", null, null, ct)).Employee!.Id, "by name");
            AssertEqual(own.Id, (await ResolveAsync(resolver, null, null, stage, ct)).Employee!.Id, "by the stage");
            AssertEqual(builtIn.Id, (await ResolveAsync(resolver, null, DutyEnum.Judge, stage, ct)).Employee!.Id, "an assigned duty comes before the stage");
            await RefusedAsync(resolver, "emp_missing", null, "was not found", ct);
            await RefusedAsync(resolver, own.Id, DutyEnum.Build, "does not have the duty Build", ct);

            own.Status = EmployeeStatusEnum.Retired;
            await EmployeeStore.UpdateAsync(db.Employees, own, ct);
            AssertEqual(builtIn.Id, (await ResolveAsync(resolver, null, null, stage, ct)).Employee!.Id, "a retired stage employee gives way");
            await RefusedAsync(resolver, own.Id, null, "is retired", ct);
        }

        private static Task<StageEmployeeResolution> ResolveAsync(StageEmployeeResolver resolver, string? employee, DutyEnum? duty, PipelineStage? stage, CancellationToken ct)
        {
            return resolver.ResolveAsync(new StageEmployeeRequest { TenantId = Constants.DefaultTenantId, Employee = employee, Duty = duty, Stage = stage }, ct);
        }

        private static async Task RefusedAsync(StageEmployeeResolver resolver, string employee, DutyEnum? duty, string expected, CancellationToken ct)
        {
            try
            {
                await ResolveAsync(resolver, employee, duty, null, ct);
            }
            catch (ArgumentException ex)
            {
                AssertContains(expected, ex.Message);
                return;
            }

            AssertTrue(false, "refused: " + expected);
        }

        private static Employee Of(string name, DutyEnum duty)
        {
            return new Employee(name, "employee.worker") { Duties = new List<DutyEnum> { duty } };
        }

        private static void Row(List<TestCaseDescriptor> cases, string id, StageEmployeeFacts facts, StageEmployeeSourceEnum source, string? name, DutyEnum? duty)
        {
            cases.Add(new TestCaseDescriptor(_Suite, id, "Rule: " + id.Replace('_', ' '), ct =>
            {
                StageEmployeeResolution resolution = StageEmployeeResolver.Decide(facts);
                AssertEqual(source, resolution.Source);
                AssertEqual(name, resolution.EmployeeName);
                AssertEqual(duty, resolution.Duty);
                AssertTrue(resolution.Explanation.StartsWith(name ?? "Nobody", StringComparison.Ordinal), resolution.Explanation);
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive }));
        }
    }
}
