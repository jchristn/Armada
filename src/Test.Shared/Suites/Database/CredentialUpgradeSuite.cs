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
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What migration 173 does to the tokens and the default sign-in of a 1.x database, on the configured provider.
    /// </summary>
    public sealed class CredentialUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.CredentialUpgrade";
        private const string OldToken = "canary-token-of-a-1x-release-opens-nothing";

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Credential upgrade", new List<TestCaseDescriptor>
            {
                Case("tokens_are_hashed_and_keep_working", "A 1.x token keeps working, is stored as a hash and an encrypted copy, and nowhere in the clear", TestTags.Positive, TokensAsync),
                Case("default_sign_in_is_retired", "The default token and the default password stop working, and a one-time code lets the administrator in", TestTags.Negative, DefaultsAsync),
                Case("own_password_stays", "An administrator who changed the password keeps it and gets no code", TestTags.Positive, OwnPasswordAsync),
                Case("no_master_key_no_upgrade", "Without a master key the upgrade stops before it changes a token", TestTags.Negative, NoKeyAsync)
            });
        }

        private static async Task TokensAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("tokens", Constants.DefaultUserPassword, ct).ConfigureAwait(false);
            SecretProtector secrets = Secrets();
            using (DatabaseDriver driver = Driver(isolated, secrets))
            {
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                Credential kept = (await driver.Credentials.ReadByBearerTokenAsync(OldToken, ct).ConfigureAwait(false))!;
                AssertEqual("crd_script", kept.Id, "found by its value");
                AssertTrue(kept.Active && kept.IssuedBeforeUpgrade, "active and marked");
                AssertEqual(CredentialKindEnum.Personal, kept.Kind);
                AssertEqual(OldToken, await new CredentialService(driver, secrets).RevealAsync(kept, ct).ConfigureAwait(false), "the encrypted copy");

                List<Credential> rotated = (await new CredentialService(driver, secrets).RotateIssuedBeforeUpgradeAsync(null, ct).ConfigureAwait(false)).Rotated;
                AssertEqual("crd_script", String.Join(",", rotated.Select(c => c.Id)), "the retired default token is not brought back");
                AssertNull(await driver.Credentials.ReadByBearerTokenAsync(OldToken, ct).ConfigureAwait(false), "the old value is refused after the rotation");
                Credential renewed = (await driver.Credentials.ReadByIdAsync("crd_script", ct).ConfigureAwait(false))!;
                string value = (await new CredentialService(driver, secrets).RevealAsync(renewed, ct).ConfigureAwait(false))!;
                AssertNotEqual(OldToken, value);
                AssertNotNull(await driver.Credentials.ReadByBearerTokenAsync(value, ct).ConfigureAwait(false), "the new one works");
                AssertNotEqual(value, rotated[0].BearerToken, "the list of replaced tokens shows no value");

                UpgradeReport report = (await driver.UpgradeReports.ReadLatestAsync(ct).ConfigureAwait(false))!;
                AssertTrue(report.Detail.Findings.Any(f => f.Kind == UpgradeFindingKindEnum.TokensInBackup), "the report says the backup holds them");
            }

            string columns = String.Join("\n", await isolated.SnapshotSchemaAsync(ct).ConfigureAwait(false));
            AssertFalse(columns.Contains("bearer_token", StringComparison.Ordinal), "the column is gone");
            AssertFalse(columns.Contains("tenant_create_requests", StringComparison.Ordinal), "kept answers are gone");
            if (isolated.SqlitePath != null)
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                foreach (string file in Directory.GetFiles(Path.GetDirectoryName(isolated.SqlitePath)!, Path.GetFileName(isolated.SqlitePath) + "*"))
                    AssertFalse(Encoding.Latin1.GetString(await File.ReadAllBytesAsync(file, ct).ConfigureAwait(false)).Contains(OldToken, StringComparison.Ordinal), "no freed page holds the token: " + Path.GetFileName(file));
            }
        }

        private static async Task DefaultsAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("defaults", Constants.DefaultUserPassword, ct).ConfigureAwait(false);
            using DatabaseDriver driver = Driver(isolated, Secrets());
            await driver.InitializeAsync(ct).ConfigureAwait(false);
            AssertNull(await driver.Credentials.ReadByBearerTokenAsync(Constants.DefaultBearerToken, ct).ConfigureAwait(false), "default token");
            AssertFalse((await driver.Credentials.ReadAsync(Constants.DefaultTenantId, "crd_default", ct).ConfigureAwait(false))!.Active, "its row is inactive");
            UserMaster admin = (await driver.Users.ReadByIdAsync(Constants.DefaultUserId, ct).ConfigureAwait(false))!;
            AssertFalse(admin.VerifyPassword(Constants.DefaultUserPassword), "default password");
            AssertFalse(admin.HasPassword(), "no password");

            string directory = TestTemp.NewDirectory("first");
            FirstCredentialService first = new FirstCredentialService(driver, Quiet(), directory);
            FirstSignIn shown = (await first.EnsureAsync(null, ct).ConfigureAwait(false))!;
            AssertNull(shown.Password, "a code, not a password");
            AssertNotNull(shown.Code);
            FirstSignIn again = (await first.EnsureAsync(null, ct).ConfigureAwait(false))!;
            CredentialService credentials = new CredentialService(driver, Secrets());
            AssertNull(await credentials.RedeemAsync(shown.Code, OneTimeCodeKindEnum.SignIn, ct).ConfigureAwait(false), "a later start replaces the code");
            AssertNull(await credentials.RedeemAsync(again.Code, OneTimeCodeKindEnum.Enrollment, ct).ConfigureAwait(false), "a sign-in code creates no token");
            AssertNotNull(await credentials.RedeemAsync(again.Code, OneTimeCodeKindEnum.SignIn, ct).ConfigureAwait(false), "it signs in");
            AssertNull(await credentials.RedeemAsync(again.Code, OneTimeCodeKindEnum.SignIn, ct).ConfigureAwait(false), "once");
        }

        private static async Task OwnPasswordAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("own", "own-password-of-the-admin", ct).ConfigureAwait(false);
            using DatabaseDriver driver = Driver(isolated, Secrets());
            await driver.InitializeAsync(ct).ConfigureAwait(false);
            AssertTrue((await driver.Users.ReadByIdAsync(Constants.DefaultUserId, ct).ConfigureAwait(false))!.VerifyPassword("own-password-of-the-admin"));
            AssertNull(await new FirstCredentialService(driver, Quiet(), TestTemp.NewDirectory("first")).EnsureAsync(null, ct).ConfigureAwait(false), "no code");
        }

        private static async Task NoKeyAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("nokey", Constants.DefaultUserPassword, ct).ConfigureAwait(false);
            using (DatabaseDriver driver = Driver(isolated, null))
                await AssertThrowsAsync<MasterKeyUnavailableException>(() => driver.InitializeAsync(ct), "stopped").ConfigureAwait(false);
            AssertEqual(OldToken, (await isolated.QueryStringsAsync("SELECT bearer_token FROM credentials WHERE id = 'crd_script' AND token_hash IS NULL", ct).ConfigureAwait(false)).Single(), "the token is untouched");

            using DatabaseDriver keyed = Driver(isolated, Secrets());
            await keyed.InitializeAsync(ct).ConfigureAwait(false);
            AssertNotNull(await keyed.Credentials.ReadByBearerTokenAsync(OldToken, ct).ConfigureAwait(false), "the next start finishes");
        }

        /// <summary>
        /// A database with the default sign-in and a token of a 1.x release, its ledger back before migration 173.
        /// </summary>
        private static async Task<IsolatedTestDatabase> SeededAsync(string label, string password, CancellationToken ct)
        {
            IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("credupgrade" + label, TestTemp.NewDirectory("credential_upgrade"), ct).ConfigureAwait(false);
            using (DatabaseDriver driver = Driver(isolated, null))
            {
                driver.SchemaPlan = new SchemaPlan(Array.Empty<SchemaRemoval>());
                await driver.InitializeAsync(ct).ConfigureAwait(false);
                UserMaster admin = (await driver.Users.ReadByIdAsync(Constants.DefaultUserId, ct).ConfigureAwait(false))!;
                admin.PasswordSha256 = UserMaster.ComputePasswordHash(password);
                await driver.Users.UpdateAsync(admin, ct).ConfigureAwait(false);
            }

            string yes = isolated.Type == DatabaseTypeEnum.Postgresql ? "TRUE" : "1";
            foreach (string[] row in new[] { new[] { "crd_default", Constants.DefaultBearerToken }, new[] { "crd_script", OldToken } })
            {
                await isolated.QueryStringsAsync("INSERT INTO credentials (id, tenant_id, user_id, name, bearer_token, active, created_utc, last_update_utc) VALUES ('" + row[0] + "', '" + Constants.DefaultTenantId + "', '"
                    + Constants.DefaultUserId + "', 'old', '" + row[1] + "', " + yes + ", '2026-01-01 00:00:00', '2026-01-01 00:00:00')", ct).ConfigureAwait(false);
            }

            // The last thing a migration makes tells whether it ran.
            await isolated.QueryStringsAsync("DROP INDEX idx_credentials_kind_expires", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("DELETE FROM schema_migrations WHERE version >= 173", ct).ConfigureAwait(false);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            return isolated;
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, ISecretProtector? secrets)
        {
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, Quiet());
            driver.Secrets = secrets;
            return driver;
        }

        private static SecretProtector Secrets()
        {
            return new SecretProtector(new MasterKeyProvider(null, "test", Path.Combine(TestTemp.NewDirectory("credential_upgrade_key"), "master.key")));
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
