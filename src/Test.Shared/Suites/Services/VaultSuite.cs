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
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The vault completed (AG-8.1): changing the master key and what an interruption leaves, the history of a value, expiry, and
    /// where a value may live.
    /// </summary>
    public sealed class VaultSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Vault";
        private const string Value = "canary-vault-value-5f0c71";
        private const string Newer = "canary-vault-value-second-88";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Vault", new List<TestCaseDescriptor>
            {
                Case("master_key_changes", "A new master key opens every secret and token, and the old key is gone", TestTags.Positive, ChangeAsync),
                Case("interrupted_change_loses_nothing", "A change stopped at each point keeps every value readable and is finished at the next start", TestTags.Negative, InterruptedAsync),
                Case("writes_during_a_change_survive", "A value written while the key changes is kept", TestTags.Positive, ConcurrentAsync),
                Case("read_only_key_is_not_changed", "A key file the Admiral cannot write is left alone and nothing is encrypted again", TestTags.Negative, ReadOnlyAsync),
                Case("history_names_who_and_when", "Replacing a value records who and when, never a value, and forgets the old expiry", TestTags.Positive, HistoryAsync),
                Case("expiry_stages", "A secret is in notice at a quarter of its life, urgent at three days, then expired", TestTags.Positive, ExpiryAsync),
                Case("placement_policy", "Hosted Admirals keep no value for runs, and only a global admin makes the Admiral's host read something", TestTags.Negative, PlacementAsync)
            });
        }

        private static async Task ChangeAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            MasterKeyProvider keys = VaultFixtures.NewKeys(out string file);
            SecretProtector protector = new SecretProtector(keys);
            SecretStore store = new SecretStore(db.Driver, protector);
            Secret secret = await store.CreateAsync("ten_vault", "registry", SecretKindEnum.RegistryKey, Value, null, "usr_a", ct).ConfigureAwait(false);
            string before = (await db.Driver.VaultSecrets.ReadByIdAsync(secret.Id, ct).ConfigureAwait(false))!.EncryptedValue!;
            string oldKey = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);

            MasterKeyChange change = await new MasterKeyChangeService(db.Driver, keys, VaultFixtures.Logging(out string log)).ChangeAsync(ct).ConfigureAwait(false);
            AssertEqual(1, change.Secrets);
            AssertNotEqual(oldKey, await File.ReadAllTextAsync(file, ct).ConfigureAwait(false), "another key");
            AssertFalse(File.Exists(file + ".next"), "only one key is left");
            string after = (await db.Driver.VaultSecrets.ReadByIdAsync(secret.Id, ct).ConfigureAwait(false))!.EncryptedValue!;
            AssertNotEqual(before, after);

            SecretStore next = new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", file)));
            AssertEqual(Value, await next.UseAsync("ten_vault", "registry", ct).ConfigureAwait(false), "the next start opens it");
            AssertNull(await protector.RevealAsync(SecretStore.Purpose, secret.Id, before, ct).ConfigureAwait(false), "what an older backup holds needs the old key");
            string text = File.Exists(log) ? await File.ReadAllTextAsync(log, ct).ConfigureAwait(false) : "";
            AssertFalse(text.Contains(Value, StringComparison.Ordinal) || text.Contains(oldKey, StringComparison.Ordinal), "nothing in the log");
        }

        private static async Task InterruptedAsync(CancellationToken ct)
        {
            // 0: stopped after the new key was made. 1: after one of two values. 2: after both, before the old key went.
            for (int stopAfter = 0; stopAfter <= 2; stopAfter++)
            {
                using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                MasterKeyProvider keys = VaultFixtures.NewKeys(out string file);
                SecretStore store = new SecretStore(db.Driver, new SecretProtector(keys));
                List<Secret> secrets = new List<Secret>
                {
                    await store.CreateAsync("ten_vault", "one", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false),
                    await store.CreateAsync("ten_vault", "two", SecretKindEnum.Token, Newer, null, null, ct).ConfigureAwait(false)
                };
                await keys.BeginChangeAsync(ct).ConfigureAwait(false);
                SecretProtector changing = new SecretProtector(keys);
                foreach (Secret secret in secrets.Take(stopAfter))
                {
                    string stored = (await db.Driver.VaultSecrets.ReadByIdAsync(secret.Id, ct).ConfigureAwait(false))!.EncryptedValue!;
                    string value = (await changing.RevealAsync(SecretStore.Purpose, secret.Id, stored, ct).ConfigureAwait(false))!;
                    AssertTrue(await db.Driver.VaultSecrets.ReplaceEncryptedAsync(secret.Id, stored, await changing.ProtectAsync(SecretStore.Purpose, secret.Id, value, ct).ConfigureAwait(false), ct).ConfigureAwait(false));
                }

                // A new process.
                MasterKeyProvider restarted = new MasterKeyProvider(null, "vault", file);
                SecretStore after = new SecretStore(db.Driver, new SecretProtector(restarted));
                AssertEqual(Value, await after.UseAsync("ten_vault", "one", ct).ConfigureAwait(false), "readable before the change is finished, at " + stopAfter);
                AssertEqual(Newer, await after.UseAsync("ten_vault", "two", ct).ConfigureAwait(false), "the second, at " + stopAfter);
                MasterKeyChangeService service = new MasterKeyChangeService(db.Driver, restarted, VaultFixtures.Logging(out _));
                AssertNotNull(await service.ResumeAsync(ct).ConfigureAwait(false), "the start finishes it");
                AssertNull(await service.ResumeAsync(ct).ConfigureAwait(false), "once");
                AssertFalse(File.Exists(file + ".next"));
                SecretStore last = new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", file)));
                AssertEqual(Value, await last.UseAsync("ten_vault", "one", ct).ConfigureAwait(false), "after it, at " + stopAfter);
                AssertEqual(Newer, await last.UseAsync("ten_vault", "two", ct).ConfigureAwait(false));
            }
        }

        private static async Task ConcurrentAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            MasterKeyProvider keys = VaultFixtures.NewKeys(out string file);
            SecretStore store = new SecretStore(db.Driver, new SecretProtector(keys));
            for (int i = 0; i < 30; i++) await store.CreateAsync("ten_vault", "s" + i, SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            Task<MasterKeyChange> change = Task.Run(() => new MasterKeyChangeService(db.Driver, keys, VaultFixtures.Logging(out _)).ChangeAsync(ct), ct);
            for (int i = 0; i < 30; i += 3)
            {
                Secret secret = (await store.ReadAsync("ten_vault", "s" + i, ct).ConfigureAwait(false))!;
                await store.UpdateAsync(secret, null, null, Newer + i, "usr_b", ct).ConfigureAwait(false);
            }

            await change.ConfigureAwait(false);
            SecretStore after = new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", file)));
            for (int i = 0; i < 30; i++) AssertEqual(i % 3 == 0 ? Newer + i : Value, await after.UseAsync("ten_vault", "s" + i, ct).ConfigureAwait(false), "s" + i);
        }

        private static async Task ReadOnlyAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            MasterKeyProvider keys = VaultFixtures.NewKeys(out string file);
            SecretStore store = new SecretStore(db.Driver, new SecretProtector(keys));
            await store.CreateAsync("ten_vault", "one", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            string key = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
            File.SetUnixFileMode(file, UnixFileMode.UserRead);
            MasterKeyProvider mounted = new MasterKeyProvider(null, "vault", file);
            await mounted.GetKeyAsync(ct).ConfigureAwait(false);
            File.SetUnixFileMode(file, UnixFileMode.UserRead);
            await AssertThrowsAsync<MasterKeyUnavailableException>(() => new MasterKeyChangeService(db.Driver, mounted, VaultFixtures.Logging(out _)).ChangeAsync(ct), "read-only").ConfigureAwait(false);
            AssertEqual(key, await File.ReadAllTextAsync(file, ct).ConfigureAwait(false));
            AssertEqual(Value, await store.UseAsync("ten_vault", "one", ct).ConfigureAwait(false));
        }

        private static async Task HistoryAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = new SecretStore(db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)));
            Secret secret = await store.CreateAsync(new Secret { TenantId = "ten_vault", Name = "npm", Kind = SecretKindEnum.RegistryKey, ExpiresUtc = DateTime.UtcNow.AddDays(30) }, Value, "usr_a", ct).ConfigureAwait(false);
            AssertNotNull(secret.ExpiresUtc);
            secret = await store.UpdateAsync(secret, new SecretChange { Description = "npm" }, "usr_c", ct).ConfigureAwait(false);
            AssertNotNull(secret.ExpiresUtc, "a description changes no expiry");
            secret = await store.UpdateAsync(secret, new SecretChange { Value = Newer }, "usr_b", ct).ConfigureAwait(false);
            AssertNull(secret.ExpiresUtc, "the old value's expiry is not the new one's");
            List<SecretValueChange> changes = await db.Driver.VaultSecrets.ReadChangesAsync(secret.Id, 100, ct).ConfigureAwait(false);
            AssertEqual("usr_b,usr_a", String.Join(",", changes.Select(c => c.SetByUserId)), "newest first");
            string json = JsonSerializer.Serialize(changes) + JsonSerializer.Serialize(secret);
            AssertFalse(json.Contains(Value, StringComparison.Ordinal) || json.Contains(Newer, StringComparison.Ordinal), "no value");
            AssertEqual(Newer, await store.UseAsync("ten_vault", "npm", ct).ConfigureAwait(false));
            AssertTrue(await store.DeleteAsync("ten_vault", secret.Id, ct).ConfigureAwait(false));
            AssertEqual(0, (await db.Driver.VaultSecrets.ReadChangesAsync(secret.Id, 100, ct).ConfigureAwait(false)).Count, "the history goes with it");
        }

        private static Task ExpiryAsync(CancellationToken ct)
        {
            DateTime now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Secret secret = new Secret { ValueSetUtc = now.AddDays(-60), ExpiresUtc = now.AddDays(30) };
            AssertEqual(SecretExpiryStageEnum.None, SecretExpiry.StageOf(secret, now));
            AssertEqual(SecretExpiryStageEnum.Notice, SecretExpiry.StageOf(secret, now.AddDays(8)));
            AssertEqual(SecretExpiryStageEnum.Urgent, SecretExpiry.StageOf(secret, now.AddDays(27)));
            AssertEqual(SecretExpiryStageEnum.Expired, SecretExpiry.StageOf(secret, now.AddDays(30)));
            AssertEqual(SecretExpiryStageEnum.None, SecretExpiry.StageOf(new Secret(), now), "no expiry");
            return Task.CompletedTask;
        }

        private static Task PlacementAsync(CancellationToken ct)
        {
            Secret key = new Secret { Kind = SecretKindEnum.RegistryKey };
            AssertNotNull(SecretPlacementPolicy.Refuse(key, true, true), "hosted, for runs");
            AssertNull(SecretPlacementPolicy.Refuse(key, false, false), "self-hosted");
            AssertNull(SecretPlacementPolicy.Refuse(new Secret { Kind = SecretKindEnum.WebhookSecret }, true, false), "hosted, for the Admiral itself");
            Secret onHarbor = new Secret { Kind = SecretKindEnum.RegistryKey, HarborId = "hbr_a", Provider = SecretProviderEnum.OnePassword };
            AssertNull(SecretPlacementPolicy.Refuse(onHarbor, true, false), "on a Harbor");
            foreach (SecretProviderEnum provider in Enum.GetValues<SecretProviderEnum>().Where(p => p != SecretProviderEnum.Stored))
            {
                Secret here = new Secret { Provider = provider };
                AssertNotNull(SecretPlacementPolicy.Refuse(here, true, true), "hosted: " + provider);
                AssertNotNull(SecretPlacementPolicy.Refuse(here, false, false), "a tenant admin: " + provider);
                AssertNull(SecretPlacementPolicy.Refuse(here, false, true), "a global admin: " + provider);
            }

            AssertFalse(SecretPlacementPolicy.MayDeliver(key, true));
            AssertTrue(SecretPlacementPolicy.MayDeliver(onHarbor, true) && SecretPlacementPolicy.MayDeliver(key, false));
            return Task.CompletedTask;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
