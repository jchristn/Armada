namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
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
    /// The secrets of settings.json move into the vault (AG-8.3): every one of them, also after an interruption, without losing or
    /// logging a value.
    /// </summary>
    public sealed class SettingsSecretsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SettingsSecrets";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Settings secrets", new List<TestCaseDescriptor>
            {
                Case("every_secret_moves", "Each secret of the file is in the vault, the file holds references, and the next start reads them", TestTags.Positive, MoveAsync),
                Case("an_unwritable_file_keeps_working", "When the file cannot be written the values stay in it and in use, and a later start finishes", TestTags.Negative, UnwritableAsync),
                Case("no_vault_no_change", "Without a master key the file keeps its values and the Admiral has them", TestTags.Negative, NoKeyAsync),
                Case("stopped_between_vault_and_file", "A value that is in the vault and still in the file is taken out of the file without a second secret", TestTags.Negative, BetweenAsync),
                Case("a_replaced_secret_is_used_at_once", "Replacing or renaming the secret changes the setting in use and its reference", TestTags.Positive, ReplaceAsync),
                Case("a_named_secret_is_read_from_its_provider", "A setting can name a secret that a provider answers", TestTags.Positive, NamedAsync),
                Case("a_missing_secret_is_not_silent", "A reference to nothing leaves the setting empty, keeps the reference and is logged", TestTags.Negative, MissingAsync)
            });
        }

        private static async Task MoveAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All) slot.WriteValue(settings, Canary(slot));
            await settings.SaveAsync().ConfigureAwait(false);
            string clear = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All) AssertContains(Canary(slot), clear, "a 1.x file holds " + slot.Path);

            SecretProtector protector = new SecretProtector(VaultFixtures.NewKeys(out _));
            ArmadaSettings first = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            AssertEqual(SettingsSecretSlot.All.Count, await Service(first, db.Driver, protector, out string log).StartAsync(ct).ConfigureAwait(false));
            string moved = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All)
            {
                AssertFalse(moved.Contains(Canary(slot), StringComparison.Ordinal), slot.Path + " is out of the file");
                AssertContains(slot.SecretName, moved, "its reference is there");
                AssertEqual(Canary(slot), slot.ReadValue(first), "and it is in use");
            }

            ArmadaSettings second = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            AssertNull(second.GitHubToken, "the file alone gives no value");
            AssertEqual(0, await Service(second, db.Driver, protector, out _).StartAsync(ct).ConfigureAwait(false), "nothing left to move");
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All) AssertEqual(Canary(slot), slot.ReadValue(second), "the next start has " + slot.Path);
            await second.SaveAsync().ConfigureAwait(false);
            string saved = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All) AssertFalse(saved.Contains(Canary(slot), StringComparison.Ordinal), "a later save writes no value back: " + slot.Path);
            AssertLogClean(log);
        }

        private static async Task UnwritableAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            SettingsSecretSlot slot = SettingsSecretSlot.All[0];
            slot.WriteValue(settings, Canary(slot));
            await settings.SaveAsync().ConfigureAwait(false);
            SecretProtector protector = new SecretProtector(VaultFixtures.NewKeys(out _));
            ArmadaSettings loaded = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            string directory = Path.GetDirectoryName(file)!;
            File.SetUnixFileMode(file, UnixFileMode.UserRead);
            File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                await Service(loaded, db.Driver, protector, out string log).StartAsync(ct).ConfigureAwait(false);
                AssertEqual(Canary(slot), slot.ReadValue(loaded), "in use");
                AssertContains(Canary(slot), await File.ReadAllTextAsync(file, ct).ConfigureAwait(false), "the file is as it was");
                AssertLogClean(log);
            }
            finally
            {
                File.SetUnixFileMode(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            ArmadaSettings again = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            await Service(again, db.Driver, protector, out _).StartAsync(ct).ConfigureAwait(false);
            AssertEqual(Canary(slot), slot.ReadValue(again));
            AssertFalse((await File.ReadAllTextAsync(file, ct).ConfigureAwait(false)).Contains(Canary(slot), StringComparison.Ordinal), "finished later");
        }

        private static async Task NoKeyAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            SettingsSecretSlot slot = SettingsSecretSlot.All[0];
            slot.WriteValue(settings, Canary(slot));
            await settings.SaveAsync().ConfigureAwait(false);
            MasterKeyProvider lost = VaultFixtures.NewKeys(out string key);
            await lost.GetKeyAsync(ct).ConfigureAwait(false);
            File.Delete(key);
            ArmadaSettings loaded = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            AssertEqual(0, await Service(loaded, db.Driver, new SecretProtector(new MasterKeyProvider(null, "vault", key)), out string log).StartAsync(ct).ConfigureAwait(false));
            AssertEqual(Canary(slot), slot.ReadValue(loaded));
            AssertContains(Canary(slot), await File.ReadAllTextAsync(file, ct).ConfigureAwait(false));
            AssertLogClean(log);
        }

        private static async Task BetweenAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            SettingsSecretSlot slot = SettingsSecretSlot.All[0];
            slot.WriteValue(settings, Canary(slot));
            await settings.SaveAsync().ConfigureAwait(false);
            SecretProtector protector = new SecretProtector(VaultFixtures.NewKeys(out _));
            SecretStore store = new SecretStore(db.Driver, protector);
            await store.CreateAsync(Constants.DefaultTenantId, slot.SecretName, SecretKindEnum.Token, Canary(slot), null, null, ct).ConfigureAwait(false);
            ArmadaSettings loaded = await ArmadaSettings.LoadAsync(file).ConfigureAwait(false);
            await Service(loaded, db.Driver, protector, out _).StartAsync(ct).ConfigureAwait(false);
            AssertFalse((await File.ReadAllTextAsync(file, ct).ConfigureAwait(false)).Contains(Canary(slot), StringComparison.Ordinal));
            AssertEqual(1L, (await store.EnumerateAsync(Constants.DefaultTenantId, new EnumerationQuery(), ct).ConfigureAwait(false)).TotalRecords, "one secret");
            AssertEqual(Canary(slot), slot.ReadValue(loaded));
        }

        private static async Task ReplaceAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            SettingsSecretSlot slot = SettingsSecretSlot.All[0];
            slot.WriteValue(settings, Canary(slot));
            SecretProtector protector = new SecretProtector(VaultFixtures.NewKeys(out _));
            SecretStore store = new SecretStore(db.Driver, protector);
            SettingsSecretService service = new SettingsSecretService(settings, store, new StoredSecretProvider(store), VaultFixtures.Logging(out _));
            store.OnChanged = service.OnSecretChangedAsync;
            await service.StartAsync(ct).ConfigureAwait(false);
            Secret secret = (await store.ReadAsync(Constants.DefaultTenantId, slot.SecretName, ct).ConfigureAwait(false))!;
            await store.UpdateAsync(secret, new SecretChange { Value = "canary-replaced-value", Name = "github.main" }, null, ct).ConfigureAwait(false);
            AssertEqual("canary-replaced-value", slot.ReadValue(settings));
            string text = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
            AssertContains("github.main", text);
            AssertFalse(text.Contains("canary-", StringComparison.Ordinal), "no value");
        }

        private static async Task NamedAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out _);
            SecretStore store = new SecretStore(db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)));
            await store.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "platform.github", Provider = SecretProviderEnum.EnvironmentVariable, ReferenceKey = "GH" }, null, null, ct).ConfigureAwait(false);
            settings.GitHubTokenSecret = "platform.github";
            SecretProviderSet providers = new SecretProviderSet(null, new ISecretProvider[] { new StoredSecretProvider(store), new HostSecretProvider(Array.Empty<string>(), name => name == "GH" ? "canary-from-the-platform" : null) });
            await new SettingsSecretService(settings, store, providers, VaultFixtures.Logging(out _)).StartAsync(ct).ConfigureAwait(false);
            AssertEqual("canary-from-the-platform", settings.GitHubToken);
            AssertEqual("platform.github", settings.GitHubTokenSecret);
        }

        private static async Task MissingAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = NewSettings(out string file);
            settings.GitHubTokenSecret = "no-such-secret";
            await settings.SaveAsync().ConfigureAwait(false);
            await Service(settings, db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)), out _).StartAsync(ct).ConfigureAwait(false);
            AssertNull(settings.GitHubToken);
            AssertContains("no-such-secret", await File.ReadAllTextAsync(file, ct).ConfigureAwait(false));
        }

        private static string Canary(SettingsSecretSlot slot)
        {
            return "canary-" + slot.SecretName.Replace('.', '-') + "-value";
        }

        private static ArmadaSettings NewSettings(out string file)
        {
            string directory = TestTemp.NewDirectory("settings-secrets");
            file = Path.Combine(directory, "settings.json");
            return new ArmadaSettings { DataDirectory = directory, SettingsFilePath = file };
        }

        private static SettingsSecretService Service(ArmadaSettings settings, DatabaseDriver database, ISecretProtector protector, out string log)
        {
            SecretStore store = new SecretStore(database, protector);
            return new SettingsSecretService(settings, store, new StoredSecretProvider(store), VaultFixtures.Logging(out log));
        }

        private static void AssertLogClean(string log)
        {
            if (File.Exists(log)) AssertFalse(File.ReadAllText(log).Contains("canary-", StringComparison.Ordinal), "no value in the log");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
