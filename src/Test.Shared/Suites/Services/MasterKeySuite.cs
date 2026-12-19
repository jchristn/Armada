namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Security;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Admiral's master key: where it is kept, what happens when it is gone, and what it protects. The operating
    /// system's store is always a test double here.
    /// </summary>
    public sealed class MasterKeySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.MasterKey";

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Master key", new List<TestCaseDescriptor>
            {
                Case("key_in_the_store", "With a credential store the key is there and in no file", TestTags.Positive, StoreAsync),
                Case("key_in_an_owner_only_file", "Without a store, or when it refuses, the key is in a file only its owner reads", TestTags.Positive, FileAsync),
                Case("a_lost_or_wrong_key_stops", "A missing or exchanged key is an error, never a new key", TestTags.Negative, LostAsync),
                Case("a_mounted_key_is_read_only", "A key file in a directory the Admiral cannot write is used, and its fingerprint goes to the data directory", TestTags.Positive, MountedAsync),
                Case("source_is_never_a_variable", "The source follows the settings and the data directory, and no setting holds the key", TestTags.Positive, SourceAsync),
                Case("values_are_bound_to_their_record", "A protected value opens only for its own record, purpose and key", TestTags.Negative, ProtectAsync)
            });
        }

        private static async Task StoreAsync(CancellationToken ct)
        {
            MemoryCredentialStore store = new MemoryCredentialStore();
            string file = Path.Combine(TestTemp.NewDirectory("master"), "master.key");
            byte[] key = await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false);
            AssertEqual(MasterKeyProvider.KeyBytes, key.Length);
            AssertFalse(File.Exists(file), "no key file");
            AssertEqual(1, store.Values.Count, "one value in the store");
            AssertFalse(File.ReadAllText(file + ".id").Contains(Convert.ToBase64String(key), StringComparison.Ordinal), "the marker does not hold the key");
            AssertTrue(Enumerable.SequenceEqual(key, await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false)), "the next start reads the same key");
        }

        private static async Task FileAsync(CancellationToken ct)
        {
            foreach (ICredentialStore? store in new ICredentialStore?[] { null, new MemoryCredentialStore { RefusesWrites = true } })
            {
                string file = Path.Combine(TestTemp.NewDirectory("master"), "master.key");
                byte[] key = await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false);
                if (!OperatingSystem.IsWindows()) AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file), "owner only");
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
                AssertTrue(Enumerable.SequenceEqual(key, await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false)), "read again");
                if (!OperatingSystem.IsWindows()) AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file), "a loosened mode is tightened");
            }
        }

        private static async Task LostAsync(CancellationToken ct)
        {
            MemoryCredentialStore store = new MemoryCredentialStore();
            string file = Path.Combine(TestTemp.NewDirectory("master"), "master.key");
            await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false);
            string original = store.Values["a"];
            store.Values.Clear();
            await AssertThrowsAsync<MasterKeyUnavailableException>(() => new MasterKeyProvider(store, "a", file).GetKeyAsync(ct), "missing").ConfigureAwait(false);
            AssertEqual(0, store.Values.Count, "no new key was made");

            store.Values["a"] = Convert.ToBase64String(new byte[MasterKeyProvider.KeyBytes]);
            await AssertThrowsAsync<MasterKeyUnavailableException>(() => new MasterKeyProvider(store, "a", file).GetKeyAsync(ct), "another key").ConfigureAwait(false);
            store.Values["a"] = "not a key";
            await AssertThrowsAsync<MasterKeyUnavailableException>(() => new MasterKeyProvider(store, "a", file).GetKeyAsync(ct), "no key").ConfigureAwait(false);
            store.Values["a"] = original;
            await new MasterKeyProvider(store, "a", file).GetKeyAsync(ct).ConfigureAwait(false);
        }

        private static async Task MountedAsync(CancellationToken ct)
        {
            string mount = TestTemp.NewDirectory("master-mount");
            string file = Path.Combine(mount, "key");
            byte[] expected = new byte[MasterKeyProvider.KeyBytes];
            expected[0] = 1;
            File.WriteAllText(file, Convert.ToBase64String(expected) + "\n");
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("master") };
            settings.Vault.MasterKeyFile = file;
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(mount, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            try
            {
                AssertTrue(Enumerable.SequenceEqual(expected, await MasterKeyProvider.ForSettings(settings).GetKeyAsync(ct).ConfigureAwait(false)), "the mounted key is used");
                AssertTrue(File.Exists(Path.Combine(settings.DataDirectory, "master.key.id")), "the fingerprint is in the data directory");
                AssertEqual(1, Directory.GetFiles(mount).Length, "nothing is written beside the key");
            }
            finally
            {
                if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(mount, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            }

            File.WriteAllText(file, Convert.ToBase64String(new byte[MasterKeyProvider.KeyBytes]));
            await AssertThrowsAsync<MasterKeyUnavailableException>(() => MasterKeyProvider.ForSettings(settings).GetKeyAsync(ct), "another key mounted").ConfigureAwait(false);
        }

        private static Task SourceAsync(CancellationToken ct)
        {
            ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("master") };
            AssertEqual(MasterKeySourceEnum.File, MasterKeyProvider.ResolveSource(settings), "a data directory of its own");
            settings.Vault.MasterKeySource = MasterKeySourceEnum.CredentialStore;
            AssertEqual(MasterKeySourceEnum.CredentialStore, MasterKeyProvider.ResolveSource(settings), "the setting decides");
            return Task.CompletedTask;
        }

        private static async Task ProtectAsync(CancellationToken ct)
        {
            SecretProtector protector = new SecretProtector(new MasterKeyProvider(null, "a", Path.Combine(TestTemp.NewDirectory("master"), "master.key")));
            string stored = await protector.ProtectAsync("credential", "crd_1", "canary-value", ct).ConfigureAwait(false);
            AssertFalse(stored.Contains("canary", StringComparison.Ordinal), "not readable");
            AssertNotEqual(stored, await protector.ProtectAsync("credential", "crd_1", "canary-value", ct).ConfigureAwait(false), "never the same twice");
            AssertEqual("canary-value", await protector.RevealAsync("credential", "crd_1", stored, ct).ConfigureAwait(false));
            AssertNull(await protector.RevealAsync("credential", "crd_2", stored, ct).ConfigureAwait(false), "another record");
            AssertNull(await protector.RevealAsync("other", "crd_1", stored, ct).ConfigureAwait(false), "another purpose");
            AssertNull(await protector.RevealAsync("credential", "crd_1", "canary-value", ct).ConfigureAwait(false), "clear text is not accepted");
            SecretProtector other = new SecretProtector(new MasterKeyProvider(null, "a", Path.Combine(TestTemp.NewDirectory("master"), "master.key")));
            AssertNull(await other.RevealAsync("credential", "crd_1", stored, ct).ConfigureAwait(false), "another key");
            AssertFalse(Enumerable.SequenceEqual(await protector.DeriveKeyAsync("a", ct).ConfigureAwait(false), await protector.DeriveKeyAsync("b", ct).ConfigureAwait(false)), "a key per purpose");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
