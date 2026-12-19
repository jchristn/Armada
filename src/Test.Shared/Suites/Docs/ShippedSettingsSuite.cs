namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The settings files that ship for Docker, Kubernetes and the factory reset hold settings of this release only, the
    /// factory file holds the defaults, and the compose files keep the master key and the Admiral's data.
    /// </summary>
    public sealed class ShippedSettingsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Docs.ShippedSettings";

        private static readonly string[] _Files =
        {
            "factory/settings.json", "docker/armada/armada.json", "docker/armada/armada.split.json", "k8s/admiral/settings.json",
            "k8s/components/admiral-postgres/settings-postgres.json"
        };

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Settings and compose files that ship", new List<TestCaseDescriptor>
            {
                Case("no_removed_or_unknown_setting", "Every setting of a shipped file is in the 2.0 surface, and none was removed", KnownSettings),
                Case("factory_settings_are_the_defaults", "The factory reset writes the defaults of a new installation", FactoryDefaults),
                Case("compose_keeps_the_key_and_the_data", "The compose files mount the master key and keep the Admiral's data directory", Compose)
            });
        }

        private static void KnownSettings()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            HashSet<string> known = new HashSet<string>(surface.Settings.Select(s => s.Key), StringComparer.OrdinalIgnoreCase);
            AssertTrue(known.Count > 300, "the surface lists the settings");
            foreach (string file in _Files)
            {
                List<string> unknown = Paths((JsonObject)JsonNode.Parse(Read(file))!, "").Where(p => !known.Contains(p)).ToList();
                AssertEqual("", String.Join(", ", unknown), file + " holds settings this release does not read");
                AssertEqual("", String.Join(", ", LeftoverSettings.Find(Full(file)).Select(e => e.Name)), file + " holds removed settings");
            }
        }

        private static void FactoryDefaults()
        {
            JsonSerializerOptions options = new JsonSerializerOptions { WriteIndented = true };
            string expected = JsonSerializer.Serialize(new ArmadaSettings(), options);
            ArmadaSettings factory = ArmadaSettings.Parse(Read("factory/settings.json"));
            factory.Database.Filename = new ArmadaSettings().Database.Filename;
            AssertEqual(expected, JsonSerializer.Serialize(factory, options), "factory/settings.json changes a default");
        }

        private static void Compose()
        {
            foreach (string file in new string[] { "docker/armada/compose.yaml", "docker/armada/compose.split.yaml" })
            {
                string text = Read(file);
                AssertContains("- admiral-data:/app/data\n", text, file + " keeps the Admiral's data directory");
                AssertTrue(Regex.IsMatch(text, "source: armada-master-key\\s+target: /app/data/master\\.key"), file + " mounts the master key");
                AssertContains("/docker/armada/secrets/", Read(".gitignore"), "the key stays out of the repository");
            }
        }

        private static IEnumerable<string> Paths(JsonObject node, string prefix)
        {
            foreach (KeyValuePair<string, JsonNode?> property in node)
            {
                if (property.Value is JsonObject child && child.Count > 0)
                {
                    foreach (string path in Paths(child, prefix + property.Key + ".")) yield return path;
                }
                else
                {
                    yield return prefix + property.Key;
                }
            }
        }

        private static string Full(string path)
        {
            return Path.Combine(DashboardSource.RepoRoot(), path.Replace('/', Path.DirectorySeparatorChar));
        }

        private static string Read(string path)
        {
            return File.ReadAllText(Full(path)).Replace("\r\n", "\n", StringComparison.Ordinal);
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, (CancellationToken ct) =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
