namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.33: the employee census behind the organization gauges, on the configured provider, and what the gauges show.
    /// </summary>
    public sealed class EmployeeCensusDatabaseSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.EmployeeCensus";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("empty_database", "With no employees the census is empty and every gauge value is zero", TestTags.Positive, EmptyDatabaseAsync),
                Case("counts_depth_and_spans", "Every tenant is counted, and retired employees are in neither the depth nor the spans", TestTags.Positive, CountsDepthAndSpansAsync),
                Case("refresh_is_spaced", "A second refresh inside the interval does not read the database", TestTags.Positive, RefreshIsSpacedAsync),
                Case("gauges_carry_no_names", "The gauges carry status and kind from fixed lists, with zeros for empty groups", TestTags.Positive, GaugesCarryNoNamesAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employee census and organization gauges (AG-1.33)", cases);
        }

        private static async Task EmptyDatabaseAsync(EmployeeFixture fx)
        {
            EmployeeCensus census = await fx.Db.Employees.ReadCensusAsync();
            AssertEqual(0, census.Groups.Count, "groups");
            AssertEqual(0, census.Spans.Count, "spans");
            AssertEqual(0L, census.Depth, "depth");
            List<MetricMeasurement> seen = Observe(() => OrganizationTelemetry.Publish(census));
            AssertEqual(12, seen.Count(m => m.Name == "armada.employees.count" && m.Value == 0), "three statuses by four kinds, all zero");
            AssertEqual(0.0, seen.Single(m => m.Name == "armada.org.depth").Value, "depth gauge");
        }

        private static async Task CountsDepthAndSpansAsync(EmployeeFixture fx)
        {
            await BuildOrganizationsAsync(fx);
            EmployeeCensus census = await fx.Db.Employees.ReadCensusAsync();
            AssertEqual(7L, census.Groups.Sum(g => g.Employees), "every employee of both tenants, the retired one included");
            AssertEqual(1L, Count(census, EmployeeStatusEnum.Active, OrganizationTelemetry.ExecutiveKind), "an office makes an executive, with or without reports");
            AssertEqual(2L, Count(census, EmployeeStatusEnum.Active, OrganizationTelemetry.ManagerKind), "managers");
            AssertEqual(1L, Count(census, EmployeeStatusEnum.Active, OrganizationTelemetry.RemoteKind), "remote");
            AssertEqual(1L, Count(census, EmployeeStatusEnum.Frozen, OrganizationTelemetry.ContributorKind), "frozen contributor");
            AssertEqual(1L, Count(census, EmployeeStatusEnum.Retired, OrganizationTelemetry.ContributorKind), "retired");
            AssertEqual(1L, Count(census, EmployeeStatusEnum.Active, OrganizationTelemetry.ContributorKind), "contributor");
            AssertEqual(2L, census.Depth, "levels below the root of the deepest tree");
            AssertEqual("1x2,2x1", String.Join(",", census.Spans.Select(s => s.DirectReports + "x" + s.Managers)), "two managers with one report and one with two");
        }

        private static async Task RefreshIsSpacedAsync(EmployeeFixture fx)
        {
            OrganizationTelemetry telemetry = new OrganizationTelemetry(fx.Db);
            DateTime now = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
            AssertTrue(await telemetry.RefreshAsync(now), "the first refresh reads");
            AssertFalse(await telemetry.RefreshAsync(now.Add(OrganizationTelemetry.RefreshInterval).AddSeconds(-1)), "inside the interval");
            AssertTrue(await telemetry.RefreshAsync(now.Add(OrganizationTelemetry.RefreshInterval)), "after the interval");
            AssertTrue(await telemetry.RefreshAsync(now.AddDays(-1)), "a clock set back does not stop it");
            AssertThrows<ArgumentNullException>(() => new OrganizationTelemetry(null!), "null database");
            AssertThrows<ArgumentNullException>(() => OrganizationTelemetry.Publish(null!), "null census");
        }

        private static async Task GaugesCarryNoNamesAsync(EmployeeFixture fx)
        {
            await BuildOrganizationsAsync(fx);
            EmployeeCensus census = await fx.Db.Employees.ReadCensusAsync();
            List<MetricMeasurement> seen = Observe(() => OrganizationTelemetry.Publish(census));
            List<MetricMeasurement> counts = seen.Where(m => m.Name == "armada.employees.count").ToList();
            AssertEqual(12, counts.Count, "three statuses by four kinds");
            AssertEqual(7.0, counts.Sum(m => m.Value), "employees");
            string[] kinds = { "executive", "manager", "contributor", "remote" };
            foreach (MetricMeasurement count in counts)
            {
                AssertEqual(2, count.Tags.Count, "labels");
                AssertTrue(Enum.TryParse(count.Tags["status"], out EmployeeStatusEnum _), "status " + count.Tags["status"]);
                AssertTrue(kinds.Contains(count.Tags["kind"]), "kind " + count.Tags["kind"]);
            }

            AssertEqual(2.0, seen.Single(m => m.Name == "armada.org.depth").Value, "depth");
            List<MetricMeasurement> spans = seen.Where(m => m.Name == "armada.org.span").ToList();
            AssertEqual("1,1,2", String.Join(",", spans.Select(m => m.Value).OrderBy(v => v)), "one value per manager");
            AssertTrue(spans.All(m => m.Tags.Count == 0), "no labels on the span");
        }

        // Tenant A: an executive over a manager and a remote peer, a frozen worker under the manager, a retired worker that was
        // under it. Tenant B: a manager over one contributor.
        private static async Task BuildOrganizationsAsync(EmployeeFixture fx)
        {
            Employee executive = await AddAsync(fx, EmployeeFixture.TenantA, "Chief", null, e => e.HasOffice = true);
            Employee manager = await AddAsync(fx, EmployeeFixture.TenantA, "Lead", executive, null);
            await AddAsync(fx, EmployeeFixture.TenantA, "Peer", executive, e => e.RuntimeKind = EmployeeRuntimeKindEnum.Remote);
            await AddAsync(fx, EmployeeFixture.TenantA, "Frozen worker", manager, e => e.Status = EmployeeStatusEnum.Frozen);
            await AddAsync(fx, EmployeeFixture.TenantA, "Retired worker", manager, e => e.Status = EmployeeStatusEnum.Retired);
            Employee other = await AddAsync(fx, EmployeeFixture.TenantB, "Lead", null, null);
            await AddAsync(fx, EmployeeFixture.TenantB, "Worker", other, null);
        }

        private static Task<Employee> AddAsync(EmployeeFixture fx, string tenantId, string name, Employee? manager, Action<Employee>? change)
        {
            Employee employee = new Employee(name, "employee.worker") { TenantId = tenantId, ParentEmployeeId = manager?.Id };
            change?.Invoke(employee);
            return fx.Db.Employees.CreateAsync(employee, new EmployeeRevision(employee, EmployeeRevisionOriginEnum.Upgrade), null);
        }

        private static long Count(EmployeeCensus census, EmployeeStatusEnum status, string kind)
        {
            return census.Groups.Where(g => g.Status == status && OrganizationTelemetry.KindOf(g) == kind).Sum(g => g.Employees);
        }

        private static List<MetricMeasurement> Observe(Action publish)
        {
            // Measurements arrive on the thread that makes them, so those of a server left running by another suite are told apart.
            int thread = Environment.CurrentManagedThreadId;
            List<MetricMeasurement> seen = new List<MetricMeasurement>();
            using (MeterListener listener = new MeterListener())
            {
                listener.InstrumentPublished = (instrument, current) =>
                {
                    if (instrument.Meter.Name == ArmadaMetrics.MeterName && (instrument.Name == "armada.employees.count" || instrument.Name.StartsWith("armada.org.", StringComparison.Ordinal)))
                        current.EnableMeasurementEvents(instrument);
                };
                listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) => { if (Environment.CurrentManagedThreadId == thread) seen.Add(new MetricMeasurement(instrument.Name, value, tags)); });
                listener.Start();
                publish();
                listener.RecordObservableInstruments();
            }

            return seen;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
