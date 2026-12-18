namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The secret store (AG-4.1): values encrypted under the master key and bound to their record, never returned by a list
    /// or read, names unique in a tenant, peer credentials found by hash.
    /// </summary>
    public sealed class SecretStoreSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretStore";
        private const string Value = "ghp_vault-test-value-0123456789";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secret store", new List<TestCaseDescriptor>
            {
                Case("no_list_or_read_returns_a_value", "A list, a read and the stored row never hold the value; the preview is the last four characters", TestTags.Positive, NoValueAsync),
                Case("value_is_bound_to_its_record_and_key", "A value opens only for its own secret and master key", TestTags.Negative, BoundAsync),
                Case("names_are_checked_and_unique_per_tenant", "Bad names, values and duplicates are refused; another tenant has its own names", TestTags.Negative, NamesAsync),
                Case("replacing_the_value_and_renaming", "An update replaces the value and keeps what was left out", TestTags.Positive, UpdateAsync),
                Case("peer_credentials_are_found_by_hash", "A peer credential is found by its value through a hash; other kinds are not", TestTags.Positive, PeerAsync),
                Case("delete_removes_its_reveal_scopes", "Deleting a secret removes the scopes that name it", TestTags.Positive, DeleteAsync)
            });
        }

        private static async Task NoValueAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out _);
            Secret created = await store.CreateAsync("ten_vaulta", "registry-key", SecretKindEnum.Token, Value, "npm", "usr_a", ct).ConfigureAwait(false);
            AssertStartsWith(Constants.SecretIdPrefix, created.Id);
            AssertTrue(created.HasValue);
            AssertEqual("6789", created.ValuePreview);
            AssertEqual("Admiral", created.Location);

            Secret? read = await store.ReadAsync("ten_vaulta", "registry-key", ct).ConfigureAwait(false);
            AssertNotNull(read);
            EnumerationResult<Secret> page = await store.EnumerateAsync("ten_vaulta", new EnumerationQuery(), ct).ConfigureAwait(false);
            AssertEqual(1, page.Objects.Count);
            foreach (object shown in new object[] { created, read, page })
            {
                string json = JsonSerializer.Serialize(shown);
                AssertFalse(json.Contains(Value, StringComparison.Ordinal), "no value in " + shown.GetType().Name);
                AssertFalse(json.Contains("EncryptedValue", StringComparison.Ordinal), "no ciphertext in " + shown.GetType().Name);
            }

            AssertFalse(read.EncryptedValue!.Contains(Value, StringComparison.Ordinal), "the stored row is encrypted");
            AssertEqual(Value, await store.UseAsync("ten_vaulta", created.Id, ct).ConfigureAwait(false), "the Admiral reads it for its own use");

            Secret key = await store.CreateAsync("ten_vaulta", "signing", SecretKindEnum.SigningKey, Value, null, "usr_a", ct).ConfigureAwait(false);
            AssertNull(key.ValuePreview, "a signing key shows no characters");
            Secret shortOne = await store.CreateAsync("ten_vaulta", "pin", SecretKindEnum.Password, "12345", null, "usr_a", ct).ConfigureAwait(false);
            AssertNull(shortOne.ValuePreview, "a short value shows no characters");
        }

        private static async Task BoundAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out string keyFile);
            Secret a = await store.CreateAsync("ten_vaulta", "a", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            Secret b = await store.CreateAsync("ten_vaulta", "b", SecretKindEnum.Token, "another-value-entirely", null, null, ct).ConfigureAwait(false);
            b.EncryptedValue = a.EncryptedValue;
            AssertNull(await store.ReadValueAsync(b, ct).ConfigureAwait(false), "a value copied onto another secret does not open");

            SecretStore otherKey = new SecretStore(db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault-other", Path.Combine(TestTemp.NewDirectory("vault"), "master.key"))));
            Secret? stored = await db.Driver.VaultSecrets.ReadByIdAsync(a.Id, ct).ConfigureAwait(false);
            AssertNotNull(stored);
            AssertNull(await otherKey.ReadValueAsync(stored, ct).ConfigureAwait(false), "another master key does not open it");
            AssertEqual(Value, await store.ReadValueAsync(stored, ct).ConfigureAwait(false), "its own key does");
            AssertTrue(File.Exists(keyFile), "the key is in its own file, not in the database");
        }

        private static async Task NamesAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out _);
            foreach (string bad in new[] { "", "has space", "sec_looks_like_an_id", new string('a', Secret.MaxNameLength + 1), "semi;colon" })
                await AssertThrowsAsync<ArgumentException>(() => store.CreateAsync("ten_vaulta", bad, SecretKindEnum.Token, Value, null, null, ct), "name '" + bad + "'").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => store.CreateAsync("ten_vaulta", "empty", SecretKindEnum.Token, "", null, null, ct), "empty value").ConfigureAwait(false);
            await AssertThrowsAsync<ArgumentException>(() => store.CreateAsync("ten_vaulta", "big", SecretKindEnum.Token, new string('x', Secret.MaxValueLength + 1), null, null, ct), "value too long").ConfigureAwait(false);

            await store.CreateAsync("ten_vaulta", "deploy.key-1_x", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            await AssertThrowsAsync<DuplicateEntityException>(() => store.CreateAsync("ten_vaulta", "deploy.key-1_x", SecretKindEnum.Token, Value, null, null, ct), "same name, same tenant").ConfigureAwait(false);
            Secret other = await store.CreateAsync("ten_vaultb", "deploy.key-1_x", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            AssertNull(await store.ReadAsync("ten_vaulta", other.Id, ct).ConfigureAwait(false), "another tenant's secret is not found by id");
            EnumerationResult<Secret> mine = await store.EnumerateAsync("ten_vaulta", new EnumerationQuery(), ct).ConfigureAwait(false);
            AssertEqual(1, mine.Objects.Count, "a tenant lists only its own");
        }

        private static async Task UpdateAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out _);
            Secret created = await store.CreateAsync("ten_vaulta", "ci", SecretKindEnum.Token, Value, "ci token", "usr_a", ct).ConfigureAwait(false);
            string before = created.EncryptedValue!;
            Secret renamed = await store.UpdateAsync(created, "ci-renamed", null, null, "usr_b", ct).ConfigureAwait(false);
            AssertEqual("ci-renamed", renamed.Name);
            AssertEqual("ci token", renamed.Description);
            AssertEqual(before, renamed.EncryptedValue, "the value is kept");
            AssertEqual("usr_a", renamed.ValueSetByUserId);

            Secret replaced = await store.UpdateAsync(renamed, null, null, "replacement-value-9876", "usr_b", ct).ConfigureAwait(false);
            AssertEqual("usr_b", replaced.ValueSetByUserId);
            AssertEqual("9876", replaced.ValuePreview);
            AssertEqual("replacement-value-9876", await store.UseAsync("ten_vaulta", "ci-renamed", ct).ConfigureAwait(false));
        }

        private static async Task PeerAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out _);
            Secret peer = await store.CreateAsync("ten_vaulta", "peer-in", SecretKindEnum.PeerCredential, "peer-credential-value-1", null, null, ct).ConfigureAwait(false);
            await store.CreateAsync("ten_vaulta", "token", SecretKindEnum.Token, "token-value-not-a-peer", null, null, ct).ConfigureAwait(false);
            AssertFalse(peer.LookupHash!.Contains("peer-credential", StringComparison.Ordinal), "the hash is not the value");
            Secret? found = await store.FindPeerCredentialAsync("peer-credential-value-1", ct).ConfigureAwait(false);
            AssertNotNull(found);
            AssertEqual(peer.Id, found.Id);
            AssertNull(await store.FindPeerCredentialAsync("token-value-not-a-peer", ct).ConfigureAwait(false), "a token is not a peer credential");
            AssertNull(await store.FindPeerCredentialAsync("unknown", ct).ConfigureAwait(false));
        }

        private static async Task DeleteAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = NewStore(db.Driver, out _);
            Secret secret = await store.CreateAsync("ten_vaulta", "gone", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            await db.Driver.SecretRevealScopes.ReplaceAsync("ten_vaulta", "crd_vault1", new List<SecretRevealScope>
            {
                new SecretRevealScope { CredentialId = "crd_vault1", SecretId = secret.Id, TenantId = "ten_vaulta", ScopedByUserId = "usr_a" }
            }, ct).ConfigureAwait(false);
            AssertEqual(1, (await db.Driver.SecretRevealScopes.EnumerateBySecretAsync(secret.Id, ct).ConfigureAwait(false)).Count);
            AssertFalse(await store.DeleteAsync("ten_vaultb", secret.Id, ct).ConfigureAwait(false), "another tenant cannot delete it");
            AssertTrue(await store.DeleteAsync("ten_vaulta", secret.Id, ct).ConfigureAwait(false));
            AssertEqual(0, (await db.Driver.SecretRevealScopes.EnumerateBySecretAsync(secret.Id, ct).ConfigureAwait(false)).Count, "its scopes are gone");
            AssertNull(await store.ReadAsync("ten_vaulta", secret.Id, ct).ConfigureAwait(false));
        }

        private static SecretStore NewStore(DatabaseDriver database, out string keyFile)
        {
            keyFile = Path.Combine(TestTemp.NewDirectory("vault"), "master.key");
            return new SecretStore(database, new SecretProtector(new MasterKeyProvider(null, "vault", keyFile)));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
