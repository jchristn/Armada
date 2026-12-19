namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What must hold before anything is pushed (AG-8.12). Each condition is broken by itself: the push stops, names it, and
    /// neither the key nor the registry is touched.
    /// </summary>
    public sealed class ReleasePreconditionsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReleasePreconditions";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("all_hold", "With every condition met the push happens, once", async () =>
                {
                    using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
                    PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
                    ReleaseRun run = await ReadyAsync(world, registry).ConfigureAwait(false);
                    List<ReleaseConditionResult> all = await world.Now.Preconditions.CheckAsync(run, registry).ConfigureAwait(false);
                    AssertTrue(all.All(c => c.Holds), String.Join(" ", all.Where(c => !c.Holds).Select(c => c.Message)));
                    await world.PushAsync(run.ReleaseId, registry, run.Packages[0].PublishIntentId!).ConfigureAwait(false);
                    AssertEqual(1, world.Host.Taken.Count);
                }),
                Broken("dry_run", ReleaseConditionEnum.NotDryRun, (world, run, registry) => { run.DryRun = true; return Task.CompletedTask; }),
                Broken("nobody_approved", ReleaseConditionEnum.ApprovedVersion, (world, run, registry) => { run.ApprovedByUserId = null; return Task.CompletedTask; }),
                Broken("not_verified", ReleaseConditionEnum.VerifyPass, (world, run, registry) => { run.VerifiedCommit = null; return Task.CompletedTask; }),
                Broken("another_commit_was_verified", ReleaseConditionEnum.VerifyPass, (world, run, registry) => { run.VerifiedCommit = new string('b', 40); return Task.CompletedTask; }),
                Broken("the_file_changed_after_verify", ReleaseConditionEnum.ArtifactHashes, (world, run, registry) => { run.Packages[0].Sha256 = new string('c', 64); return Task.CompletedTask; }),
                Broken("a_file_was_not_verified", ReleaseConditionEnum.ArtifactHashes, (world, run, registry) => { run.Packages[0].Verified = false; return Task.CompletedTask; }),
                Broken("the_publisher_verified", ReleaseConditionEnum.SeparateEmployees, (world, run, registry) => { run.VerifierEmployeeId = run.EmployeeId; return Task.CompletedTask; }),
                Broken("nobody_verified", ReleaseConditionEnum.SeparateEmployees, (world, run, registry) => { run.VerifierEmployeeId = null; return Task.CompletedTask; }),
                Broken("the_publisher_lost_the_duty", ReleaseConditionEnum.SeparateEmployees, (world, run, registry) => world.DutyAsync(world.Org.Builder, DutyEnum.Build)),
                Broken("no_publish_authority", ReleaseConditionEnum.PublishAuthority, (world, run, registry) => Task.CompletedTask, authority: false),
                Broken("no_intent", ReleaseConditionEnum.PublishIntent, (world, run, registry) => { run.Packages[0].PublishIntentId = null; return Task.CompletedTask; }),
                Broken("the_registry_is_off", ReleaseConditionEnum.RegistryUsable, (world, run, registry) => { registry.Enabled = false; return Task.CompletedTask; }),
                Broken("the_registry_is_not_local", ReleaseConditionEnum.RegistryUsable, (world, run, registry) => { registry.PublishUrl = "https://registry.npmjs.org/"; return Task.CompletedTask; }),
                Broken("the_key_is_gone", ReleaseConditionEnum.RegistryUsable, (world, run, registry) => { registry.SecretId = "sec_gone"; return Task.CompletedTask; }),
                Broken("the_key_expired", ReleaseConditionEnum.RegistryUsable, async (world, run, registry) =>
                {
                    await KeyAsync(world, registry).ConfigureAwait(false);
                    registry.KeyExpiresUtc = world.Clock.GetUtcNow().UtcDateTime.AddMinutes(-1);
                    // The grant is in order: only the expiry is named, so nobody is told to give the key again.
                    world.Keys.Problem = "The secret npm-key expired.";
                    world.Keys.KeyExpired = true;
                }),
                Broken("no_grant_reaches_it", ReleaseConditionEnum.RegistryGrant, async (world, run, registry) =>
                {
                    await KeyAsync(world, registry).ConfigureAwait(false);
                    world.Keys.Problem = "The employee has no secret grant that reaches it.";
                }),
                Case("publish_for_one_registry_is_not_publish_for_another", "Publish names a registry and a vessel, and reaches no other", async () =>
                {
                    using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
                    PackageRegistry mine = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
                    PackageRegistry other = await world.RegistryAsync(RegistryKindEnum.Oci, "widgets", authority: false).ConfigureAwait(false);
                    ReleaseRun run = await ReadyAsync(world, mine).ConfigureAwait(false);
                    AssertTrue(await HoldsAsync(world, run, mine).ConfigureAwait(false));
                    AssertFalse(await HoldsAsync(world, run, other).ConfigureAwait(false));
                    run.VesselId = world.Org.Vessel2.Id;
                    AssertFalse(await HoldsAsync(world, run, mine).ConfigureAwait(false), "another vessel");
                }),
                Case("what_a_package_may_not_hold", "A package with a key file, a secret, another name or another version is not released", () =>
                {
                    ReleasePackageInspector inspector = new ReleasePackageInspector(text => text.Contains("CANARY-SECRET", StringComparison.Ordinal) ? "canary" : null);
                    AssertEqual(0, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0")).Count);
                    AssertEqual(0, inspector.Problems(RegistryKindEnum.NuGet, "Acme.Widgets", "1.2", ReleaseFiles.NuGet("acme.widgets", "1.2.0")).Count);
                    AssertEqual(1, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0", "x", ".npmrc", "a=b")).Count);
                    AssertEqual(1, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0", "x", "certs/server.pem", "x")).Count);
                    AssertEqual(0, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0", "x", ".env.example", "A=")).Count, "an example is no key");
                    AssertEqual(1, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0", "const k = 'CANARY-SECRET'")).Count);
                    AssertEqual(2, inspector.Problems(RegistryKindEnum.Oci, "widgets", "1.2.0", ReleaseFiles.Image("CANARY-SECRET", "amd64", "arm64")).Count, "inside the layers too");
                    AssertEqual(2, inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", ReleaseFiles.Npm("gadgets", "1.2.1")).Count);
                    AssertTrue(inspector.Problems(RegistryKindEnum.Npm, "widgets", "1.2.0", new byte[] { 1, 2, 3 }).Count > 0, "no package at all");
                    List<string> held = ReleasePackageInspector.Contents(ReleaseFiles.Npm("widgets", "1.2.0", "x", "a.txt", "b"), 10);
                    AssertTrue(held.Any(l => l.EndsWith("a.txt`, 1 bytes, SHA-256 " + ReleaseArtifactDigests.Sha256(new byte[] { (byte)'b' }), StringComparison.Ordinal)), String.Join("; ", held));
                    AssertEqual("and " + (held.Count - 1) + " more", ReleasePackageInspector.Contents(ReleaseFiles.Npm("widgets", "1.2.0", "x", "a.txt", "b"), 1).Last());
                    AssertEqual(0, ReleasePackageInspector.Contents(new byte[] { 1, 2, 3 }, 10).Count);
                    return Task.CompletedTask;
                })
            };
            return new TestSuiteDescriptor(SuiteId, "Release preconditions", cases);
        }

        private static async Task<ReleaseRun> ReadyAsync(ReleaseWorld world, PackageRegistry registry)
        {
            ReleaseRun run = await world.ReleaseAsync(registry, new Dictionary<string, byte[]> { ["widgets-1.2.0.tgz"] = ReleaseFiles.Npm("widgets", "1.2.0") }).ConfigureAwait(false);
            AssertTrue((await world.ClaimAsync(run, registry).ConfigureAwait(false)).Held);
            return run;
        }

        private static async Task KeyAsync(ReleaseWorld world, PackageRegistry registry)
        {
            registry.SecretId = (await world.Db.VaultSecrets.CreateAsync(new Secret { TenantId = EmployeeFixture.TenantA, Name = "npm-key" }, null).ConfigureAwait(false)).Id;
        }

        private static async Task<bool> HoldsAsync(ReleaseWorld world, ReleaseRun run, PackageRegistry registry)
        {
            return (await world.Now.Preconditions.CheckStandingAsync(run, registry).ConfigureAwait(false)).First(c => c.Condition == ReleaseConditionEnum.PublishAuthority).Holds;
        }

        private static TestCaseDescriptor Broken(string id, ReleaseConditionEnum condition, Func<ReleaseWorld, ReleaseRun, PackageRegistry, Task> breakIt, bool authority = true)
        {
            return Case(id, id.Replace('_', ' ') + ": the push stops on " + condition, async () =>
            {
                using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
                PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets", null, authority).ConfigureAwait(false);
                ReleaseRun run = await ReadyAsync(world, registry).ConfigureAwait(false);
                PublishIntent intent = (await world.Db.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId).ConfigureAwait(false))[0];
                await breakIt(world, run, registry).ConfigureAwait(false);
                List<ReleaseConditionResult> broken = (await world.Now.Preconditions.CheckAsync(run, registry).ConfigureAwait(false)).Where(c => !c.Holds).ToList();
                AssertEqual(condition.ToString(), String.Join(",", broken.Select(c => c.Condition)), String.Join(" ", broken.Select(c => c.Message)));
                try
                {
                    await world.Now.Publisher.PushAsync(run, registry, intent, "msn_publish").ConfigureAwait(false);
                    throw new AssertionException("the push was not stopped");
                }
                catch (ReleaseBlockedException ex)
                {
                    AssertEqual(condition, ex.Condition);
                    AssertTrue(ex.Message.Length > 20, "it says what to do: " + ex.Message);
                }

                AssertEqual(0, world.Host.Taken.Count);
                AssertEqual(0, world.Keys.Reads, "the key was not read");
                AssertNull((await world.Db.PublishIntents.ReadAsync(intent.Id).ConfigureAwait(false))!.PushStartedUtc, "no push began");
            });
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, _ => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
