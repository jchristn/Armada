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
    /// Armada.Client contract against a live server for an employee's memory (AG-5.1, AG-5.21).
    /// </summary>
    public sealed class ClientContractMemorySuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractMemory";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "employee_notes", "A person writes, lists, reads, changes at its version, pins and deletes an employee's note", NotesAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: employee memory", cases: cases);
        }

        private static async Task NotesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee manager = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Memory lead " + ClientContract.Suffix() }))!;
            Employee report = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Memory report " + ClientContract.Suffix(), ParentEmployeeId = manager.Id }))!;
            Memory note = (await c.Memories.CreateEmployeeNoteAsync(report.Id, new MemoryNoteRequest { Key = "lint", Content = "Run the linter first" }))!;
            AssertStartsWith("mem_", note.Id, "id prefix");
            AssertEqual(MemoryScopeEnum.Employee, note.MemoryScope);
            Memory team = (await c.Memories.CreateEmployeeNoteAsync(manager.Id, new MemoryNoteRequest { MemoryScope = MemoryScopeEnum.Team, Content = "Release on Thursdays", Pinned = true }))!;

            AssertEqual(note.Id, (await c.Memories.ListEmployeeAsync(report.Id))!.Objects.Single().Id, "its own notes");
            EnumerationResult<Memory> reads = (await c.Memories.ListEmployeeAsync(report.Id, new EmployeeMemoryEnumerateRequest { Reads = true, Pinned = true }))!;
            AssertEqual(team.Id, reads.Objects.Single().Id, "what it reads, pinned");
            AssertEqual("Run the linter first", (await c.Memories.GetEmployeeNoteAsync(report.Id, note.Id))!.Content);

            Memory pinned = (await c.Memories.UpdateEmployeeNoteAsync(report.Id, note.Id, new MemoryNoteRequest { Pinned = true, ExpectedVersion = note.Version }))!;
            AssertTrue(pinned.Pinned);
            ArmadaApiException stale = await ClientContract.ExpectErrorAsync(() => c.Memories.UpdateEmployeeNoteAsync(report.Id, note.Id, new MemoryNoteRequest { Content = "late", ExpectedVersion = note.Version }), "stale", 409, 409);
            AssertEqual("MemoryVersionConflict", stale.Code);

            await c.Memories.DeleteEmployeeNoteAsync(report.Id, note.Id);
            await ClientContract.ExpectErrorAsync(() => c.Memories.GetEmployeeNoteAsync(report.Id, note.Id), "deleted", 404, 404);
            await c.Memories.DeleteEmployeeNoteAsync(manager.Id, team.Id);
        }
    }
}
