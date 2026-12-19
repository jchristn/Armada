namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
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
    /// What migrations 271 and 273 do to the keys and workflow inputs of a 1.x database, on the configured provider.
    /// </summary>
    public sealed class VaultUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.VaultUpgrade";
        private const string Key = "canary-endpoint-key-of-1x";
        private const string Token = "canary-github-token-of-1x";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Vault upgrade", new List<TestCaseDescriptor>
            {
                Case("keys_move_into_the_vault", "Endpoint keys, vessel tokens and workflow inputs of 1.x keep working, and no column holds a value", TestTags.Positive, MoveAsync),
                Case("stopped_half_way", "A row that moved before an interruption is not moved twice", TestTags.Negative, InterruptedAsync),
                Case("no_master_key_changes_nothing", "Without a master key the upgrade stops and every value is where it was", TestTags.Negative, NoKeyAsync),
                Case("a_value_that_does_not_open_stops_the_removal", "The columns stay when a value in the vault is not the one they hold", TestTags.Negative, WrongValueAsync)
            });
        }

        private static async Task MoveAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("move", ct).ConfigureAwait(false);
            SecretProtector secrets = new SecretProtector(VaultFixtures.NewKeys(out _));
            using (DatabaseDriver driver = Driver(isolated, secrets))
            {
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                await AssertMovedAsync(driver, secrets, ct).ConfigureAwait(false);
                WorkflowProfile profile = (await driver.WorkflowProfiles.ReadAsync("wfp_old", null, ct).ConfigureAwait(false))!;
                AssertEqual("EnvironmentVariable:NPM_TOKEN,FilePath:/run/key", String.Join(",", profile.RequiredInputs.Select(i => i.Provider + ":" + i.Key)));
            }

            string columns = String.Join("\n", await isolated.SnapshotSchemaAsync(ct).ConfigureAwait(false));
            foreach (string gone in new[] { "github_token_override", "required_secrets_json" }) AssertFalse(columns.Contains(gone, StringComparison.Ordinal), gone);
            if (isolated.SqlitePath == null) return;
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            foreach (string file in Directory.GetFiles(Path.GetDirectoryName(isolated.SqlitePath)!, Path.GetFileName(isolated.SqlitePath) + "*"))
            {
                string bytes = Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, ct).ConfigureAwait(false));
                AssertFalse(bytes.Contains(Key, StringComparison.Ordinal) || bytes.Contains(Token, StringComparison.Ordinal), "no freed page holds a value: " + Path.GetFileName(file));
            }
        }

        private static async Task InterruptedAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("stop", ct).ConfigureAwait(false);
            SecretProtector secrets = new SecretProtector(VaultFixtures.NewKeys(out _));
            string moved = await secrets.ProtectAsync(SecretStore.Purpose, "sec_moved", Key, ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("INSERT INTO secrets (id, tenant_id, name, kind, encrypted_value, value_set_utc, created_utc, last_update_utc, provider) VALUES ('sec_moved', '" + Constants.DefaultTenantId
                + "', 'model-endpoint.mep_old.api-key', 'Token', '" + moved + "', '2026-01-01 00:00:00', '2026-01-01 00:00:00', '2026-01-01 00:00:00', 'Stored')", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("UPDATE model_endpoints SET api_key_secret_id = 'sec_moved' WHERE id = 'mep_old'", ct).ConfigureAwait(false);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            using DatabaseDriver driver = Driver(isolated, secrets);
            await driver.InitializeAsync(ct).ConfigureAwait(false);
            await AssertMovedAsync(driver, secrets, ct).ConfigureAwait(false);
        }

        private static async Task NoKeyAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("nokey", ct).ConfigureAwait(false);
            using (DatabaseDriver driver = Driver(isolated, null))
                await AssertThrowsAsync<MasterKeyUnavailableException>(() => driver.InitializeAsync(ct), "stopped").ConfigureAwait(false);
            AssertEqual(Key, (await isolated.QueryStringsAsync("SELECT api_key FROM model_endpoints WHERE id = 'mep_old' AND api_key_secret_id IS NULL", ct).ConfigureAwait(false)).Single());
            SecretProtector secrets = new SecretProtector(VaultFixtures.NewKeys(out _));
            using DatabaseDriver keyed = Driver(isolated, secrets);
            await keyed.InitializeAsync(ct).ConfigureAwait(false);
            await AssertMovedAsync(keyed, secrets, ct).ConfigureAwait(false);
        }

        private static async Task WrongValueAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("wrong", ct).ConfigureAwait(false);
            SecretProtector secrets = new SecretProtector(VaultFixtures.NewKeys(out _));
            string wrong = await secrets.ProtectAsync(SecretStore.Purpose, "sec_wrong", "canary-something-else", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("INSERT INTO secrets (id, tenant_id, name, kind, encrypted_value, value_set_utc, created_utc, last_update_utc, provider) VALUES ('sec_wrong', '" + Constants.DefaultTenantId
                + "', 'vessel.vsl_old.github-token', 'Token', '" + wrong + "', '2026-01-01 00:00:00', '2026-01-01 00:00:00', '2026-01-01 00:00:00', 'Stored')", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("UPDATE vessels SET github_token_secret_id = 'sec_wrong' WHERE id = 'vsl_old'", ct).ConfigureAwait(false);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            Exception? stopped = null;
            using (DatabaseDriver driver = Driver(isolated, secrets))
            {
                try
                {
                    await driver.InitializeAsync(ct).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    stopped = ex;
                }
            }

            AssertEqual(Token, (await isolated.QueryStringsAsync("SELECT github_token_override FROM vessels WHERE id = 'vsl_old'", ct).ConfigureAwait(false)).Single(), "the value is still there");
            AssertFalse((stopped?.ToString() ?? "").Contains("canary-", StringComparison.Ordinal), "and no message shows one");
        }

        private static async Task AssertMovedAsync(DatabaseDriver driver, ISecretProtector secrets, CancellationToken ct)
        {
            ModelEndpoint endpoint = (await driver.ModelEndpoints.ReadAsync("mep_old", ct).ConfigureAwait(false))!;
            AssertEqual(Key, endpoint.ApiKey, "the endpoint has its key");
            SecretStore store = new SecretStore(driver, secrets);
            AssertEqual(Key, await store.UseAsync(Constants.DefaultTenantId, "model-endpoint.mep_old.api-key", ct).ConfigureAwait(false));
            AssertEqual(Token, await store.UseAsync(Constants.DefaultTenantId, "vessel.vsl_old.github-token", ct).ConfigureAwait(false));
            AssertTrue((await driver.Vessels.ReadAsync("vsl_old", ct).ConfigureAwait(false))!.HasGitHubTokenOverride);
            AssertEqual(2L, (await store.EnumerateAsync(null, new EnumerationQuery(), ct).ConfigureAwait(false)).TotalRecords, "one secret each");
        }

        /// <summary>
        /// A database of a 1.x release with a value in each of the columns, its ledger back before migration 270.
        /// </summary>
        private static async Task<IsolatedTestDatabase> SeededAsync(string label, CancellationToken ct)
        {
            IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("vaultupgrade" + label, TestTemp.NewDirectory("vault_upgrade"), ct).ConfigureAwait(false);
            using (DatabaseDriver driver = Driver(isolated, new SecretProtector(VaultFixtures.NewKeys(out _))))
            {
                driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>());
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                await driver.ModelEndpoints.CreateAsync(new ModelEndpoint { Id = "mep_old", TenantId = Constants.DefaultTenantId, Name = "old", BaseUrl = "http://127.0.0.1:9" }, ct).ConfigureAwait(false);
                await driver.Vessels.CreateAsync(new Vessel("old", "https://example.com/old.git") { Id = "vsl_old", TenantId = Constants.DefaultTenantId }, ct).ConfigureAwait(false);
                await driver.WorkflowProfiles.CreateAsync(new WorkflowProfile { Id = "wfp_old", TenantId = Constants.DefaultTenantId, Name = "old" }, ct).ConfigureAwait(false);
            }

            await isolated.QueryStringsAsync("UPDATE model_endpoints SET api_key = '" + Key + "' WHERE id = 'mep_old'", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("UPDATE vessels SET github_token_override = '" + Token + "' WHERE id = 'vsl_old'", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("UPDATE workflow_profiles SET required_secrets_json = '[\"NPM_TOKEN\",\"file:/run/key\"]', required_inputs_json = NULL WHERE id = 'wfp_old'", ct).ConfigureAwait(false);
            // The last thing a migration makes tells whether it ran.
            await isolated.QueryStringsAsync("DROP INDEX idx_vessels_github_token_secret", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("DELETE FROM schema_migrations WHERE version >= 270", ct).ConfigureAwait(false);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            return isolated;
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, ISecretProtector? secrets)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, VaultFixtures.Logging(out _));
            driver.Secrets = secrets;
            return driver;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
