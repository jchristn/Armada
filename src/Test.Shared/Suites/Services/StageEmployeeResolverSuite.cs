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
        private static readonly Employee _Nearest = Of("Nearest", DutyEnum.Test);
        private static readonly Employee _Shared = Of("Shared", DutyEnum.Test);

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
            Row(cases, "nearest_below_the_dispatcher", new StageEmployeeFacts { StageName = "Test", StageDuty = DutyEnum.Test, Nearest = _Nearest, Shared = _Shared, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.Subtree, "Nearest", DutyEnum.Test);
            Row(cases, "shared_with_the_duty", new StageEmployeeFacts { StageName = "Test", StageDuty = DutyEnum.Test, Shared = _Shared, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.Shared, "Shared", DutyEnum.Test);
            Row(cases, "stage_employee_before_nearest", new StageEmployeeFacts { StageName = "Stage", StageEmployee = _Stage, StageDuty = DutyEnum.Test, Nearest = _Nearest }, StageEmployeeSourceEnum.Stage, "Stage", DutyEnum.Test);
            Row(cases, "assigned_duty_goes_to_the_nearest", new StageEmployeeFacts { AssignedDuty = DutyEnum.Test, Nearest = _Nearest, BuiltIn = _BuiltIn }, StageEmployeeSourceEnum.Subtree, "Nearest", DutyEnum.Test);
            Row(cases, "assignment_before_nearest", new StageEmployeeFacts { AssignedName = "Assigned", Assigned = _Assigned, AssignedDuty = DutyEnum.Build, Nearest = _Nearest }, StageEmployeeSourceEnum.Assignment, "Assigned", DutyEnum.Build);
            cases.Add(new TestCaseDescriptor(_Suite, "remote_only_when_named", "AG-11.1: a remote employee is never chosen by duty, only when a pipeline or a mission names it", RemoteIsNamedAsync, tags: new List<string> { TestTags.Negative, TestTags.Database }));
            cases.Add(new TestCaseDescriptor(_Suite, "nearest_in_the_organization", "AG-3.14: with an employee dispatching, the nearest employee below it with the duty does the stage, by levels and then name; else a shared one; executives, built-in and retired employees are passed over; without a dispatcher nothing changes", NearestAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }));
            cases.Add(new TestCaseDescriptor(_Suite, "stored_employees", "Stored employees: an id and a name resolve, a retired stage employee gives way to the built-in one, and a retired, unknown or unfit assignment is refused", StoredAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }));
            cases.Add(new TestCaseDescriptor(_Suite, "duty_without_a_built_in", "AG-6.13: a Research or Triage stage goes to a shared employee with the duty, also when a person dispatches, and is refused with a code when nobody has it", NoBuiltInAsync, tags: new List<string> { TestTags.Negative, TestTags.Database }));
            return new TestSuiteDescriptor(_Suite, "Who does a stage (AG-1.12, AG-3.14)", cases);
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
            PipelineStage general = new PipelineStage(1, "Strict Judge") { EmployeeId = own.Id, Duty = DutyEnum.General };
            AssertEqual(DutyEnum.Judge, (await ResolveAsync(resolver, null, null, general, ct)).Duty, "a stage stored as General before its duty was asked for takes the employee's");
            Employee both = await StoreAsync(db, "Both", DutyEnum.Judge, null, ct, e => e.Duties.Add(DutyEnum.General));
            AssertEqual(DutyEnum.General, (await ResolveAsync(resolver, null, null, new PipelineStage(1, "Both") { EmployeeId = both.Id, Duty = DutyEnum.General }, ct)).Duty, "one that has General keeps it");
            await RefusedAsync(resolver, "emp_missing", null, "was not found", ct);
            await RefusedAsync(resolver, own.Id, DutyEnum.Build, "does not have the duty Build", ct);

            own.Status = EmployeeStatusEnum.Retired;
            await EmployeeStore.UpdateAsync(db.Employees, own, ct);
            AssertEqual(builtIn.Id, (await ResolveAsync(resolver, null, null, stage, ct)).Employee!.Id, "a retired stage employee gives way");
            await RefusedAsync(resolver, own.Id, null, "is retired", ct);
        }

        private static async Task NoBuiltInAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("stagenobuiltin", token: ct);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging);
            await db.InitializeAsync(ct);
            StageEmployeeResolver resolver = new StageEmployeeResolver(db);
            Employee head = await StoreAsync(db, "Head", DutyEnum.General, null, ct, e => e.HasOffice = true);
            foreach (DutyEnum duty in new[] { DutyEnum.Research, DutyEnum.Triage })
            {
                PipelineStage stage = new PipelineStage(1, duty.ToString()) { Duty = duty };
                Employee own = await StoreAsync(db, "Own " + duty, duty, null, ct);
                foreach (Func<Task<StageEmployeeResolution>> ask in new Func<Task<StageEmployeeResolution>>[]
                {
                    () => ResolveAsync(resolver, null, duty, null, ct), () => ResolveAsync(resolver, null, null, stage, ct), () => DispatchAsync(resolver, head.Id, stage, ct)
                })
                {
                    NoEmployeeForDutyException? refused = null;
                    try { await ask(); }
                    catch (NoEmployeeForDutyException ex) { refused = ex; }
                    AssertEqual(duty, refused?.Duty, "one that is neither shared nor below the dispatcher is not chosen");
                }

                AssertEqual(own.Id, (await ResolveAsync(resolver, own.Id, duty, null, ct)).Employee!.Id, "it can be named");
                Employee shared = await StoreAsync(db, "Shared " + duty, duty, null, ct, e => e.Shared = true);
                StageEmployeeResolution found = await ResolveAsync(resolver, null, null, stage, ct);
                AssertEqual(StageEmployeeSourceEnum.Shared, found.Source, found.Explanation);
                AssertEqual(shared.Id, found.Employee!.Id, "a person's stage");
                AssertEqual(shared.Id, (await ResolveAsync(resolver, null, duty, null, ct)).Employee!.Id, "a person's mission");
                AssertEqual(shared.Id, (await DispatchAsync(resolver, head.Id, stage, ct)).Employee!.Id, "an executive's stage");
            }
        }

        private static async Task NearestAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("stagenearest", token: ct);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging);
            await db.InitializeAsync(ct);
            StageEmployeeResolver resolver = new StageEmployeeResolver(db);
            Employee builtIn = await StoreAsync(db, "Tester", DutyEnum.Test, null, ct, e => e.IsBuiltIn = true);
            Employee head = await StoreAsync(db, "Head", DutyEnum.General, null, ct, e => e.HasOffice = true);
            Employee lead = await StoreAsync(db, "Lead", DutyEnum.General, head.Id, ct);
            Employee deep = await StoreAsync(db, "Deep Tester", DutyEnum.Test, lead.Id, ct);
            await StoreAsync(db, "Office Tester", DutyEnum.Test, head.Id, ct, e => e.HasOffice = true);
            Employee shared = await StoreAsync(db, "Shared Tester", DutyEnum.Test, null, ct, e => e.Shared = true);
            PipelineStage stage = new PipelineStage(1, "Tester") { Duty = DutyEnum.Test };

            StageEmployeeResolution none = await ResolveAsync(resolver, null, null, stage, ct);
            AssertEqual(builtIn.Id, none.Employee!.Id, "without a dispatcher the built-in employee does it");
            StageEmployeeResolution nearest = await DispatchAsync(resolver, head.Id, stage, ct);
            AssertEqual(StageEmployeeSourceEnum.Subtree, nearest.Source, nearest.Explanation);
            AssertEqual(deep.Id, nearest.Employee!.Id, "an executive below is passed over; the one two levels down does it");
            AssertContains("2 levels below Head", nearest.Explanation);

            await StoreAsync(db, "Near Tester", DutyEnum.Test, head.Id, ct);
            Employee alsoNear = await StoreAsync(db, "Another Tester", DutyEnum.Test, head.Id, ct);
            nearest = await DispatchAsync(resolver, head.Id, stage, ct);
            AssertEqual(alsoNear.Id, nearest.Employee!.Id, "one level beats two, and the name breaks the tie");
            AssertContains("ahead of 1 as near", nearest.Explanation);

            StageEmployeeResolution fromLead = await DispatchAsync(resolver, lead.Id, stage, ct);
            AssertEqual(deep.Id, fromLead.Employee!.Id, "the subtree is that of the dispatcher");
            StageEmployeeResolution fromDeep = await DispatchAsync(resolver, deep.Id, stage, ct);
            AssertEqual(StageEmployeeSourceEnum.Shared, fromDeep.Source, fromDeep.Explanation);
            AssertEqual(shared.Id, fromDeep.Employee!.Id, "nobody below: a shared employee with the duty");

            shared.Status = EmployeeStatusEnum.Retired;
            await EmployeeStore.UpdateAsync(db.Employees, shared, ct);
            AssertEqual(builtIn.Id, (await DispatchAsync(resolver, deep.Id, stage, ct)).Employee!.Id, "a retired shared employee is passed over");
        }

        private static async Task RemoteIsNamedAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("stageremote", token: ct);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, logging);
            await db.InitializeAsync(ct);
            StageEmployeeResolver resolver = new StageEmployeeResolver(db);
            Employee builtIn = await StoreAsync(db, "Judge", DutyEnum.Judge, null, ct, e => e.IsBuiltIn = true);
            Employee head = await StoreAsync(db, "Head", DutyEnum.General, null, ct, e => e.HasOffice = true);
            Employee below = await StoreAsync(db, "Outside Judge", DutyEnum.Judge, head.Id, ct, e => e.RuntimeKind = EmployeeRuntimeKindEnum.Remote);
            await StoreAsync(db, "Shared Outside Judge", DutyEnum.Judge, null, ct, e => { e.RuntimeKind = EmployeeRuntimeKindEnum.Remote; e.Shared = true; });
            await StoreAsync(db, "Shared Outside Researcher", DutyEnum.Research, null, ct, e => { e.RuntimeKind = EmployeeRuntimeKindEnum.Remote; e.Shared = true; });

            PipelineStage byDuty = new PipelineStage(1, "Judge") { Duty = DutyEnum.Judge };
            AssertEqual(builtIn.Id, (await DispatchAsync(resolver, head.Id, byDuty, ct)).Employee!.Id, "neither the one below nor the shared one is chosen by duty");
            NoEmployeeForDutyException? refused = null;
            try { await ResolveAsync(resolver, null, DutyEnum.Research, null, ct); }
            catch (NoEmployeeForDutyException ex) { refused = ex; }
            AssertNotNull(refused, "nor where no built-in employee can do it");

            AssertEqual(below.Id, (await DispatchAsync(resolver, head.Id, new PipelineStage(1, below.Name) { EmployeeId = below.Id, Duty = DutyEnum.Judge }, ct)).Employee!.Id, "a pipeline names it");
            AssertEqual(below.Id, (await ResolveAsync(resolver, below.Id, null, null, ct)).Employee!.Id, "a mission names it");
        }

        private static Task<StageEmployeeResolution> DispatchAsync(StageEmployeeResolver resolver, string dispatcherId, PipelineStage stage, CancellationToken ct)
        {
            return resolver.ResolveAsync(new StageEmployeeRequest { TenantId = Constants.DefaultTenantId, Stage = stage, DispatchingEmployeeId = dispatcherId }, ct);
        }

        private static Task<Employee> StoreAsync(DatabaseDriver db, string name, DutyEnum duty, string? parentId, CancellationToken ct, Action<Employee>? configure = null)
        {
            Employee employee = new Employee(name, "employee.worker") { TenantId = Constants.DefaultTenantId, ParentEmployeeId = parentId, Duties = new List<DutyEnum> { duty } };
            configure?.Invoke(employee);
            return db.Employees.CreateAsync(employee, ct);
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
