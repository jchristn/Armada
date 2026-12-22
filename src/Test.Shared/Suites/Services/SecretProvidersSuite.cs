namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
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
    /// Provider resolution (AG-8.2), against stub programs and a stub token endpoint. Nothing here reaches a real secret manager.
    /// </summary>
    public sealed class SecretProvidersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SecretProviders";
        private const string Value = "canary-provider-value-91ab";
        private static readonly SecretResolutionContext _Context = new SecretResolutionContext { TenantId = "ten_vault" };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Secret providers", new List<TestCaseDescriptor>
            {
                Case("host_variables_and_files", "A variable or file of the host resolves; Armada's own directory, also through a link, does not", TestTags.Negative, HostAsync),
                Case("secret_managers_answer_through_their_tools", "Each secret manager's tool gets its arguments and its answer is the value", TestTags.Positive, ToolsAsync),
                Case("a_failing_tool_leaks_nothing", "A missing, refused or broken tool gives a state and never what it printed", TestTags.Negative, ToolFailureAsync),
                Case("tools_do_not_see_armada_variables", "A tool gets no ARMADA_ variable", TestTags.Negative, EnvironmentAsync),
                Case("a_lease_is_minted_and_revoked", "A leased credential has an end, is given back, and one that lives too long is revoked and refused", TestTags.Negative, LeaseCommandAsync),
                Case("a_token_is_exchanged", "A token exchange sends the subject and revokes at the revocation address; an error shows no body", TestTags.Negative, ExchangeAsync),
                Case("references_are_resolved_where_they_live", "A reference of another host is refused, and bad references never reach a tool", TestTags.Negative, WhereAsync),
                Case("a_held_secret_checks_as_it_resolves", "A stored secret a Harbor holds checks as WrongHost at the Admiral, as resolving it does", TestTags.Negative, HeldCheckAsync)
            });
        }

        private static async Task HostAsync(CancellationToken ct)
        {
            string own = TestTemp.NewDirectory("armada-own");
            string outside = TestTemp.NewDirectory("host-files");
            await File.WriteAllTextAsync(Path.Combine(own, "settings.json"), Value, ct).ConfigureAwait(false);
            await File.WriteAllTextAsync(Path.Combine(outside, "token"), Value + "\n", ct).ConfigureAwait(false);
            HostSecretProvider host = new HostSecretProvider(new[] { own }, name => name == "CANARY_TOKEN" ? Value : null);
            AssertEqual(Value, (await host.ResolveAsync(Ref(SecretProviderEnum.EnvironmentVariable, "CANARY_TOKEN"), _Context, ct).ConfigureAwait(false)).Value);
            AssertEqual(SecretResolutionStateEnum.NotFound, (await host.ResolveAsync(Ref(SecretProviderEnum.EnvironmentVariable, "OTHER"), _Context, ct).ConfigureAwait(false)).State);
            AssertEqual(Value, (await host.ResolveAsync(Ref(SecretProviderEnum.FilePath, Path.Combine(outside, "token")), _Context, ct).ConfigureAwait(false)).Value, "without its line end");
            AssertEqual(SecretResolutionStateEnum.AccessDenied, (await host.ResolveAsync(Ref(SecretProviderEnum.FilePath, Path.Combine(own, "settings.json")), _Context, ct).ConfigureAwait(false)).State);
            AssertEqual(SecretResolutionStateEnum.AccessDenied, (await host.ResolveAsync(Ref(SecretProviderEnum.FilePath, Path.Combine(outside, "..", Path.GetFileName(own), "settings.json")), _Context, ct).ConfigureAwait(false)).State, "a path with ..");
            if (!OperatingSystem.IsWindows())
            {
                File.CreateSymbolicLink(Path.Combine(outside, "link"), Path.Combine(own, "settings.json"));
                AssertEqual(SecretResolutionStateEnum.AccessDenied, (await host.ResolveAsync(Ref(SecretProviderEnum.FilePath, Path.Combine(outside, "link")), _Context, ct).ConfigureAwait(false)).State, "a link");
            }

            SecretResolution shown = await host.ResolveAsync(Ref(SecretProviderEnum.EnvironmentVariable, "CANARY_TOKEN"), _Context, ct).ConfigureAwait(false);
            AssertFalse(shown.ToString().Contains(Value, StringComparison.Ordinal) || System.Text.Json.JsonSerializer.Serialize(shown).Contains(Value, StringComparison.Ordinal), "an answer never shows its value");
        }

        private static async Task ToolsAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            string directory = TestTemp.NewDirectory("stub-tools");
            string seen = Path.Combine(directory, "seen");
            string record = "echo \"$0 $*\" >> '" + seen + "'\n";
            SecretToolPaths tools = new SecretToolPaths
            {
                Aws = await VaultFixtures.ProgramAsync(directory, "aws", record + "printf '%s' '\"{\\\"token\\\":\\\"" + Value + "\\\"}\"'").ConfigureAwait(false),
                Azure = await VaultFixtures.ProgramAsync(directory, "az", record + "printf '%s' '\"" + Value + "\"'").ConfigureAwait(false),
                HashiCorpVault = await VaultFixtures.ProgramAsync(directory, "vault", record + "echo '" + Value + "'").ConfigureAwait(false),
                OnePassword = await VaultFixtures.ProgramAsync(directory, "op", record + "printf '%s' '" + Value + "'").ConfigureAwait(false)
            };
            ExternalSecretProvider provider = new ExternalSecretProvider(tools);
            foreach (SecretReference reference in new[]
            {
                new SecretReference { Provider = SecretProviderEnum.AwsSecretsManager, Key = "ci/npm", Field = "token" },
                Ref(SecretProviderEnum.AzureKeyVaultSecret, "https://example.vault.azure.net/secrets/npm"),
                new SecretReference { Provider = SecretProviderEnum.HashiCorpVault, Key = "secret/npm", Field = "token" },
                Ref(SecretProviderEnum.OnePassword, "op://ci/npm/token")
            })
            {
                SecretResolution resolution = await provider.ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
                AssertEqual(Value, resolution.Value, reference.Provider + ": " + resolution.Message);
                AssertNull((await provider.CheckAsync(reference, _Context, ct).ConfigureAwait(false)).Value, "a check hands out nothing");
            }

            string calls = await File.ReadAllTextAsync(seen, ct).ConfigureAwait(false);
            AssertContains("get-secret-value --secret-id ci/npm", calls);
            AssertContains("--id https://example.vault.azure.net/secrets/npm", calls);
            AssertContains("kv get -field=token secret/npm", calls);
            AssertContains("read --no-newline op://ci/npm/token", calls);
        }

        private static async Task ToolFailureAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            string directory = TestTemp.NewDirectory("stub-tools");
            SecretReference reference = Ref(SecretProviderEnum.OnePassword, "op://ci/npm/token");
            SecretResolution missing = await new ExternalSecretProvider(new SecretToolPaths { OnePassword = Path.Combine(directory, "none") }).ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.ToolMissing, missing.State);
            string broken = await VaultFixtures.ProgramAsync(directory, "op", "echo '" + Value + "'; echo 'boom " + Value + "' >&2; exit 7").ConfigureAwait(false);
            SecretResolution failed = await new ExternalSecretProvider(new SecretToolPaths { OnePassword = broken }).ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.Failed, failed.State);
            AssertContains("7", failed.Message!);
            AssertFalse(failed.Message!.Contains(Value, StringComparison.Ordinal), "nothing it printed");
            string denied = await VaultFixtures.ProgramAsync(directory, "op2", "echo 'you are not signed in' >&2; exit 1").ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.AccessDenied, (await new ExternalSecretProvider(new SecretToolPaths { OnePassword = denied }).ResolveAsync(reference, _Context, ct).ConfigureAwait(false)).State);
        }

        private static async Task EnvironmentAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            string directory = TestTemp.NewDirectory("stub-tools");
            string seen = Path.Combine(directory, "env");
            string op = await VaultFixtures.ProgramAsync(directory, "op", "env > '" + seen + "'; printf '%s' '" + Value + "'").ConfigureAwait(false);
            Environment.SetEnvironmentVariable("ARMADA_VAULT_TEST_CANARY", "canary");
            try
            {
                await new ExternalSecretProvider(new SecretToolPaths { OnePassword = op }).ResolveAsync(Ref(SecretProviderEnum.OnePassword, "op://ci/npm/token"), _Context, ct).ConfigureAwait(false);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ARMADA_VAULT_TEST_CANARY", null);
            }

            AssertFalse((await File.ReadAllTextAsync(seen, ct).ConfigureAwait(false)).Contains("ARMADA_", StringComparison.Ordinal));
        }

        private static async Task LeaseCommandAsync(CancellationToken ct)
        {
            if (OperatingSystem.IsWindows()) return;
            string directory = TestTemp.NewDirectory("stub-lease");
            string revoked = Path.Combine(directory, "revoked");
            string revoke = await VaultFixtures.ProgramAsync(directory, "revoke", "cat > '" + revoked + "'").ConfigureAwait(false);
            string mint = await VaultFixtures.ProgramAsync(directory, "mint", "printf '%s' '{\"token\":\"" + Value + "\",\"expires_in\":900}'").ConfigureAwait(false);
            LeasedSecretProvider provider = new LeasedSecretProvider(new HostSecretProvider(Array.Empty<string>()), (tenant, request, token) => throw new InvalidOperationException("no request"));
            SecretReference reference = new SecretReference { Provider = SecretProviderEnum.LeaseCommand, Key = mint, Lease = new SecretLeaseOptions { RevokeCommand = revoke } };
            AssertTrue((await provider.CheckAsync(reference, _Context, ct).ConfigureAwait(false)).IsAvailable);
            SecretResolution lease = await provider.ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(Value, lease.Value, lease.Message);
            AssertTrue(lease.ExpiresUtc < DateTime.UtcNow.AddMinutes(16));
            AssertFalse(File.Exists(revoked));
            AssertTrue(await provider.ReleaseAsync(lease, ct).ConfigureAwait(false));
            AssertEqual(Value, (await File.ReadAllTextAsync(revoked, ct).ConfigureAwait(false)).Trim(), "the revoke command gets it on standard input");
            File.Delete(revoked);

            reference.Key = await VaultFixtures.ProgramAsync(directory, "long", "printf '%s' '{\"token\":\"" + Value + "\",\"expires_in\":86400}'").ConfigureAwait(false);
            SecretResolution tooLong = await provider.ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.Invalid, tooLong.State);
            AssertNull(tooLong.Value);
            AssertTrue(File.Exists(revoked), "revoked at once");
        }

        private static async Task ExchangeAsync(CancellationToken ct)
        {
            List<string> bodies = new List<string>();
            HttpStatusCode status = HttpStatusCode.OK;
            LeasedSecretProvider provider = new LeasedSecretProvider(new HostSecretProvider(Array.Empty<string>(), name => "canary-subject-token"), async (tenant, request, token) =>
            {
                AssertEqual("ten_vault", tenant, "sent for the tenant, through its outbound policy");
                bodies.Add(request.RequestUri!.AbsolutePath + " " + await request.Content!.ReadAsStringAsync(token).ConfigureAwait(false));
                return new HttpResponseMessage(status) { Content = new StringContent("{\"access_token\":\"" + Value + "\",\"expires_in\":600}") };
            });
            SecretReference reference = new SecretReference
            {
                Provider = SecretProviderEnum.LeaseTokenExchange,
                Key = "https://sts.example.com/token",
                Lease = new SecretLeaseOptions { SubjectProvider = SecretProviderEnum.EnvironmentVariable, SubjectKey = "SUBJECT", Audience = "registry", RevocationUrl = "https://sts.example.com/revoke" }
            };
            SecretResolution lease = await provider.ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(Value, lease.Value, lease.Message);
            AssertContains("subject_token=canary-subject-token", bodies[0]);
            AssertContains("audience=registry", bodies[0]);
            AssertTrue(await provider.ReleaseAsync(lease, ct).ConfigureAwait(false));
            AssertStartsWith("/revoke token=" + Value, bodies[1]);

            status = HttpStatusCode.Forbidden;
            SecretResolution refused = await provider.ResolveAsync(reference, _Context, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.AccessDenied, refused.State);
            AssertFalse(refused.Message!.Contains(Value, StringComparison.Ordinal) || refused.Message.Contains("canary-subject", StringComparison.Ordinal));
        }

        private static async Task HeldCheckAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretStore store = new SecretStore(db.Driver, new SecretProtector(VaultFixtures.NewKeys(out _)));
            SecretResolutionContext context = new SecretResolutionContext { TenantId = Constants.DefaultTenantId };
            Secret held = await store.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "held", Kind = SecretKindEnum.RegistryKey, HarborId = "hbr_holds" }, null, "usr_a", ct).ConfigureAwait(false);
            AssertTrue(await store.RecordHeldAsync(held, DateTime.UtcNow, null, "usr_a", ct).ConfigureAwait(false), "recorded");
            StoredSecretProvider provider = new StoredSecretProvider(store);
            SecretReference reference = new SecretReference { Name = "held" };
            SecretResolution resolved = await provider.ResolveAsync(reference, context, ct).ConfigureAwait(false);
            SecretResolution checkedState = await provider.CheckAsync(reference, context, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.WrongHost, resolved.State, "resolve");
            AssertEqual(resolved.State, checkedState.State, "check answers as resolve does");
            await store.CreateAsync(Constants.DefaultTenantId, "kept", SecretKindEnum.Token, Value, null, null, ct).ConfigureAwait(false);
            AssertEqual(SecretResolutionStateEnum.Available, (await provider.CheckAsync(new SecretReference { Name = "kept" }, context, ct).ConfigureAwait(false)).State, "a value at the Admiral");
        }

        private static async Task WhereAsync(CancellationToken ct)
        {
            SecretProviderSet admiral = new SecretProviderSet(null, new ISecretProvider[] { new HostSecretProvider(Array.Empty<string>(), name => Value) });
            SecretReference elsewhere = Ref(SecretProviderEnum.EnvironmentVariable, "TOKEN");
            elsewhere.HarborId = "hbr_a";
            AssertEqual(SecretResolutionStateEnum.WrongHost, (await admiral.ResolveAsync(elsewhere, _Context, ct).ConfigureAwait(false)).State);
            AssertEqual(SecretResolutionStateEnum.Invalid, (await admiral.ResolveAsync(Ref(SecretProviderEnum.OnePassword, "op://a/b/c"), _Context, ct).ConfigureAwait(false)).State, "no such provider here");
            foreach (SecretReference bad in new[]
            {
                Ref(SecretProviderEnum.AwsSecretsManager, "--profile=other"),
                Ref(SecretProviderEnum.OnePassword, "--help"),
                Ref(SecretProviderEnum.AzureKeyVaultSecret, "https://evil.example.com/secrets/a"),
                Ref(SecretProviderEnum.EnvironmentVariable, "A B"),
                Ref(SecretProviderEnum.FilePath, "relative/path"),
                new SecretReference { Provider = SecretProviderEnum.LeaseTokenExchange, Key = "http://sts.example.com", Lease = new SecretLeaseOptions { SubjectProvider = SecretProviderEnum.EnvironmentVariable, SubjectKey = "A" } }
            }) AssertThrows<ArgumentException>(() => SecretRules.CheckReference(bad), bad.Provider + " " + bad.Key);
        }

        private static SecretReference Ref(SecretProviderEnum provider, string key)
        {
            return new SecretReference { Provider = provider, Key = key };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
