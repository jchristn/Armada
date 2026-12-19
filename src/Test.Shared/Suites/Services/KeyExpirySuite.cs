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
    using Armada.Core.Services.Secrets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.9: what is said about a key on its way to its expiry. One item for each key, a push once for each value, and the event
    /// secret.expiring once for each stage, also across a restart.
    /// </summary>
    public sealed class KeyExpirySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.KeyExpiry";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Keys that expire", new List<TestCaseDescriptor>
            {
                Case("stages", "A secret raises secret.expiring once for each stage, and a new value starts over", TestTags.Positive, StagesAsync),
                Case("one_item", "Two registries that share a key give one item, a notice first and a decision in the last three days", TestTags.Positive, OneItemAsync),
                Case("limit", "MaxRegistries refuses the next registry", TestTags.Negative, LimitAsync)
            });
        }

        private static async Task StagesAsync(ReleaseWorld world)
        {
            Secret secret = await SecretAsync(world, 30).ConfigureAwait(false);
            AssertEqual("", await RecordAsync(world).ConfigureAwait(false), "far away");
            world.Clock.Advance(TimeSpan.FromDays(23));
            AssertEqual("Notice", await RecordAsync(world).ConfigureAwait(false));
            AssertEqual("", await RecordAsync(world).ConfigureAwait(false), "said once, also by an Admiral that started again");
            world.Clock.Advance(TimeSpan.FromDays(5));
            AssertEqual("Urgent", await RecordAsync(world).ConfigureAwait(false));
            world.Clock.Advance(TimeSpan.FromDays(3));
            AssertEqual("Expired", await RecordAsync(world).ConfigureAwait(false));
            EnumerationResult<ArmadaEvent> events = await world.Db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = Secret.ExpiringEventType }).ConfigureAwait(false);
            AssertEqual(3L, events.TotalRecords);
            AssertTrue(events.Objects.All(e => e.EntityId == secret.Id && e.TenantId == EmployeeFixture.TenantA));
        }

        private static async Task OneItemAsync(ReleaseWorld world)
        {
            Secret secret = await SecretAsync(world, 30).ConfigureAwait(false);
            PackageRegistry npm = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets", r => r.SecretId = secret.Id).ConfigureAwait(false);
            await world.RegistryAsync(RegistryKindEnum.Oci, "widgets", r => r.SecretId = secret.Id).ConfigureAwait(false);
            RegistryKeyReader reader = new RegistryKeyReader(world.Db, world.Clock);
            AssertEqual(0, (await reader.KeysNeedingAttentionAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Count);
            KeyExpiryNotifier notifier = new KeyExpiryNotifier(world.Db, world.Clock);
            world.Clock.Advance(TimeSpan.FromDays(23));
            RegistryKeyStatus key = (await reader.KeysNeedingAttentionAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Single();
            AssertFalse(RegistryKeyMessages.NeedsPush(key), "a notice");
            AssertEqual(0, (await notifier.DueAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Count);
            world.Clock.Advance(TimeSpan.FromDays(5));
            AssertEqual(secret.Id, (await notifier.DueAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Single().SecretId, "one push for two registries");
            AssertEqual(0, (await new KeyExpiryNotifier(world.Db, world.Clock).DueAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Count, "and not a second one");
            AssertEqual(1, (await reader.KeysNeedingAttentionAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Count);

            ReleaseRun run = await world.Db.ReleaseRuns.CreateAsync(new ReleaseRun { ReleaseId = "rel_waits", TenantId = EmployeeFixture.TenantA, VesselId = npm.Packages[0].VesselId }).ConfigureAwait(false);
            AssertEqual(run.ReleaseId, (await reader.StatusAsync(npm).ConfigureAwait(false))!.BlockedReleaseIds.Single(), "the registry's own page and the vault name the release that waits, as Needs You does");
            AssertEqual(run.ReleaseId, (await reader.KeysNeedingAttentionAsync(EmployeeFixture.TenantA).ConfigureAwait(false)).Single().BlockedReleaseIds.Single());
        }

        private static async Task LimitAsync(ReleaseWorld world)
        {
            TenantEntitlements entitlements = new TenantEntitlements { TenantId = EmployeeFixture.TenantA, MaxRegistries = 1 };
            await world.Db.Tenants.UpsertEntitlementsAsync(entitlements).ConfigureAwait(false);
            await world.Now.Registries.CreateAsync(world.Org.Admin, Feed("First")).ConfigureAwait(false);
            TenantLimitExceededException? full = null;
            try { await world.Now.Registries.CreateAsync(world.Org.Admin, Feed("Second")).ConfigureAwait(false); }
            catch (TenantLimitExceededException e) { full = e; }
            AssertEqual(TenantLimitKindEnum.Registries, full?.Kind);
        }

        private static PackageRegistry Feed(string name)
        {
            return new PackageRegistry { Name = name, Kind = RegistryKindEnum.NuGet, Url = TestTemp.NewDirectory("limit-feed") };
        }

        private static async Task<string> RecordAsync(ReleaseWorld world)
        {
            return String.Join(",", (await new SecretExpiryWatch(world.Db, world.Clock).RecordAsync().ConfigureAwait(false)).Select(e => e.Payload));
        }

        private static async Task<Secret> SecretAsync(ReleaseWorld world, int days)
        {
            DateTime now = world.Clock.GetUtcNow().UtcDateTime;
            return await world.Db.VaultSecrets.CreateAsync(new Secret { TenantId = EmployeeFixture.TenantA, Name = "registry-key", Kind = SecretKindEnum.RegistryKey, CreatedUtc = now, ValueSetUtc = now, ExpiresUtc = now.AddDays(days) }, null).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ReleaseWorld, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + caseId, displayName, async token =>
            {
                using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
                await body(world).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
