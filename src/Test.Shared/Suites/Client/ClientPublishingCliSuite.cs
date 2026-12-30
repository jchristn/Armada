namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using System.Xml.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The lists of publishing in the CLI at 80 columns (AG-8.37): every ID stays whole, words stand where enum names did, and no value is written.
    /// </summary>
    public sealed class ClientPublishingCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.PublishingCli";
        private const string Tail = "_mju2k9x1q8z7w6v5u4t3s2r1";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "CLI lists of publishing at 80 columns", cases: new List<TestCaseDescriptor>
            {
                Case("vault", "Secrets, grants, uses and reveals fit and keep their IDs whole", VaultAsync),
                Case("releases", "Registries, releases, their status, their record and the fleet's dependencies fit and speak in words", ReleasesAsync),
                Case("help", "The command menu of armada --help names every command", HelpAsync)
            });
        }

        private static async Task VaultAsync()
        {
            StubHttpHandler stub = TuiPublishingFixtures.Server();
            List<Secret> secrets = TuiPublishingFixtures.Secrets();
            secrets[0].Id = "sec" + Tail;
            secrets[1].Id = "sec_aju2k9x1q8z7w6v5u4t3s2r1";
            stub.Page("/api/v1/secrets/enumerate", "[" + String.Join(",", secrets.Select(s => ArmadaJson.Serialize(s))) + "]");
            List<SecretGrant> grants = TuiPublishingFixtures.Grants();
            grants[0].Id = "sgr" + Tail;
            grants[1].Id = "sgr_aju2k9x1q8z7w6v5u4t3s2r1";
            stub.Page("/api/v1/secret-grants/enumerate", "[" + String.Join(",", grants.Select(g => ArmadaJson.Serialize(g))) + "]");
            SecretUse use = TuiPublishingFixtures.Use();
            use.GrantId = grants[0].Id;
            use.RunId = "msn" + Tail;
            stub.Page("/api/v1/secret-uses/enumerate", "[" + ArmadaJson.Serialize(use) + "]");
            stub.Page("/api/v1/reveals/enumerate", "[" + ArmadaJson.Serialize(new Reveal { SubjectKind = Reveal.SecretKind, SubjectId = secrets[0].Id, RevealedByUserId = "usr_admin", TokenId = "crd" + Tail, ScopedByUserId = "usr_admin", Reason = "Moving the partner to a new host" }) + "]");
            using HelmStubServer server = new HelmStubServer(stub);
            string list = await server.FitsAsync("secret-list", "secret", "list").ConfigureAwait(false);
            foreach (Secret secret in secrets) AssertContains(secret.Id, list);
            AssertContains("Registry key", list);
            string given = await server.FitsAsync("secret-grants", "secret", "grants").ConfigureAwait(false);
            foreach (SecretGrant grant in grants) AssertContains(grant.Id, given);
            AssertContains("Taken", given);
            string uses = await server.FitsAsync("secret-uses", "secret", "uses").ConfigureAwait(false);
            foreach (string id in new[] { use.RunId, use.GrantId }) AssertContains(id, uses);
            AssertFalse(uses.Contains("Fetched", StringComparison.Ordinal), "a brokered use is not a fetch");
            foreach (SecretDeliveryModeEnum mode in new[] { SecretDeliveryModeEnum.File, SecretDeliveryModeEnum.EnvironmentVariable })
            {
                use.DeliveryMode = mode;
                use.VariableName = null;
                AssertContains("Fetched with get_secret", await UsesAsync(use).ConfigureAwait(false), "a use without a variable, granted as " + mode);
                use.VariableName = "TEST_KEY";
                string delivered = await UsesAsync(use).ConfigureAwait(false);
                AssertContains((mode == SecretDeliveryModeEnum.File ? "As a file" : "As a variable") + " TEST_KEY", delivered, "handed over at the start of the run");
                AssertFalse(delivered.Contains("Fetched", StringComparison.Ordinal), "a delivery at the start is not a fetch");
            }

            string shown = await server.FitsAsync("secret-reveals", "secret", "reveals").ConfigureAwait(false);
            foreach (string text in new[] { secrets[0].Id, "crd" + Tail, "nuget-push-key", "admin@armada" }) AssertContains(text, shown);
        }

        // What armada secret uses prints for one use.
        private static async Task<string> UsesAsync(SecretUse use)
        {
            StubHttpHandler stub = TuiPublishingFixtures.Server();
            stub.Page("/api/v1/secret-uses/enumerate", "[" + ArmadaJson.Serialize(use) + "]");
            using HelmStubServer server = new HelmStubServer(stub);
            return await server.FitsAsync("secret-uses", "secret", "uses").ConfigureAwait(false);
        }

        private static async Task ReleasesAsync()
        {
            StubHttpHandler stub = TuiPublishingFixtures.Server();
            PackageRegistry registry = TuiPublishingFixtures.Registries()[0];
            registry.Id = "reg" + Tail;
            stub.Page("/api/v1/registries/enumerate", "[" + ArmadaJson.Serialize(registry) + "]");
            using HelmStubServer server = new HelmStubServer(stub);
            string registries = await server.FitsAsync("registry-list", "registry", "list").ConfigureAwait(false);
            AssertContains(registry.Id, registries);
            AssertContains("Billing.Core", registries);
            string releases = await server.FitsAsync("release-list", "release", "list").ConfigureAwait(false);
            foreach (string id in new[] { TuiPublishingFixtures.WaitingId, TuiPublishingFixtures.ShippedId }) AssertContains(id, releases);
            string status = await server.FitsAsync("release-status", "release", "status", TuiPublishingFixtures.WaitingId).ConfigureAwait(false);
            AssertContains("Approve the version: Waits for a person", status);
            AssertFalse(status.Contains("WaitingForPerson", StringComparison.Ordinal), "words, not enum names");
            string audit = await server.FitsAsync("release-audit", "release", "audit", TuiPublishingFixtures.ShippedId).ConfigureAwait(false);
            foreach (string text in new[] { "Approved 2.3.0", "nuget-push-key", "9f86d081884c" }) AssertContains(text, audit);
            await server.FitsAsync("toolchains", "toolchain", "list").ConfigureAwait(false);
        }

        private static Task HelpAsync()
        {
            string menu = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Helm", "Program.cs"));
            HashSet<string> named = Regex.Matches(menu, "HelpRow\\(\"([^\"]+)")
                .SelectMany(m => m.Groups[1].Value.Split('|')).Select(part => part.Trim().Split(' ')[0]).ToHashSet(StringComparer.Ordinal);
            List<string> missing = XDocument.Parse(Armada.Helm.Program.DescribeCommandModelXml()).Root!.Elements("Command")
                .Select(c => (string)c.Attribute("Name")!).Where(name => !named.Contains(name)).ToList();
            AssertEqual("", String.Join(", ", missing), "a command that the menu leaves out is found by nobody");
            return Task.CompletedTask;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, _ => body(), tags: new[] { TestTags.Positive });
        }
    }
}
