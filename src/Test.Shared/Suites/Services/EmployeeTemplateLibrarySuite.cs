namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hiring;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Employee templates and the library of role templates (AG-3.2).
    /// </summary>
    public sealed class EmployeeTemplateLibrarySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.EmployeeTemplateLibrary";

        private static readonly string[] _Managing = { "ceo", "cto", "cfo", "chief-product-officer", "vp-engineering", "engineering-manager", "technical-program-manager" };

        private static readonly string[] _NotCode =
        {
            "account-executive", "sales-engineer", "growth-marketing-manager", "product-marketing-manager", "technical-support-engineer", "customer-success-manager",
            "developer-relations", "data-analyst", "compliance-officer", "legal-counsel"
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Pure("library_holds_the_31_roles", "The 31 role files ship as the library, each read, each after the role it reports to", TestTags.Positive, LibraryHoldsTheRoles),
                Pure("duties_follow_the_plan", "Managing roles hold Manage and Converse, and the roles whose work is not code hold no Build", TestTags.Positive, DutiesFollowThePlan),
                Pure("files_keep_the_role_text", "Each file in examples/employee-templates is the role file with only the Armada duties added to its front matter", TestTags.Positive, FilesKeepTheText),
                Pure("import_names_the_bad_line", "A role file that cannot be read is refused with the line that is wrong", TestTags.Negative, ImportNamesTheLine),
                Case("built_ins_come_first", "A new tenant lists the built-in employees alone, and they cannot change", TestTags.Positive, BuiltInsFirstAsync),
                Case("library_import_and_crud", "A tenant admin adds a library role, imports a file, writes, changes and removes templates; names stay unique", TestTags.Positive, CrudAsync),
                Case("only_admins_write_and_tenants_are_apart", "A user reads but cannot write, and another tenant sees none of it", TestTags.Negative, AccessAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employee templates (AG-3.2)", cases);
        }

        private static void LibraryHoldsTheRoles()
        {
            IReadOnlyList<EmployeeTemplateLibraryEntry> entries = EmployeeTemplateLibrary.Entries;
            AssertEqual(31, entries.Count, "library entries");
            AssertEqual(31, entries.Select(e => e.Name).Distinct().Count(), "distinct names");
            Dictionary<string, int> order = entries.ToDictionary(e => e.Name, e => e.Order);
            foreach (EmployeeTemplateLibraryEntry entry in entries)
            {
                AssertTrue(entry.Duties.Count + entry.PlannedDuties.Count > 0, entry.Name + " has duties");
                if (entry.ReportsTo != null && order.TryGetValue(entry.ReportsTo, out int manager)) AssertTrue(manager < entry.Order, entry.Name + " comes after " + entry.ReportsTo);
                EmployeeTemplateLibraryEntry? full = EmployeeTemplateLibrary.Find(entry.Name);
                AssertTrue(full != null && !String.IsNullOrEmpty(full.Markdown), entry.Name + " has its file");
            }

            AssertEqual("ceo", entries[0].Name, "the company starts at the top");
            AssertEqual(null, EmployeeTemplateLibrary.Find("nobody"));
        }

        private static void DutiesFollowThePlan()
        {
            foreach (string name in _Managing)
            {
                EmployeeTemplateLibraryEntry entry = EmployeeTemplateLibrary.Find(name)!;
                AssertTrue(entry.Duties.Contains(DutyEnum.Manage) && entry.Duties.Contains(DutyEnum.Converse), name + " manages and converses");
            }

            foreach (string name in _NotCode)
            {
                EmployeeTemplateLibraryEntry entry = EmployeeTemplateLibrary.Find(name)!;
                AssertFalse(entry.Duties.Contains(DutyEnum.Build), name + " writes no code");
            }

            EmployeeTemplateLibraryEntry pm = EmployeeTemplateLibrary.Find("product-manager")!;
            AssertTrue(pm.Duties.Contains(DutyEnum.Plan) && pm.Duties.Contains(DutyEnum.Specify), "the product manager plans and specifies");
            AssertTrue(EmployeeTemplateLibrary.Find("qa-engineer")!.Duties.SequenceEqual(new[] { DutyEnum.Test, DutyEnum.Judge }), "QA tests and judges");
        }

        private static void FilesKeepTheText()
        {
            string folder = Path.Combine(DashboardSource.RepoRoot(), "examples", "employee-templates");
            string[] files = Directory.GetFiles(folder, "*.md");
            AssertEqual(31, files.Length, "files");
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                EmployeeTemplateLibraryEntry entry = EmployeeTemplateLibrary.Find(Path.GetFileNameWithoutExtension(file))!;
                AssertEqual(text, entry.Markdown, Path.GetFileName(file) + " is embedded as it is");
                string newline = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
                string[] lines = text.Split(newline);
                AssertEqual("---", lines[0]);
                AssertTrue(lines[1].StartsWith("# Added for Armada (AG-3.2)", StringComparison.Ordinal), file + " marks what Armada added");
                AssertEqual("duties:", lines[2]);
                int index = 3;
                while (lines[index].StartsWith("  - ", StringComparison.Ordinal)) index++;
                AssertTrue(lines[index].StartsWith("role: ", StringComparison.Ordinal), Path.GetFileName(file) + ": the role file follows unchanged");
            }
        }

        private static void ImportNamesTheLine()
        {
            ThrowsContaining<ArgumentException>(() => EmployeeTemplateMarkdown.Parse("---\nrole: Juggler\nduties:\n  - Juggle\n---\nBody"), "Line 3");
            ThrowsContaining<ArgumentException>(() => EmployeeTemplateMarkdown.Parse("---\nrole: Juggler\n---\nBody"), "duties");
            ThrowsContaining<ArgumentException>(() => EmployeeTemplateMarkdown.Parse("role: Juggler"), "Line 1");
            ThrowsContaining<ArgumentException>(() => EmployeeTemplateMarkdown.Parse("---\nrole: Juggler\nduties: [Build]\nsuggested_tier: Huge\n---\n"), "Line 4");
            EmployeeTemplate parsed = EmployeeTemplateMarkdown.Parse("---\nrole: Release Captain\nduties: [Build, Release]\nreports_to: cto\nsuggested_tier: Premium\nsuggested_skills:\n  - git\n---\n# Release Captain\n\n> Ships it.\n\nThe body.");
            AssertEqual("release-captain", parsed.Name);
            AssertEqual("cto", parsed.ReportsTo);
            AssertEqual("Ships it.", parsed.Description);
            AssertTrue(parsed.Duties.SequenceEqual(new[] { DutyEnum.Build, DutyEnum.Release }), "both duties are read");
            AssertEqual(CaptainTierEnum.Premium, parsed.SuggestedRouting.Single().MinimumTier);
            AssertTrue(parsed.Instructions!.EndsWith("The body.", StringComparison.Ordinal), "the body is the instructions");
        }

        private static async Task BuiltInsFirstAsync(EmployeeFixture fx)
        {
            EmployeeTemplateService templates = new EmployeeTemplateService(fx.Db);
            EnumerationResult<EmployeeTemplate> page = await templates.EnumerateAsync(fx.AdminA, new EmployeeTemplateEnumerateRequest { MaxResults = 100 });
            AssertEqual(EmployeeSeedService.Staff.Count, (int)page.TotalRecords, "a new tenant lists the built-in employees alone");
            AssertTrue(page.Objects.All(t => t.Source == EmployeeTemplateSourceEnum.BuiltIn), "all built in");
            EmployeeTemplate builder = page.Objects.Single(t => t.Duties.SequenceEqual(new[] { DutyEnum.Build }));
            ThrowsContaining<ArgumentException>(() => templates.UpdateAsync(fx.AdminA, builder.Id, new EmployeeTemplateRequest { Title = "x" }).GetAwaiter().GetResult(), "built-in");
            ThrowsContaining<ArgumentException>(() => templates.DeleteAsync(fx.AdminA, builder.Id).GetAwaiter().GetResult(), "built-in");
            EnumerationResult<EmployeeTemplateLibraryEntry> library = await templates.EnumerateLibraryAsync(fx.AdminA, new EnumerationQuery { MaxResults = 100 });
            AssertEqual(31L, library.TotalRecords);
            AssertFalse(library.Objects.Any(e => e.Added), "nothing added yet");
        }

        private static async Task CrudAsync(EmployeeFixture fx)
        {
            EmployeeTemplateService templates = new EmployeeTemplateService(fx.Db);
            EmployeeTemplate added = await templates.ImportAsync(fx.AdminA, new EmployeeTemplateImportRequest { LibraryName = "software-engineer" });
            AssertEqual(EmployeeTemplateSourceEnum.Library, added.Source);
            AssertEqual("software-engineer", added.LibraryName);
            AssertTrue(added.Duties.SequenceEqual(new[] { DutyEnum.Build, DutyEnum.Test }), "duties from the file");
            AssertTrue((await templates.ReadLibraryAsync(fx.AdminA, "software-engineer"))!.Added, "marked as added");
            ThrowsContaining<DuplicateEntityException>(() => templates.ImportAsync(fx.AdminA, new EmployeeTemplateImportRequest { LibraryName = "software-engineer" }).GetAwaiter().GetResult(), "");

            EmployeeTemplate imported = await templates.ImportAsync(fx.AdminA, new EmployeeTemplateImportRequest { Markdown = "---\nrole: Release Captain\nduties: [Build]\n---\nShip it." });
            AssertEqual(EmployeeTemplateSourceEnum.Imported, imported.Source);
            EmployeeTemplate written = await templates.CreateAsync(fx.AdminA, new EmployeeTemplateRequest { Name = "Reviewer", Title = "Reviewer", Duties = new List<DutyEnum> { DutyEnum.Judge } });
            AssertEqual("reviewer", written.Name);
            EmployeeTemplate? changed = await templates.UpdateAsync(fx.AdminA, "reviewer", new EmployeeTemplateRequest { Title = "Senior reviewer", SuggestedSkills = new List<string> { "diffs" } });
            AssertEqual("Senior reviewer", changed!.Title);
            AssertEqual("Senior reviewer", (await templates.ReadAsync(fx.AdminA, written.Id))!.Title, "stored");
            AssertEqual("diffs", (await templates.ReadAsync(fx.AdminA, written.Id))!.SuggestedSkills.Single());

            EnumerationResult<EmployeeTemplate> judges = await templates.EnumerateAsync(fx.AdminA, new EmployeeTemplateEnumerateRequest { Duty = DutyEnum.Judge, Source = EmployeeTemplateSourceEnum.Custom });
            AssertEqual(1L, judges.TotalRecords, "filters");
            AssertNotNull(await templates.DeleteAsync(fx.AdminA, written.Id), "removed");
            AssertEqual(null, await templates.ReadAsync(fx.AdminA, written.Id));
        }

        private static async Task AccessAsync(EmployeeFixture fx)
        {
            EmployeeTemplateService templates = new EmployeeTemplateService(fx.Db);
            EmployeeTemplate added = await templates.ImportAsync(fx.AdminA, new EmployeeTemplateImportRequest { LibraryName = "qa-engineer" });
            AssertNotNull(await templates.ReadAsync(fx.UserA, added.Id), "a user reads");
            ThrowsContaining<UnauthorizedAccessException>(() => templates.CreateAsync(fx.UserA, new EmployeeTemplateRequest { Name = "x", Title = "x", Duties = new List<DutyEnum> { DutyEnum.Build } }).GetAwaiter().GetResult(), "tenant admin");
            AssertEqual(null, await templates.ReadAsync(fx.AdminB, added.Id), "another tenant");
            EnumerationResult<EmployeeTemplate> other = await templates.EnumerateAsync(fx.AdminB, new EmployeeTemplateEnumerateRequest { Source = EmployeeTemplateSourceEnum.Library });
            AssertEqual(0L, other.TotalRecords, "another tenant lists none");
        }

        private static void ThrowsContaining<TException>(Action action, string fragment) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                AssertContains(fragment, ex.Message, typeof(TException).Name);
                return;
            }

            AssertTrue(false, "expected " + typeof(TException).Name + " with " + fragment);
        }

        private static TestCaseDescriptor Pure(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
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
