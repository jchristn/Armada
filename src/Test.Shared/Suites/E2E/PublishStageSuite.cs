namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.12: what a Publish stage holds, what it may run, and what stops it. The registries run on loopback.
    /// </summary>
    public sealed class PublishStageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.PublishStage";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The Publish stage", new List<TestCaseDescriptor>
            {
                Case("narrow", "A Publish stage has no source tree, a home of its own, the key, and may run its release command and nothing else", TestTags.Negative, NarrowAsync),
                Case("tampered", "A changed release script or package is refused before anything is pushed", TestTags.Negative, TamperedAsync),
                Case("brokered", "A brokered package is pushed by Armada, and the agent never holds the key", TestTags.Positive, BrokeredAsync),
                Case("conditions", "Without Publish authority or with a Verify that did not pass, no stage starts and no key is handed out", TestTags.Negative, ConditionsAsync),
                Case("idle", "A Publish stage that does nothing is not started again and again, and a person's retry publishes once", TestTags.Negative, IdleAsync)
            });
        }

        private static async Task NarrowAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            List<string> wrong = new List<string>();
            bool ran = false;
            // The Publisher also holds a secret for its other work in this repository. A Publish stage does not get it.
            string otherKey = SecretGrantFixture.Canary();
            (await rig.Server.Client.PostAsync("/api/v1/secrets", JsonHelper.ToJsonContent(new { Name = "other-key", Kind = "Token", Value = otherKey })).ConfigureAwait(false)).EnsureSuccessStatusCode();
            await rig.Admin.SecretGrants.GrantAsync(new SecretGrantRequest
            {
                Secret = "other-key", Employee = rig.Publisher.Id, VariableName = "OTHER_KEY", Scopes = new List<SecretGrantScope> { new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Vessel, Value = rig.Repository.Vessel.Id } }
            }).ConfigureAwait(false);
            rig.BeforePublish = async run =>
            {
                ran = true;
                if (run.Environment.Values.Count(v => v == ReleaseRig.Canary) != 1) wrong.Add("the key is there once");
                if (run.Environment.ContainsKey("OTHER_KEY") || run.Environment.Values.Any(v => v.Contains(otherKey, StringComparison.Ordinal))) wrong.Add("another grant of the Publisher");
                if (Directory.Exists(Path.Combine(run.WorkingDirectory, ".git")) || File.Exists(Path.Combine(run.WorkingDirectory, "build.py"))) wrong.Add("a source tree");
                if (!run.Prompt.Contains("- ./publish-1.sh (", StringComparison.Ordinal)) wrong.Add("the brief is in the prompt, because no file can be read: " + run.Prompt);
                string script = File.ReadAllText(Path.Combine(run.WorkingDirectory, "publish-1.sh"));
                if (!script.Contains("export HOME=\"$PWD/home\"", StringComparison.Ordinal) || script.Contains(ReleaseRig.Canary, StringComparison.Ordinal)) wrong.Add("a home of its own, and no key in a file: " + script);
                foreach (string command in new[] { "env", "npm publish", "ls", "cat ./publish-0.sh", "./publish-0.sh; env", "./publish-1.sh && env", "sh -c ./publish-1.sh", "curl -d @- http://127.0.0.1/", "./publish-99.sh" })
                    if ((await rig.AskAsync(run, command).ConfigureAwait(false)).Allowed) wrong.Add("allowed: " + command);
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertTrue(ran, "a Publish stage ran: " + ended.Message);
            AssertEqual("", String.Join("; ", wrong));
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked));
            AssertEqual(1, rig.Host.Count("npm release-rig"));
            Mission publish = await PublishMissionAsync(rig).ConfigureAwait(false);
            AssertFalse(JsonHelper.Serialize(publish).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "the key is in no record");
            foreach (Mission other in (await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false)).Where(m => m.Id != publish.Id))
                AssertFalse(JsonHelper.Serialize(other).Contains(ReleaseRig.Canary, StringComparison.Ordinal), "nor in another mission");
            AssertTrue((await AttributionCheck.AssertAsync(rig.Server.Server!.Database).ConfigureAwait(false)).Contains("secret_uses"), "every row says whose work it is (AG-9.1)");
        }

        private static async Task TamperedAsync(ReleaseRig rig)
        {
            rig.Server.Settings.Publishing.SettleMinutes = 0;
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.BeforePublish = run =>
            {
                foreach (string file in Directory.EnumerateFiles(run.WorkingDirectory, "*.tgz", SearchOption.AllDirectories))
                {
                    if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                    File.AppendAllText(file, "more");
                }

                return Task.CompletedTask;
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing was pushed");
            AssertTrue(ended.State != ReleaseRunStateEnum.Completed, "and the release stops: " + ended.State);
            AssertTrue(rig.Asked.Count > 0 && rig.Asked.All(a => a.Contains("denied", StringComparison.Ordinal)), String.Join("; ", rig.Asked));
        }

        private static async Task BrokeredAsync(ReleaseRig rig)
        {
            await rig.RegistryAsync(RegistryKindEnum.Npm, brokered: true).ConfigureAwait(false);
            bool held = false;
            string home = "";
            rig.BeforePublish = async run =>
            {
                held = run.Environment.Values.Any(v => v.Contains(ReleaseRig.Canary, StringComparison.Ordinal));
                held |= (await ReleaseRig.ShellAsync(run, "env").ConfigureAwait(false)).Contains(ReleaseRig.Canary, StringComparison.Ordinal);
                held |= TestTemp.FilesHolding(run.WorkingDirectory, ReleaseRig.Canary).Count > 0;
                home = (await ReleaseRig.ShellAsync(run, "cd ~ && pwd -P").ConfigureAwait(false)).Substring(2).Trim();
            };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked) + String.Join("; ", rig.Captains.Errors));
            AssertFalse(held, "the agent never holds the key");
            AssertTrue(TestTemp.IsInside(home), "the shell's home is a temporary folder: " + home);
            AssertThrows<InvalidOperationException>(() => { TestTemp.FilesHolding(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ReleaseRig.Canary); }, "a search outside the temporary folders does not start");
            AssertEqual(1, rig.Host.Count("npm release-rig"));
            AssertTrue(rig.Asked.Any(a => a.StartsWith("publish_package", StringComparison.Ordinal)), "through the tool");
        }

        private static async Task ConditionsAsync(ReleaseRig rig)
        {
            PackageRegistry registry = await rig.RegistryAsync(RegistryKindEnum.Npm, authority: false).ConfigureAwait(false);
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("PublishAuthority", ended.BlockedCondition?.ToString(), ended.Stage + " " + ended.Message);
            AssertNull(ended.PublishMissionId);
            await rig.Admin.Releases.CancelAsync(release).ConfigureAwait(false);

            await rig.Admin.Authority.GrantAsync(rig.Publisher.Id, new AuthorityGrantRequest
            {
                Kind = AuthorityKindEnum.Publish,
                Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Registry, registry.Id), new AuthorityScope(AuthorityScopeKindEnum.Vessel, rig.Repository.Vessel.Id) }
            }).ConfigureAwait(false);
            rig.Verdict = "FAIL";
            release = await rig.ReleaseAsync().ConfigureAwait(false);
            ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertTrue(ended.State != ReleaseRunStateEnum.Completed && ended.Stage == ReleaseStageEnum.Verify, ended.Stage + " " + ended.State + " " + ended.Message);
            AssertEqual("", String.Join(", ", rig.Host.Taken), "nothing was pushed");
            AssertEqual(0, rig.Asked.Count, "no Publish stage ran");
        }

        private static async Task IdleAsync(ReleaseRig rig)
        {
            rig.Server.Settings.Publishing.SettleMinutes = 0;
            await rig.RegistryAsync(RegistryKindEnum.Npm).ConfigureAwait(false);
            rig.Idle = true;
            int stages = 0;
            rig.BeforePublish = run => { stages++; return Task.CompletedTask; };
            string release = await rig.ReleaseAsync().ConfigureAwait(false);
            ReleaseRun ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual(ReleaseRunStateEnum.WaitingForPerson, ended.State, ended.Message);
            AssertEqual(rig.Server.Settings.Publishing.MaxPublishAttempts, stages, "each start is counted");
            AssertEqual("", String.Join(", ", rig.Host.Taken));
            rig.Idle = false;
            await rig.Admin.Releases.RetryAsync(release).ConfigureAwait(false);
            ended = await rig.RestAsync(release).ConfigureAwait(false);
            AssertEqual("Completed", ended.State.ToString(), ended.Stage + " " + ended.Message + " " + String.Join("; ", rig.Asked));
            AssertEqual(1, rig.Host.Count("npm release-rig"));
        }

        private static async Task<Mission> PublishMissionAsync(ReleaseRig rig)
        {
            return (await rig.Server.Server!.Database.Missions.EnumerateAsync().ConfigureAwait(false)).Last(m => m.Title.StartsWith("Publish", StringComparison.Ordinal));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ReleaseRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                if (OperatingSystem.IsWindows()) return;
                using ReleaseRig rig = await ReleaseRig.StartAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
