namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An employee's memory through the real server (AG-5.18): write, list, read, change with a version, pin, delete, the
    /// refusal codes in the answer, and the 1.x memory routes that keep showing tenant memories only.
    /// </summary>
    public sealed class EmployeeMemoryApiSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.EmployeeMemory";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "notes_round_trip", "A note is written, listed, changed at its version, refused when stale, and deleted",
                    (CancellationToken ct) => RoundTripAsync(), new List<string> { TestTags.EndToEnd })
            };
            return new TestSuiteDescriptor(SuiteId, "Employee memory API", cases);
        }

        private async Task RoundTripAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-memory", true);
            using HttpClient a = admin.CreateClient(fx.BaseUrl);
            Employee manager = await HireAsync(a, "Lead", null);
            Employee report = await HireAsync(a, "Report", manager.Id);
            string root = "/api/v1/employees/" + report.Id + "/memory";

            HttpResponseMessage created = await a.PostAsync(root, JsonHelper.ToJsonContent(new { Key = "lint", Summary = "Lint first", Content = "Run the linter before committing", Pinned = true }));
            AssertStatusCode(HttpStatusCode.Created, created);
            Memory note = await JsonHelper.DeserializeAsync<Memory>(created);
            AssertEqual(MemoryScopeEnum.Employee, note.MemoryScope);
            AssertEqual(report.Id, note.EmployeeId);
            AssertEqual(admin.UserId, note.WrittenByUserId);
            AssertTrue(note.Pinned);

            Memory team = await JsonHelper.DeserializeAsync<Memory>(await a.PostAsync("/api/v1/employees/" + manager.Id + "/memory", JsonHelper.ToJsonContent(new { MemoryScope = "Team", Content = "Release on Thursdays" })));
            AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync(root, JsonHelper.ToJsonContent(new { MemoryScope = "Team", Content = "x" })), "a report has no team");

            EnumerationResult<Memory> own = await JsonHelper.DeserializeAsync<EnumerationResult<Memory>>(await a.GetAsync(root));
            AssertEqual(note.Id, String.Join(",", own.Objects.Select(m => m.Id)));
            EnumerationResult<Memory> reads = await JsonHelper.DeserializeAsync<EnumerationResult<Memory>>(await a.GetAsync(root + "?reads=true"));
            AssertEqual(2L, reads.TotalRecords, "with reads, the manager's team note too");
            EnumerationResult<Memory> pinned = await JsonHelper.DeserializeAsync<EnumerationResult<Memory>>(await a.GetAsync(root + "?reads=true&pinned=true"));
            AssertEqual(note.Id, String.Join(",", pinned.Objects.Select(m => m.Id)));

            AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/employees/" + manager.Id + "/memory/" + note.Id), "a note is read under its owner");
            HttpResponseMessage stale = await a.PutAsync(root + "/" + note.Id, JsonHelper.ToJsonContent(new { Content = "changed", ExpectedVersion = note.Version + 3 }));
            AssertStatusCode(HttpStatusCode.Conflict, stale);
            string body = await stale.Content.ReadAsStringAsync();
            AssertContains("MemoryVersionConflict", body);
            AssertStatusCode(HttpStatusCode.BadRequest, await a.PutAsync(root + "/" + note.Id, JsonHelper.ToJsonContent(new { Content = "changed" })), "the version is required");
            HttpResponseMessage changed = await a.PutAsync(root + "/" + note.Id, JsonHelper.ToJsonContent(new { Content = "changed", ExpectedVersion = note.Version, Pinned = false }));
            AssertStatusCode(HttpStatusCode.OK, changed);
            Memory after = await JsonHelper.DeserializeAsync<Memory>(changed);
            AssertEqual(note.Version + 1, after.Version);
            AssertFalse(after.Pinned);

            EnumerationResult<Memory> legacy = await JsonHelper.DeserializeAsync<EnumerationResult<Memory>>(await a.PostAsync("/api/v1/memories/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 100 })));
            AssertFalse(legacy.Objects.Any(m => m.Id == note.Id || m.Id == team.Id), "the 1.x routes show tenant memories only");
            AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/memories/" + note.Id));

            AssertStatusCode(HttpStatusCode.NoContent, await a.DeleteAsync(root + "/" + note.Id));
            AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync(root + "/" + note.Id));
        }

        private static async Task<Employee> HireAsync(HttpClient client, string name, string? parentId)
        {
            HttpResponseMessage hired = await client.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = name + " " + Guid.NewGuid().ToString("N").Substring(0, 6), PromptTemplateName = "employee.worker", ParentEmployeeId = parentId }));
            AssertTrue(hired.IsSuccessStatusCode, "hire " + name + ": " + await hired.Content.ReadAsStringAsync());
            return await JsonHelper.DeserializeAsync<Employee>(hired);
        }
    }
}
