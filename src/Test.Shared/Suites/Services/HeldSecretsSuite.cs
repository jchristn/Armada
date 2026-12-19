namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Secrets that live only on a Harbor (AG-8.1, AG-8.33): the store with a fake credential store, what crosses the link, the
    /// reveal on that computer, and what a deletion or an unknown list does.
    /// </summary>
    public sealed class HeldSecretsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HeldSecrets";
        private const string Value = "canary-held-value-3d7e";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Held secrets", new List<TestCaseDescriptor>
            {
                Case("value_is_encrypted_on_the_computer", "The file holds ciphertext, its key is in the credential store, and only its owner reads it", TestTags.Positive, EncryptedAsync),
                Case("only_listed_secrets_are_used", "An unknown name is refused, and a secret the Admiral stops listing keeps its value and is not handed out", TestTags.Negative, ListedAsync),
                Case("a_damaged_file_is_left_alone", "A file that cannot be read is never replaced", TestTags.Negative, DamagedAsync),
                Case("two_processes_share_the_file", "Writes of two stores at once are all kept", TestTags.Positive, SharedAsync),
                Case("the_link_carries_no_value", "Over a real link the Admiral learns of the value and of a reveal, once, and no message holds the value", TestTags.Negative, LinkAsync),
                Case("a_registry_is_asked_on_the_harbor", "A private registry is asked with a key only the Harbor holds, and neither the link nor the answer holds the key", TestTags.Negative, RegistryAsync),
                Case("a_harbor_reports_only_its_own", "A report about another Harbor's secret changes nothing", TestTags.Negative, ForeignAsync),
                Case("the_unlock_must_say_yes", "Anything but a clear yes of the operating system is a no", TestTags.Negative, UnlockAsync)
            });
        }

        private static async Task EncryptedAsync(CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("held");
            MemoryCredentialStore credentials = new MemoryCredentialStore();
            HostSecretStore store = new HostSecretStore(directory, new SecretProtector(new MasterKeyProvider(credentials, "held", Path.Combine(directory, "held.key"))));
            await store.ApplyAsync(List("sec_a", "npm"), ct).ConfigureAwait(false);
            AssertThrows<ArgumentException>(() => store.SetAsync("npm", "short", null, ct).GetAwaiter().GetResult(), "a short value");
            AssertTrue(await store.SetAsync("npm", Value, null, ct).ConfigureAwait(false));
            AssertEqual(1, credentials.Values.Count, "the key");
            AssertFalse(File.Exists(Path.Combine(directory, "held.key")));
            foreach (string file in Directory.GetFiles(directory)) AssertFalse((await File.ReadAllTextAsync(file, ct).ConfigureAwait(false)).Contains(Value, StringComparison.Ordinal), file);
            if (!OperatingSystem.IsWindows()) AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(store.Path));
            SecretProviderSet providers = HeldSecretProvider.ForHarbor("hbr_a", store, new[] { directory }, (tenant, request, token) => throw new InvalidOperationException());
            SecretReference reference = new SecretReference { HarborId = "hbr_a", SecretId = "sec_a", Name = "npm" };
            AssertEqual(Value, (await providers.ResolveAsync(reference, new SecretResolutionContext(), ct).ConfigureAwait(false)).Value);
            AssertNotNull((await store.ListAsync(ct).ConfigureAwait(false)).Single().LastUsedUtc, "last use");
            AssertEqual(SecretResolutionStateEnum.WrongHost, (await providers.ResolveAsync(new SecretReference { HarborId = "hbr_b", SecretId = "sec_a" }, new SecretResolutionContext(), ct).ConfigureAwait(false)).State);
        }

        private static async Task ListedAsync(CancellationToken ct)
        {
            HostSecretStore store = NewStore();
            AssertFalse(await store.SetAsync("npm", Value, null, ct).ConfigureAwait(false), "the Admiral has no such secret");
            await store.ApplyAsync(List("sec_a", "npm"), ct).ConfigureAwait(false);
            AssertTrue(await store.SetAsync("NPM", Value, null, ct).ConfigureAwait(false));
            await store.ApplyAsync(new HarborHeldSecretList(), ct).ConfigureAwait(false);
            AssertNull(await store.UseAsync("sec_a", ct).ConfigureAwait(false), "not handed out");
            AssertEqual(1, (await store.ListAsync(ct).ConfigureAwait(false)).Count, "and not lost");
            await store.ApplyAsync(List("sec_a", "npm2"), ct).ConfigureAwait(false);
            AssertEqual(Value, await store.UseAsync("npm2", ct).ConfigureAwait(false), "listed again under a new name");
            await store.ApplyAsync(new HarborHeldSecretList { DeletedIds = new List<string> { "sec_a" } }, ct).ConfigureAwait(false);
            AssertEqual(0, (await store.ListAsync(ct).ConfigureAwait(false)).Count, "deleted at the Admiral");
            AssertFalse((await File.ReadAllTextAsync(store.Path, ct).ConfigureAwait(false)).Contains("sec_a", StringComparison.Ordinal));
        }

        private static async Task DamagedAsync(CancellationToken ct)
        {
            HostSecretStore store = NewStore();
            await store.ApplyAsync(List("sec_a", "npm"), ct).ConfigureAwait(false);
            await File.WriteAllTextAsync(store.Path, "{ damaged", ct).ConfigureAwait(false);
            await AssertThrowsAsync<IOException>(() => store.ApplyAsync(List("sec_b", "other"), ct), "refused").ConfigureAwait(false);
            AssertEqual("{ damaged", await File.ReadAllTextAsync(store.Path, ct).ConfigureAwait(false));
        }

        private static async Task SharedAsync(CancellationToken ct)
        {
            string directory = TestTemp.NewDirectory("held");
            MemoryCredentialStore credentials = new MemoryCredentialStore();
            HostSecretStore first = new HostSecretStore(directory, new SecretProtector(new MasterKeyProvider(credentials, "held", Path.Combine(directory, "held.key"))));
            HarborHeldSecretList list = new HarborHeldSecretList();
            for (int i = 0; i < 12; i++) list.Secrets.Add(new HarborHeldSecretInfo { SecretId = "sec_" + i, Name = "s" + i });
            await first.ApplyAsync(list, ct).ConfigureAwait(false);
            await first.SetAsync("s0", Value, null, ct).ConfigureAwait(false);
            HostSecretStore second = new HostSecretStore(directory, new SecretProtector(new MasterKeyProvider(credentials, "held", Path.Combine(directory, "held.key"))));
            await Task.WhenAll(Enumerable.Range(0, 12).Select(i => (i % 2 == 0 ? first : second).SetAsync("s" + i, Value + i, null, ct))).ConfigureAwait(false);
            for (int i = 0; i < 12; i++) AssertEqual(Value + i, await first.UseAsync("sec_" + i, ct).ConfigureAwait(false));
        }

        private static async Task LinkAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SyslogLogging.LoggingModule logging = VaultFixtures.Logging(out string log);
            HarborService harbors = new HarborService(db.Driver, logging);
            SecretStore vault = new SecretStore(db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)));
            HarborConnectionManager manager = new HarborConnectionManager(harbors, logging, null);
            List<string> crossed = new List<string>();
            HeldSecretService held = new HeldSecretService(db.Driver, vault, logging);
            held.Send = (harborId, list, token) =>
            {
                lock (crossed) crossed.Add(JsonSerializer.Serialize(list));
                return manager.SendHeldSecretListAsync(harborId, list, token);
            };
            manager.HeldSecretsReported = (harborId, report, token) =>
            {
                lock (crossed) crossed.Add(JsonSerializer.Serialize(report));
                return held.ReportedAsync(harborId, report, token);
            };
            vault.OnChanged = held.ChangedAsync;

            HostSecretStore store = NewStore();
            List<HarborCapability> capabilities = new List<HarborCapability> { new HarborCapability { Name = HarborCapabilityFlags.HeldSecrets, Available = true } };
            HarborLinkClient client = new HarborLinkClient("hbr_held", "Rig", capabilities, 1, new LocalHostCommandExecutor(), logging, 0) { HeldSecrets = store, HeldSecretsInterval = TimeSpan.FromMilliseconds(50) };
            LoopbackHarborSession session = await LoopbackHarborSession.ConnectAsync(manager, "hbr_held", client).ConfigureAwait(false);
            Harbor harbor = (await db.Driver.Harbors.ReadAsync("hbr_held", ct).ConfigureAwait(false))!;
            string tenant = Constants.DefaultTenantId;
            harbor.TenantId = tenant;
            await db.Driver.Harbors.UpdateAsync(harbor, ct).ConfigureAwait(false);
            Secret secret = await vault.CreateAsync(new Secret { TenantId = tenant, Name = "npm", Kind = SecretKindEnum.RegistryKey, HarborId = "hbr_held" }, null, "usr_a", ct).ConfigureAwait(false);
            AssertEqual(Secret.LocationHarbor, secret.Location);
            AssertFalse(secret.HasValue);
            await UntilAsync(async () => (await store.ListAsync(ct).ConfigureAwait(false)).Count == 1, "the Harbor hears of it").ConfigureAwait(false);

            DateTime expires = DateTime.UtcNow.AddDays(40);
            AssertTrue(await store.SetAsync("npm", Value, expires, ct).ConfigureAwait(false));
            await UntilAsync(async () => (await vault.ReadAsync(tenant, "npm", ct).ConfigureAwait(false))!.HasValue, "the Admiral hears of the value").ConfigureAwait(false);
            Secret known = (await vault.ReadAsync(tenant, "npm", ct).ConfigureAwait(false))!;
            AssertTrue(Math.Abs((known.ExpiresUtc!.Value - expires).TotalSeconds) < 2, "and of its expiry");
            AssertNull(known.ValuePreview);

            AssertNull(await store.RevealAsync("sec_none", "why", ct).ConfigureAwait(false), "an unknown secret");
            AssertEqual(Value, await store.RevealAsync(secret.Id, "Moving to the new registry", ct).ConfigureAwait(false));
            await UntilAsync(async () => (await db.Driver.Reveals.EnumerateAsync(tenant, null, new EnumerationQuery(), ct).ConfigureAwait(false)).TotalRecords == 1, "the reveal is recorded").ConfigureAwait(false);
            Reveal reveal = (await db.Driver.Reveals.EnumerateAsync(tenant, null, new EnumerationQuery(), ct).ConfigureAwait(false)).Objects.Single();
            AssertEqual("hbr_held", reveal.HarborId);
            AssertEqual("Moving to the new registry", reveal.Reason);
            await UntilAsync(async () => (await store.ReportAsync(ct).ConfigureAwait(false)).Reveals.Count == 0, "and not reported again").ConfigureAwait(false);

            await vault.DeleteAsync(tenant, secret.Id, ct).ConfigureAwait(false);
            await UntilAsync(async () => (await store.ListAsync(ct).ConfigureAwait(false)).Count == 0, "deleted on the computer").ConfigureAwait(false);
            await session.DropAsync().ConfigureAwait(false);
            lock (crossed) AssertFalse(crossed.Any(m => m.Contains(Value, StringComparison.Ordinal)), "no message holds the value");
            if (File.Exists(log)) AssertFalse((await File.ReadAllTextAsync(log, ct).ConfigureAwait(false)).Contains(Value, StringComparison.Ordinal), "nor the log");
        }

        private static async Task RegistryAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            using LocalRegistryHost registry = new LocalRegistryHost { Key = Value, Private = true };
            registry.SeedNpm("widget", "1.0.0", new byte[] { 1, 2, 3 });
            SyslogLogging.LoggingModule logging = VaultFixtures.Logging(out string log);
            SecretProtector protector = new SecretProtector(VaultFixtures.NewKeys(out _));
            db.Driver.Secrets = protector;
            SecretStore vault = new SecretStore(db.Driver, protector);
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, logging), logging, null);
            HostSecretStore store = NewStore();
            ArmadaSettings settings = new ArmadaSettings();
            settings.Publishing.LoopbackOnly = true;
            using HarborRegistryProbeHandler handler = new HarborRegistryProbeHandler(HeldSecretProvider.ForHarbor("hbr_probe", store, new[] { TestTemp.NewDirectory("probe") }, (tenant, request, token) => throw new InvalidOperationException()), settings);
            string answered = "";
            List<HarborCapability> capabilities = new List<HarborCapability> { new HarborCapability { Name = HarborCapabilityFlags.RegistryProbe, Available = true } };
            HarborLinkClient client = new HarborLinkClient("hbr_probe", "Rig", capabilities, 1, new LocalHostCommandExecutor(), logging, 0)
            {
                RegistryProbes = async (request, token) =>
                {
                    HarborRegistryProbeResult result = await handler.HandleAsync(request, token).ConfigureAwait(false);
                    answered += JsonSerializer.Serialize(request) + JsonSerializer.Serialize(result);
                    return result;
                }
            };
            LoopbackHarborSession session = await LoopbackHarborSession.ConnectAsync(manager, "hbr_probe", client).ConfigureAwait(false);
            Harbor harbor = (await db.Driver.Harbors.ReadAsync("hbr_probe", ct).ConfigureAwait(false))!;
            harbor.TenantId = Constants.DefaultTenantId;
            await db.Driver.Harbors.UpdateAsync(harbor, ct).ConfigureAwait(false);
            Secret held = await vault.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "npm", Kind = SecretKindEnum.RegistryKey, HarborId = "hbr_probe" }, null, "usr_a", ct).ConfigureAwait(false);
            Secret stored = await vault.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "kept" }, Value, "usr_a", ct).ConfigureAwait(false);

            using RegistryHttp http = new RegistryHttp(settings);
            RegistryService registries = new RegistryService(db.Driver, settings, new RegistryProbe(settings, http), logging) { Keys = new StandingReleaseKeys(), Harbors = new HarborLinkRegistryProbe(manager) };
            PackageRegistry target = new PackageRegistry { Name = "private", TenantId = Constants.DefaultTenantId, Kind = RegistryKindEnum.Npm, Url = registry.NpmUrl, SecretId = held.Id };

            RegistryProbeResult empty = await registries.ProbeAsync(target, "widget", "1.0.0", "run_a", ct).ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.NeedsCredential, empty.State);
            AssertContains("holds no value", empty.Message);

            HarborHeldSecretList list = new HarborHeldSecretList();
            list.Secrets.Add(new HarborHeldSecretInfo { SecretId = held.Id, Name = "npm" });
            await store.ApplyAsync(list, ct).ConfigureAwait(false);
            await store.SetAsync("npm", Value, null, ct).ConfigureAwait(false);
            RegistryProbeResult present = await registries.ProbeAsync(target, "widget", "1.0.0", "run_a", ct).ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, present.State, present.Message);
            AssertTrue(present.UsedCredential);
            AssertEqual(RegistryVersionStateEnum.Absent, (await registries.ProbeAsync(target, "widget", "2.0.0", "run_a", ct).ConfigureAwait(false)).State);

            // A registry that names the key in its answer does not get it past the Harbor.
            registry.SeedNpm(Value, "1.0.0", new byte[] { 1 });
            RegistryProbeResult echoed = await registries.ProbeAsync(target, Value, "1.0.0", "run_a", ct).ConfigureAwait(false);
            AssertContains("repeated the key", echoed.Message);

            settings.HostedMode = true;
            target.SecretId = stored.Id;
            RegistryProbeResult hosted = await registries.ProbeAsync(target, "widget", "1.0.0", "run_a", ct).ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.NeedsCredential, hosted.State, "a hosted Admiral uses no key of its own");
            AssertContains("Keep the key on a Harbor", hosted.Message);
            settings.HostedMode = false;

            target.SecretId = held.Id;
            await session.DropAsync().ConfigureAwait(false);
            AssertContains("not connected", (await registries.ProbeAsync(target, "widget", "1.0.0", "run_a", ct).ConfigureAwait(false)).Message);
            AssertTrue(answered.Contains("widget", StringComparison.Ordinal), "the Harbor was asked");
            AssertFalse(answered.Replace("\"Package\":\"" + Value, "", StringComparison.Ordinal).Contains(Value, StringComparison.Ordinal), "no message holds the key");
            if (File.Exists(log)) AssertFalse((await File.ReadAllTextAsync(log, ct).ConfigureAwait(false)).Contains(Value, StringComparison.Ordinal), "nor the log");
        }

        private static async Task ForeignAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SyslogLogging.LoggingModule logging = VaultFixtures.Logging(out _);
            SecretStore vault = new SecretStore(db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)));
            await db.Driver.Harbors.CreateAsync(new Harbor { Id = "hbr_one", Name = "one", TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }, ct).ConfigureAwait(false);
            Secret other = await vault.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "theirs", HarborId = "hbr_two" }, null, null, ct).ConfigureAwait(false);
            HarborHeldSecretReport report = new HarborHeldSecretReport();
            report.Secrets.Add(new HarborHeldSecretState { SecretId = other.Id, ValueSetUtc = DateTime.UtcNow });
            report.Reveals.Add(new HarborHeldSecretReveal { RevealId = Constants.RevealIdPrefix + "x", SecretId = other.Id, Reason = "r", RevealedUtc = DateTime.UtcNow });
            HarborHeldSecretList list = (await new HeldSecretService(db.Driver, vault, logging).ReportedAsync("hbr_one", report, ct).ConfigureAwait(false))!;
            AssertEqual(0, list.Secrets.Count);
            AssertFalse((await vault.ReadAsync(Constants.DefaultTenantId, "theirs", ct).ConfigureAwait(false))!.HasValue);
            AssertEqual(0L, (await db.Driver.Reveals.EnumerateAsync(null, null, new EnumerationQuery(), ct).ConfigureAwait(false)).TotalRecords);
        }

        private static async Task UnlockAsync(CancellationToken ct)
        {
            foreach (string answer in new[] { "", "refused", "unlocked?", "Unlocked" })
                AssertFalse(await new Armada.Core.Hosting.HostUnlock((start, token) => Task.FromResult(answer)).AskAsync("show a value", ct).ConfigureAwait(false), "'" + answer + "'");
            AssertFalse(await new Armada.Core.Hosting.HostUnlock((start, token) => throw new System.ComponentModel.Win32Exception(2)).AskAsync("show a value", ct).ConfigureAwait(false), "no such program");
            AssertTrue(await new Armada.Core.Hosting.HostUnlock((start, token) => Task.FromResult("unlocked\n")).AskAsync("show a value", ct).ConfigureAwait(false));
        }

        private static HostSecretStore NewStore()
        {
            string directory = TestTemp.NewDirectory("held");
            return new HostSecretStore(directory, new SecretProtector(new MasterKeyProvider(new MemoryCredentialStore(), "held", Path.Combine(directory, "held.key"))));
        }

        private static HarborHeldSecretList List(string id, string name)
        {
            return new HarborHeldSecretList { Secrets = new List<HarborHeldSecretInfo> { new HarborHeldSecretInfo { SecretId = id, Name = name } } };
        }

        private static async Task UntilAsync(Func<Task<bool>> condition, string what)
        {
            for (int i = 0; i < 200; i++)
            {
                if (await condition().ConfigureAwait(false)) return;
                await Task.Delay(50).ConfigureAwait(false);
            }

            AssertTrue(false, what);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
