namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The version of a product (AG-8.11): which number is proposed, where it is written, that every location says the
    /// approved one, and that a change of it outside a release needs a person's approval on the objective.
    /// </summary>
    public sealed class VersionGuardSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.VersionGuard";
        private static readonly VersionLocation _Package = new VersionLocation { Path = "package.json", Pattern = "\"version\"\\s*:\\s*\"([^\"]+)\"" };

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Version guard", new List<TestCaseDescriptor>
            {
                Case("proposal_follows_the_changes", "Breaking, feature and fix commits ask for a major, a minor and a patch number, and every answer offers the others", () =>
                {
                    AssertEqual("2.0.0", Propose("1.4.2", "feat!: drop the old call", "fix: a").Version);
                    AssertEqual("1.5.0", Propose("1.4.2", "feat: add a call", "fix: a").Version);
                    AssertEqual("1.4.3", Propose("1.4.2", "fix: a", "docs: b").Version);
                    AssertEqual("0.5.0", Propose("0.4.2", "feat!: drop").Version, "before 1.0.0 a break moves the minor number");
                    AssertEqual("0.4.3", Propose("0.4.2", "feat: add").Version);
                    AssertEqual("0.1.0", Propose(null, "first").Version);
                    AssertTrue(ReleaseVersion.TryParse("3.4.1", out ReleaseVersion? written));
                    AssertEqual("3.4.1", ReleaseVersionAdvisor.Propose(null, null, new string('a', 40), new List<ReleaseChange>(), written).Version, "a first release does not go below the version in the files");
                    AssertEqual("1.4.3,1.5.0,2.0.0", String.Join(",", Propose("1.4.2", "fix: a").Alternatives.Select(a => a.Label)));
                    AssertTrue(Propose("1.4.2", "fix: a").ChangeSetHash != Propose("1.4.2", "fix: a", "fix: b").ChangeSetHash, "more changes make another set");
                    return Task.CompletedTask;
                }),
                Case("order_of_versions", "A pre-release is below its release and above the release before it", () =>
                {
                    string[] rising = { "0.9.0", "1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0-rc.1", "1.0.0", "1.0.1", "1.10.0" };
                    for (int i = 1; i < rising.Length; i++)
                    {
                        AssertTrue(ReleaseVersion.TryParse(rising[i - 1], out ReleaseVersion? low) && ReleaseVersion.TryParse(rising[i], out ReleaseVersion? high) && low!.CompareTo(high) < 0, rising[i - 1] + " < " + rising[i]);
                    }

                    foreach (string bad in new[] { "", "1", "1.2", "a.b.c", "1.2.3 x", "1.2.3;rm", "01.2.3" }) AssertFalse(ReleaseVersion.TryParse(bad, out _) , "'" + bad + "' is no version");
                    return Task.CompletedTask;
                }),
                Case("finds_where_the_version_is", "The detector finds the version in the files of each kind of project", DetectAsync),
                Case("every_location_says_the_approved_version", "A location that says another version, or none, is named", () =>
                {
                    List<VersionLocation> locations = new List<VersionLocation> { _Package, new VersionLocation { Path = "pyproject.toml", Pattern = "^version\\s*=\\s*\"([^\"]+)\"" }, new VersionLocation { Path = "gone.txt", Pattern = "(.+)" } };
                    Dictionary<string, string> files = new Dictionary<string, string> { ["package.json"] = "{\"version\": \"1.0.0-rc.1\"}", ["pyproject.toml"] = "[project]\nversion = \"1.0.0rc1\"\n" };
                    List<string> wrong = VersionGuard.Mismatches(locations, "1.0.0-rc.1", p => files.GetValueOrDefault(p));
                    AssertEqual(1, wrong.Count, String.Join(" ", wrong));
                    AssertContains("gone.txt", wrong[0]);
                    AssertEqual(3, VersionGuard.Mismatches(locations, "1.0.0", p => files.GetValueOrDefault(p)).Count);
                    AssertEqual("{\"version\": \"2.0.0\", \"x\": \"1.0.0-rc.1\"}", VersionGuard.Write(_Package, "{\"version\": \"1.0.0-rc.1\", \"x\": \"1.0.0-rc.1\"}", "2.0.0"), "only the group changes");
                    AssertContains("\"2.0.0rc1\"", VersionGuard.Write(locations[1], files["pyproject.toml"], "2.0.0-rc.1") ?? "", "Python writes it its own way");
                    return Task.CompletedTask;
                }),
                Case("a_location_stays_in_the_repository", "A path outside the repository and a pattern without a group are refused", () =>
                {
                    AssertNull(VersionGuard.Problem(_Package));
                    foreach (string path in new[] { "../secret", "/etc/passwd", "C:\\x", "a/../../b", "" }) AssertNotNull(VersionGuard.Problem(new VersionLocation { Path = path, Pattern = "(x)" }), path);
                    AssertNotNull(VersionGuard.Problem(new VersionLocation { Path = "a", Pattern = "x" }));
                    AssertNotNull(VersionGuard.Problem(new VersionLocation { Path = "a", Pattern = "(" }));
                    return Task.CompletedTask;
                }),
                Case("a_change_outside_a_release_needs_approval", "A mission that moves the version is stopped unless its objective carries that version", DiffAsync)
            });
        }

        private static async Task DetectAsync()
        {
            Dictionary<string, string> files = new Dictionary<string, string>
            {
                ["package.json"] = "{\n  \"name\": \"w\",\n  \"version\": \"1.2.0\"\n}", ["src/Directory.Build.props"] = "<Project><PropertyGroup><Version>1.2.0</Version></PropertyGroup></Project>",
                ["python/pyproject.toml"] = "[project]\nname = \"w\"\nversion = \"1.2.0\"\n", ["readme.md"] = "version 1.2.0"
            };
            List<VersionLocation> found = await VersionLocationDetector.DetectAsync(files.Keys, p => Task.FromResult(files.GetValueOrDefault(p))).ConfigureAwait(false);
            AssertEqual("package.json,python/pyproject.toml,src/Directory.Build.props", String.Join(",", found.Select(l => l.Path).OrderBy(p => p, StringComparer.Ordinal)));
            AssertEqual(0, VersionGuard.Mismatches(found, "1.2.0", p => files[p]).Count);
            AssertTrue(found.All(l => VersionGuard.Problem(l) == null));
        }

        private static async Task DiffAsync()
        {
            using AuthorityFixture org = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            VersionDiffGuard guard = new VersionDiffGuard(org.Db);
            Mission mission = await org.Db.Missions.CreateAsync(new Mission("Raise the version") { TenantId = EmployeeFixture.TenantA, VesselId = org.Vessel1.Id, DiffSnapshot = Diff("1.2.0", "1.3.0") }).ConfigureAwait(false);
            AssertEqual(0, (await guard.ScanAsync(mission).ConfigureAwait(false)).Count, "the vessel has no location yet");
            VesselReleaseSettings settings = new VesselReleaseSettings { VesselId = org.Vessel1.Id, TenantId = EmployeeFixture.TenantA, Locations = new List<VersionLocation> { _Package } };
            await org.Db.VesselReleaseSettings.SaveAsync(settings).ConfigureAwait(false);
            List<BoundaryFinding> found = await guard.ScanAsync(mission).ConfigureAwait(false);
            AssertEqual(1, found.Count);
            AssertEqual("version", found[0].Kind);
            AssertEqual("package.json", found[0].Path);

            Objective objective = await org.Db.Objectives.CreateAsync(new Objective { TenantId = EmployeeFixture.TenantA, Title = "Ship it", MissionIds = new List<string> { mission.Id } }).ConfigureAwait(false);
            await org.Db.VesselReleaseSettings.SaveObjectiveVersionAsync(new ObjectiveVersionApproval { ObjectiveId = objective.Id, TenantId = EmployeeFixture.TenantA, Version = "1.4.0", ApprovedByUserId = org.Admin.UserId! }).ConfigureAwait(false);
            AssertEqual(1, (await guard.ScanAsync(mission).ConfigureAwait(false)).Count, "another version was approved");
            await org.Db.VesselReleaseSettings.SaveObjectiveVersionAsync(new ObjectiveVersionApproval { ObjectiveId = objective.Id, TenantId = EmployeeFixture.TenantA, Version = "1.3.0", ApprovedByUserId = org.Admin.UserId! }).ConfigureAwait(false);
            AssertEqual(0, (await guard.ScanAsync(mission).ConfigureAwait(false)).Count, "this one was");

            mission.DiffSnapshot = Diff("1.2.0", "1.2.0").Replace("main.js", "other.js");
            AssertEqual(0, (await guard.ScanAsync(mission).ConfigureAwait(false)).Count, "the file changes and the version does not");
            await org.Db.VesselReleaseSettings.DeleteObjectiveVersionAsync(objective.Id, "1.3.0").ConfigureAwait(false);
            mission.DiffSnapshot = Diff("1.2.0", "1.3.0");
            settings.GuardVersions = false;
            await org.Db.VesselReleaseSettings.SaveAsync(settings).ConfigureAwait(false);
            AssertEqual(0, (await guard.ScanAsync(mission).ConfigureAwait(false)).Count, "the vessel turned the guard off");
        }

        private static string Diff(string from, string to)
        {
            return "diff --git a/package.json b/package.json\nindex 111..222 100644\n--- a/package.json\n+++ b/package.json\n@@ -1,4 +1,4 @@\n {\n-  \"version\": \"" + from + "\",\n-  \"main\": \"index.js\"\n+  \"version\": \"" + to + "\",\n+  \"main\": \"main.js\"\n }\n";
        }

        private static ReleaseProposal Propose(string? current, params string[] subjects)
        {
            ReleaseVersion? version = null;
            if (current != null) ReleaseVersion.TryParse(current, out version);
            return ReleaseVersionAdvisor.Propose(current == null ? null : "v" + current, version, new string('a', 40), subjects.Select((s, i) => new ReleaseChange { CommitHash = "c" + i, Subject = s, Kind = ReleaseVersionAdvisor.KindOf(s, null) }).ToList());
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, _ => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
