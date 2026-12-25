namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The What Changed page (AG-2.31): shown once per person in each client after an upgrade, never on a new installation.
    /// </summary>
    public sealed class UpgradeReportPageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.UpgradeReportPage";
        private static readonly DateTime _Upgraded = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("new_installation", "An installation that was never upgraded has no report and never opens the page", TestTags.Negative, NewInstallationAsync),
                Case("once_per_client", "The page opens once per person in each client, and stays readable", TestTags.Positive, OncePerClientAsync),
                Case("new_people", "Somebody who joined after the upgrade is not shown the page, and nothing shows before the upgrade has finished", TestTags.Negative, NewPeopleAsync),
                Case("who_reads_what", "A caller who does not administer the server sees only its own tenant's employees", TestTags.Negative, WhoReadsWhatAsync),
                Case("harbors", "Only Harbors from before the upgrade that still speak the old protocol are listed, and only the caller's", TestTags.Positive, HarborsAsync),
                Case("retired_credentials_said_once", "A default password or token the upgrade retired is listed once, as retired, and not also as still accepted", TestTags.Negative, RetiredCredentialsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "What Changed page (AG-2.31)", cases);
        }

        private static async Task NewInstallationAsync(TestDatabase db)
        {
            AuthContext person = await PersonAsync(db, "usr_old", _Upgraded.AddDays(-10), true).ConfigureAwait(false);
            UpgradeReportPage page = await new UpgradeReportPageService(db.Driver).MarkSeenAsync(person, CredentialClientEnum.Dashboard).ConfigureAwait(false);
            AssertTrue(page.Report == null && !page.Show && page.Harbors.Count == 0, "nothing to show");
        }

        private static async Task OncePerClientAsync(TestDatabase db)
        {
            AuthContext one = await PersonAsync(db, "usr_one", _Upgraded.AddDays(-10), true).ConfigureAwait(false);
            AuthContext two = await PersonAsync(db, "usr_two", _Upgraded.AddDays(-10), false).ConfigureAwait(false);
            await UpgradeAsync(db, UpgradeReportStatusEnum.Completed).ConfigureAwait(false);
            UpgradeReportPageService pages = new UpgradeReportPageService(db.Driver);

            AssertTrue((await pages.ReadAsync(one, CredentialClientEnum.Dashboard).ConfigureAwait(false)).Show, "first sign-in");
            AssertFalse((await pages.ReadAsync(one, CredentialClientEnum.Unknown).ConfigureAwait(false)).Show, "a caller that names no client is never sent there");
            UpgradeReportPage seen = await pages.MarkSeenAsync(one, CredentialClientEnum.Dashboard).ConfigureAwait(false);
            AssertTrue(!seen.Show && seen.Report != null, "seen and still readable");
            await pages.MarkSeenAsync(one, CredentialClientEnum.Dashboard).ConfigureAwait(false);
            AssertFalse((await pages.ReadAsync(one, CredentialClientEnum.Dashboard).ConfigureAwait(false)).Show, "not a second time");
            AssertTrue((await pages.ReadAsync(one, CredentialClientEnum.Tui).ConfigureAwait(false)).Show, "once more in the terminal");
            AssertTrue((await pages.ReadAsync(two, CredentialClientEnum.Dashboard).ConfigureAwait(false)).Show, "another person has not seen it");
            await AssertThrowsAsync<ArgumentException>(() => pages.MarkSeenAsync(one, CredentialClientEnum.Unknown), "seen where").ConfigureAwait(false);

            await db.Driver.Users.DeleteAsync(one.TenantId!, one.UserId!).ConfigureAwait(false);
            AssertNull(await db.Driver.UpgradeReports.ReadSeenAsync(one.UserId!, CredentialClientEnum.Dashboard).ConfigureAwait(false), "a deleted person leaves no row");
        }

        private static async Task NewPeopleAsync(TestDatabase db)
        {
            AuthContext old = await PersonAsync(db, "usr_old", _Upgraded.AddDays(-10), false).ConfigureAwait(false);
            AuthContext joined = await PersonAsync(db, "usr_new", _Upgraded.AddDays(1), false).ConfigureAwait(false);
            UpgradeReportPageService pages = new UpgradeReportPageService(db.Driver);
            await UpgradeAsync(db, UpgradeReportStatusEnum.Running).ConfigureAwait(false);
            UpgradeReportPage running = await pages.ReadAsync(old, CredentialClientEnum.Mobile).ConfigureAwait(false);
            AssertTrue(running.Report == null && !running.Show, "an unfinished upgrade is not shown");

            await UpgradeAsync(db, UpgradeReportStatusEnum.Completed).ConfigureAwait(false);
            AssertTrue((await pages.ReadAsync(old, CredentialClientEnum.Mobile).ConfigureAwait(false)).Show, "used the older version");
            UpgradeReportPage page = await pages.ReadAsync(joined, CredentialClientEnum.Mobile).ConfigureAwait(false);
            AssertTrue(page.Report != null && !page.Show, "readable, but does not open by itself");
        }

        private static async Task WhoReadsWhatAsync(TestDatabase db)
        {
            AuthContext admin = await PersonAsync(db, "usr_admin", _Upgraded.AddDays(-10), true).ConfigureAwait(false);
            AuthContext user = await PersonAsync(db, "usr_user", _Upgraded.AddDays(-10), false).ConfigureAwait(false);
            await UpgradeAsync(db, UpgradeReportStatusEnum.Completed).ConfigureAwait(false);
            UpgradeReportPageService pages = new UpgradeReportPageService(db.Driver);

            UpgradeReportPage whole = await pages.ReadAsync(admin, CredentialClientEnum.Dashboard).ConfigureAwait(false);
            AssertTrue(!whole.Restricted && whole.Report!.Detail.Employees.Count == 2 && whole.Report.Detail.Findings.Count == 1, "the whole report");
            UpgradeReportPage own = await pages.ReadAsync(user, CredentialClientEnum.Dashboard).ConfigureAwait(false);
            AssertTrue(own.Restricted, "says that something was left out");
            AssertEqual("Reviewer", own.Report!.Detail.Employees.Single().EmployeeName, "own tenant only");
            AssertTrue(own.Report.Detail.Findings.Count == 0 && own.Report.Detail.ClearTextFiles.Count == 0 && own.Report.Detail.Dropped.Count == 0, "no settings and no paths");
        }

        private static async Task HarborsAsync(TestDatabase db)
        {
            AuthContext admin = await PersonAsync(db, "usr_admin", _Upgraded.AddDays(-10), true).ConfigureAwait(false);
            AuthContext user = await PersonAsync(db, "usr_user", _Upgraded.AddDays(-10), false).ConfigureAwait(false);
            await UpgradeAsync(db, UpgradeReportStatusEnum.Completed).ConfigureAwait(false);
            await HarborAsync(db, admin, "Old desk", "1", -5).ConfigureAwait(false);
            await HarborAsync(db, user, "Old laptop", null, -5).ConfigureAwait(false);
            await HarborAsync(db, user, "Updated laptop", HarborProtocol.Version, -5).ConfigureAwait(false);
            await HarborAsync(db, user, "Just added", null, 1).ConfigureAwait(false);

            UpgradeReportPageService pages = new UpgradeReportPageService(db.Driver);
            AssertEqual("Old desk,Old laptop", String.Join(",", (await pages.ReadAsync(admin, CredentialClientEnum.Dashboard).ConfigureAwait(false)).Harbors.Select(h => h.Name)), "all of them");
            AssertEqual("Old laptop", String.Join(",", (await pages.ReadAsync(user, CredentialClientEnum.Dashboard).ConfigureAwait(false)).Harbors.Select(h => h.Name)), "one's own");
        }

        private static Task HarborAsync(TestDatabase db, AuthContext owner, string name, string? protocol, int days)
        {
            return db.Driver.Harbors.CreateAsync(new Harbor { TenantId = owner.TenantId, UserId = owner.UserId, Name = name, ProtocolVersion = protocol, CreatedUtc = _Upgraded.AddDays(days) });
        }

        private static Task RetiredCredentialsAsync(TestDatabase db)
        {
            UpgradeCheckReport check = new UpgradeCheckReport();
            check.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingSeverityEnum.Warning, Constants.DefaultUserEmail, "admin@armada still has the password every installation starts with."));
            check.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredential, UpgradeFindingSeverityEnum.Warning, "default token", "The token every installation starts with is still accepted."));
            check.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.Client, UpgradeFindingSeverityEnum.Warning, "clients", "Update the CLI."));

            UpgradeReportDetail both = new UpgradeReportDetail();
            both.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredentialRetired, UpgradeFindingSeverityEnum.Warning, Constants.DefaultUserEmail, "The default password no longer works."));
            both.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.DefaultCredentialRetired, UpgradeFindingSeverityEnum.Warning, "token \"default\"", "The bearer token \"default\" no longer works."));
            List<UpgradeFinding> kept = UpgradeReportRecorder.FromCheck(both, check);
            AssertEqual("clients", String.Join("|", kept.Select(f => f.Subject)), "what the upgrade retired is not listed again as still accepted");

            UpgradeReportDetail passwordOnly = new UpgradeReportDetail();
            passwordOnly.Findings.Add(both.Findings[0]);
            AssertEqual("default token|clients", String.Join("|", UpgradeReportRecorder.FromCheck(passwordOnly, check).Select(f => f.Subject)), "a token that was not retired is still named");
            AssertEqual(3, UpgradeReportRecorder.FromCheck(new UpgradeReportDetail(), check).Count, "nothing retired, nothing left out");
            return Task.CompletedTask;
        }

        private static async Task<AuthContext> PersonAsync(TestDatabase db, string id, DateTime createdUtc, bool admin)
        {
            if (await db.Driver.Tenants.ReadAsync("ten_default").ConfigureAwait(false) == null)
                await db.Driver.Tenants.CreateAsync(new TenantMetadata("Default") { Id = "ten_default" }).ConfigureAwait(false);
            UserMaster user = new UserMaster("ten_default", id + "@example.com", "long-enough-1") { Id = id, CreatedUtc = createdUtc, IsAdmin = admin };
            await db.Driver.Users.CreateAsync(user).ConfigureAwait(false);
            return AuthContext.Authenticated("ten_default", id, admin, admin, "Test");
        }

        private static Task UpgradeAsync(TestDatabase db, UpgradeReportStatusEnum status)
        {
            return db.Driver.UpgradeReports.ChangeAsync(report =>
            {
                report.Status = status;
                report.StartedUtc = _Upgraded.AddMinutes(-1);
                report.CompletedUtc = status == UpgradeReportStatusEnum.Completed ? _Upgraded : null;
                report.Detail = new UpgradeReportDetail
                {
                    Employees = new List<UpgradeMovedEmployee>
                    {
                        new UpgradeMovedEmployee { TenantId = "ten_default", PersonaName = "Reviewer", EmployeeName = "Reviewer" },
                        new UpgradeMovedEmployee { TenantId = "ten_other", PersonaName = "Secret", EmployeeName = "Secret" }
                    },
                    Findings = new List<UpgradeFinding> { new UpgradeFinding(UpgradeFindingKindEnum.Setting, UpgradeFindingSeverityEnum.Info, "apiKey", "gone") },
                    ClearTextFiles = new List<string> { "/data/settings.json" },
                    Dropped = new List<string> { "table personas" }
                };
            });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<TestDatabase, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async ct =>
            {
                using (TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false)) await body(db).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
