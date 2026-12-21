namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Kubernetes artifacts in <c>k8s/</c> (Kustomize base and components), <c>minikube/</c> and <c>k3s/</c>
    /// (overlays): the Admiral is one StatefulSet with exactly one replica that no overlay, patch or autoscaler changes;
    /// every Armada image is pinned to <see cref="Constants.ProductVersion"/>; the only Secrets are the
    /// <c>secrets.example.yaml</c> files and they hold placeholders; every pod runs as non-root with resources and
    /// probes; the Admiral settings files parse as Admiral settings in hosted split mode. The YAML is checked by
    /// structure from its text (the repository has no YAML library). When kubectl is on PATH, <c>kubectl
    /// kustomize</c> renders every folder (and the base with both optional components) and the rendered output gets
    /// the same checks; that case is skipped otherwise.
    /// </summary>
    public sealed class KubernetesManifestsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.KubernetesManifests";
        private const string AdmiralName = "armada-admiral";
        private const string Placeholder = "REPLACE_ME";

        private static readonly string[] _Folders = { "k8s", "minikube", "k3s" };
        private static readonly string[] _ArmadaImages = { "jchristn77/armada-server", "jchristn77/armada-dashboard", "jchristn77/armada-proxy", "jchristn77/armada-onboarding" };
        private static readonly string[] _WorkloadKinds = { "Deployment", "StatefulSet", "DaemonSet", "ReplicaSet", "Job", "CronJob", "Pod" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the KubernetesManifests suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            string? kubectl = FindKubectl();
            string? kubectlSkip = kubectl == null ? "kubectl is not on PATH (kubectl kustomize renders the manifests)." : null;
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("folders_are_kustomizations", "k8s, minikube and k3s each have a kustomization, a README and a secrets.example.yaml; the overlays build on ../k8s", TestTags.Positive, null, () =>
            {
                string root = FindRepositoryRoot();
                foreach (string folder in _Folders)
                {
                    AssertTrue(File.Exists(Path.Combine(root, folder, "kustomization.yaml")), folder + "/kustomization.yaml exists");
                    AssertTrue(File.Exists(Path.Combine(root, folder, "README.md")), folder + "/README.md exists");
                    AssertTrue(File.Exists(Path.Combine(root, folder, "secrets.example.yaml")), folder + "/secrets.example.yaml exists");
                }

                foreach (string overlay in new[] { "minikube", "k3s" })
                {
                    string text = File.ReadAllText(Path.Combine(root, overlay, "kustomization.yaml"));
                    AssertTrue(Regex.IsMatch(text, @"^resources:\s*\n\s+-\s+\.\./k8s\s*$", RegexOptions.Multiline), overlay + " uses ../k8s as its first resource");
                }
            }));

            cases.Add(Case("admiral_is_one_statefulset_replica", "The Admiral is one StatefulSet with replicas: 1, and no overlay or component patches its replica count", TestTags.Positive, null, () =>
            {
                List<KubernetesManifestDocument> documents = LoadRepositoryDocuments();
                List<KubernetesManifestDocument> admirals = documents.Where(d => _WorkloadKinds.Contains(d.Kind) && d.Name == AdmiralName).ToList();
                AssertEqual(1, admirals.Count, "exactly one Admiral workload in the manifests");
                AssertEqual("StatefulSet", admirals[0].Kind, "the Admiral is a StatefulSet");
                AssertEqual(1, SpecReplicas(admirals[0].Text), "the Admiral StatefulSet has replicas: 1");

                foreach (string kustomization in KustomizationFiles())
                {
                    string text = File.ReadAllText(kustomization);
                    AssertFalse(Regex.IsMatch(text, @"^replicas:", RegexOptions.Multiline), kustomization + " uses no replicas transformer");
                    foreach (KustomizePatch patch in Patches(kustomization))
                    {
                        if (!patch.Targets(AdmiralName)) continue;
                        AssertFalse(patch.Text.Contains("/spec/replicas", StringComparison.Ordinal) || Regex.IsMatch(patch.Text, @"^\s*replicas:", RegexOptions.Multiline),
                            kustomization + " patches the Admiral's replica count");
                    }
                }
            }));

            cases.Add(Case("no_autoscaler_targets_admiral", "No HorizontalPodAutoscaler or KEDA ScaledObject targets the Admiral; the onboarding service has the only autoscaler", TestTags.Positive, null, () =>
            {
                List<KubernetesManifestDocument> documents = LoadRepositoryDocuments();
                AssertNoAutoscalerOnAdmiral(documents, "manifests");
                AssertTrue(documents.Any(d => d.Kind == "HorizontalPodAutoscaler" && ScaleTargetName(d.Text) == "armada-onboarding"), "the onboarding autoscaler is found (the check is not vacuous)");
            }));

            cases.Add(Case("armada_images_pinned_to_product_version", "Every Armada image and every images: newTag is v" + Constants.ProductVersion + ", and the base runs all four images", TestTags.Positive, null, () =>
            {
                string expected = "v" + Constants.ProductVersion;
                HashSet<string> seen = new HashSet<string>();
                foreach (string file in ManifestFiles())
                {
                    string text = File.ReadAllText(file);
                    AssertImagesPinned(text, file, expected, seen);
                }

                foreach (string image in _ArmadaImages)
                {
                    AssertTrue(seen.Contains(image), "the manifests run " + image + ":" + expected);
                }
            }));

            cases.Add(Case("secrets_only_in_examples_with_placeholders", "The only Secret manifests are the secrets.example.yaml files, every value in them is a REPLACE_ME placeholder, and real secrets.yaml files are git-ignored", TestTags.Positive, null, () =>
            {
                string root = FindRepositoryRoot();
                int secrets = 0;
                foreach (string file in ManifestFiles())
                {
                    string fileName = Path.GetFileName(file);
                    string text = File.ReadAllText(file);
                    if (fileName == "kustomization.yaml")
                    {
                        AssertFalse(text.Contains("secretGenerator:", StringComparison.Ordinal), file + " generates no Secret");
                    }

                    foreach (KubernetesManifestDocument document in SplitDocuments(text, file))
                    {
                        if (document.Kind != "Secret") continue;
                        AssertEqual("secrets.example.yaml", fileName, "Secret " + document.Name + " is only in a secrets.example.yaml (found in " + file + ")");
                        secrets++;
                        List<string> values = SecretValues(document.Text);
                        AssertTrue(values.Count > 0, "Secret " + document.Name + " in " + file + " has values");
                        foreach (string value in values)
                        {
                            AssertTrue(value.Contains(Placeholder, StringComparison.Ordinal), "Secret " + document.Name + " in " + file + " holds only placeholders, found: " + value);
                        }
                    }

                    if (file.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        foreach (Match match in Regex.Matches(text, "\"([A-Za-z]*(?:[Pp]assword|[Ss]ecret|[Tt]oken|[Kk]ey))\"\\s*:\\s*\"([^\"]*)\""))
                        {
                            string value = match.Groups[2].Value;
                            AssertTrue(value.Length == 0 || Regex.IsMatch(value, "^__ARMADA_[A-Z_]+__$"), file + " sets " + match.Groups[1].Value + " to a value; secrets come from a Secret");
                        }
                    }
                }

                AssertTrue(secrets >= 3, "the example Secrets were parsed (found " + secrets + ")");
                string gitignore = File.ReadAllText(Path.Combine(root, ".gitignore"));
                foreach (string folder in _Folders)
                {
                    AssertContains("/" + folder + "/secrets.yaml", gitignore, ".gitignore keeps " + folder + "/secrets.yaml out of the repository");
                }
            }));

            cases.Add(Case("every_pod_runs_as_non_root", "Every pod spec sets runAsNonRoot: true, drops privilege escalation, and has resources and probes; no patch turns non-root off", TestTags.Positive, null, () =>
            {
                List<KubernetesManifestDocument> documents = LoadRepositoryDocuments();
                int workloads = AssertPodsHardened(documents, "manifests");
                AssertTrue(workloads >= 5, "the workloads were parsed (found " + workloads + ")");
                foreach (string file in ManifestFiles())
                {
                    string text = File.ReadAllText(file);
                    AssertFalse(Regex.IsMatch(text, @"runAsNonRoot""?\s*:\s*false"), file + " never sets runAsNonRoot: false");
                    AssertFalse(Regex.IsMatch(text, @"privileged""?\s*:\s*true"), file + " runs nothing privileged");
                }
            }));

            cases.Add(Case("admiral_settings_parse_in_hosted_split_mode", "The Admiral settings files parse as Admiral settings: hosted mode, split mode, Harbor auth, 0.0.0.0, ports 7890 and 7891, data under /app/data", TestTags.Positive, null, () =>
            {
                string root = FindRepositoryRoot();
                string[] files = { Path.Combine(root, "k8s", "admiral", "settings.json"), Path.Combine(root, "k8s", "components", "admiral-postgres", "settings-postgres.json") };
                foreach (string file in files)
                {
                    string text = File.ReadAllText(file);
                    AssertTrue(Regex.IsMatch(text, "\"hostedMode\"\\s*:\\s*true"), file + " turns hosted mode on");
                    AssertContains("__ARMADA_MCP_PUBLIC_URL__", text, file + " takes the MCP URL from the overlay");
                    ArmadaSettings settings = ArmadaSettings.Parse(Seeded(text));
                    AssertEqual("https://admiral.example.test", settings.A2A.PublicBaseUrl, file + " puts the public address into Agent Cards");
                    AssertEqual(MasterKeySourceEnum.File, settings.Vault.MasterKeySource, file + " reads the master key from a file");
                    AssertEqual("/run/secrets/armada/master.key", settings.Vault.MasterKeyFile, file + " names the mounted key");
                    AssertEqual("0.0.0.0", settings.Rest.Hostname, file + " listens on all interfaces");
                    AssertEqual(7890, settings.AdmiralPort, file + " REST port");
                    AssertEqual(7891, settings.McpPort, file + " MCP port");
                    AssertEqual(DeploymentModeEnum.Split, settings.DeploymentMode, file + " is split mode");
                    AssertTrue(settings.RequireHarborForLaunch, file + " keeps tenant work off the Admiral host");
                    AssertTrue(settings.Harbor.RequireAuth, file + " requires Harbor credentials");
                    AssertEqual("https://mcp.example.test/mcp", settings.Harbor.AdvertisedMcpBaseUrl, file + " advertises the overlay's MCP URL");
                    AssertFalse(settings.AllowSelfRegistration, file + " leaves sign-up to the onboarding service");
                    AssertStartsWith("/app/data", settings.DataDirectory, file + " keeps data on the volume");
                }

                ArmadaSettings sqlite = ArmadaSettings.Parse(Seeded(File.ReadAllText(files[0])));
                AssertEqual(DatabaseTypeEnum.Sqlite, sqlite.Database.Type, "the base uses SQLite");
                // The settings make the path a full one, which on Windows adds a drive.
                AssertStartsWith(Path.GetFullPath("/app/data/"), sqlite.Database.Filename, "the SQLite file is on the Admiral volume");
                ArmadaSettings postgres = ArmadaSettings.Parse(Seeded(File.ReadAllText(files[1])));
                AssertEqual(DatabaseTypeEnum.Postgresql, postgres.Database.Type, "the admiral-postgres component uses PostgreSQL");
                AssertEqual("armada-admiral-db", postgres.Database.Hostname, "the component's database service");
            }));

            cases.Add(Case("admiral_mounts_the_master_key", "The Admiral mounts the vault's master key from a Secret of its own, which every example holds, and every token of the settings files is filled in by the init container", TestTags.Positive, null, () =>
            {
                string root = FindRepositoryRoot();
                string statefulSet = File.ReadAllText(Path.Combine(root, "k8s", "admiral", "statefulset.yaml"));
                AssertContains("secretName: armada-admiral-master-key", statefulSet, "the key comes from a Secret");
                AssertContains("mountPath: /run/secrets/armada", statefulSet, "the key is mounted where the settings look for it");
                AssertContains("path: master.key", statefulSet, "under the name the settings give");
                foreach (string folder in _Folders)
                {
                    string example = File.ReadAllText(Path.Combine(root, folder, "secrets.example.yaml"));
                    AssertContains("name: armada-admiral-master-key", example, folder + " has the Secret in its example");
                    AssertContains("ARMADA_MASTER_KEY: " + Placeholder, example, folder + " holds a placeholder for the key");
                }

                foreach (string file in ManifestFiles().Where(f => f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)))
                {
                    foreach (Match token in Regex.Matches(File.ReadAllText(file), "__ARMADA_[A-Z_]+?__"))
                        AssertContains("s|" + token.Value + "|", statefulSet, "the init container fills in " + token.Value + " of " + file);
                }
            }));

            cases.Add(Case("kubectl_kustomize_renders_every_folder", "kubectl kustomize renders k8s, minikube, k3s and the base with both components; the rendered output keeps one Admiral replica, no autoscaler on it, no Secret, pinned images and non-root pods", TestTags.Process, kubectlSkip, () =>
            {
                string root = FindRepositoryRoot();
                string expected = "v" + Constants.ProductVersion;
                List<string> targets = _Folders.Select(f => Path.Combine(root, f)).ToList();
                // Under the build output, not the system temp folder: kustomize resolves symlinks (macOS /var is one)
                // before it follows the relative path back to the repository.
                string componentsDir = Path.Combine(AppContext.BaseDirectory, "k8s-components-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(componentsDir);
                string relativeBase = Path.GetRelativePath(componentsDir, Path.Combine(root, "k8s")).Replace('\\', '/');
                if (!Path.IsPathRooted(relativeBase))
                {
                    File.WriteAllText(Path.Combine(componentsDir, "kustomization.yaml"),
                        "apiVersion: kustomize.config.k8s.io/v1beta1\nkind: Kustomization\nnamespace: armada\nresources:\n  - " + relativeBase +
                        "\ncomponents:\n  - " + relativeBase + "/components/postgres\n  - " + relativeBase + "/components/admiral-postgres\n");
                    targets.Add(componentsDir);
                }

                try
                {
                    foreach (string target in targets)
                    {
                        AssertRendered(RunKustomize(kubectl!, target), target, expected);
                    }
                }
                finally
                {
                    Directory.Delete(componentsDir, true);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Kubernetes Manifests",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertRendered(string rendered, string target, string expected)
        {
            List<KubernetesManifestDocument> documents = SplitDocuments(rendered, target);
            List<KubernetesManifestDocument> admirals = documents.Where(d => _WorkloadKinds.Contains(d.Kind) && d.Name == AdmiralName).ToList();
            AssertEqual(1, admirals.Count, target + " renders one Admiral workload");
            AssertEqual("StatefulSet", admirals[0].Kind, target + " renders the Admiral as a StatefulSet");
            AssertEqual(1, SpecReplicas(admirals[0].Text), target + " renders the Admiral with replicas: 1");
            AssertNoAutoscalerOnAdmiral(documents, target);
            AssertFalse(documents.Any(d => d.Kind == "Secret"), target + " renders no Secret");
            AssertTrue(documents.All(d => d.Kind == "Namespace" || Regex.IsMatch(d.Text, @"^  namespace: armada\s*$", RegexOptions.Multiline)), target + " puts every resource in the armada namespace");
            AssertPodsHardened(documents, target);
            HashSet<string> seen = new HashSet<string>();
            AssertImagesPinned(rendered, target, expected, seen);
            foreach (string image in _ArmadaImages)
            {
                AssertTrue(seen.Contains(image), target + " renders " + image);
            }
        }

        private static string Seeded(string text)
        {
            return text.Replace("__ARMADA_MCP_PUBLIC_URL__", "https://mcp.example.test/mcp", StringComparison.Ordinal)
                .Replace("__ARMADA_ADMIRAL_PUBLIC_URL__", "https://admiral.example.test", StringComparison.Ordinal)
                .Replace("__ARMADA_DB_PASSWORD__", "test-password", StringComparison.Ordinal);
        }

        private static string FindRepositoryRoot()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, "src")) &&
                    Directory.Exists(Path.Combine(current.FullName, "k8s")) &&
                    File.Exists(Path.Combine(current.FullName, "README.md")))
                {
                    return current.FullName;
                }

                current = current.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate repository root (with k8s/) from test base directory.");
        }

        private static string? FindKubectl()
        {
            return HarborRuntimeDetector.ResolveOnPath("kubectl", Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows());
        }

        private static List<string> ManifestFiles()
        {
            string root = FindRepositoryRoot();
            List<string> files = new List<string>();
            foreach (string folder in _Folders)
            {
                foreach (string file in Directory.EnumerateFiles(Path.Combine(root, folder), "*", SearchOption.AllDirectories))
                {
                    string extension = Path.GetExtension(file).ToLowerInvariant();
                    string name = Path.GetFileName(file);
                    // Local secrets.yaml files are git-ignored operator copies, not repository content.
                    if (name == "secrets.yaml") continue;
                    if (extension == ".yaml" || extension == ".yml" || extension == ".json") files.Add(file);
                }
            }

            files.Sort(StringComparer.Ordinal);
            return files;
        }

        private static List<string> KustomizationFiles()
        {
            return ManifestFiles().Where(f => Path.GetFileName(f) == "kustomization.yaml").ToList();
        }

        private static List<KubernetesManifestDocument> LoadRepositoryDocuments()
        {
            List<KubernetesManifestDocument> documents = new List<KubernetesManifestDocument>();
            foreach (string file in ManifestFiles())
            {
                if (!file.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) && !file.EndsWith(".yml", StringComparison.OrdinalIgnoreCase)) continue;
                documents.AddRange(SplitDocuments(File.ReadAllText(file), file));
            }

            return documents;
        }

        private static List<KubernetesManifestDocument> SplitDocuments(string text, string source)
        {
            List<KubernetesManifestDocument> documents = new List<KubernetesManifestDocument>();
            string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
            StringBuilder current = new StringBuilder();
            foreach (string line in normalized.Split('\n'))
            {
                if (line.TrimEnd() == "---")
                {
                    AddDocument(documents, current.ToString(), source);
                    current.Clear();
                    continue;
                }

                current.Append(line).Append('\n');
            }

            AddDocument(documents, current.ToString(), source);
            return documents;
        }

        private static void AddDocument(List<KubernetesManifestDocument> documents, string text, string source)
        {
            Match kind = Regex.Match(text, @"^kind:\s*(\S+)\s*$", RegexOptions.Multiline);
            if (!kind.Success) return;
            documents.Add(new KubernetesManifestDocument(source, kind.Groups[1].Value, MetadataName(text), text));
        }

        private static string MetadataName(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimEnd() != "metadata:") continue;
                for (int j = i + 1; j < lines.Length; j++)
                {
                    if (lines[j].Length > 0 && !lines[j].StartsWith(" ", StringComparison.Ordinal) && !lines[j].StartsWith("#", StringComparison.Ordinal)) break;
                    Match name = Regex.Match(lines[j], @"^  name:\s*(\S+)\s*$");
                    if (name.Success) return name.Groups[1].Value;
                }
            }

            return "";
        }

        private static int SpecReplicas(string text)
        {
            MatchCollection matches = Regex.Matches(text, @"^  replicas:\s*(\d+)\s*$", RegexOptions.Multiline);
            AssertEqual(1, matches.Count, "one spec.replicas field");
            return Int32.Parse(matches[0].Groups[1].Value);
        }

        private static string ScaleTargetName(string text)
        {
            Match match = Regex.Match(text, @"scaleTargetRef:\s*\n(?:\s+\S.*\n)*?\s+name:\s*(\S+)");
            return match.Success ? match.Groups[1].Value : "";
        }

        private static void AssertNoAutoscalerOnAdmiral(List<KubernetesManifestDocument> documents, string label)
        {
            foreach (KubernetesManifestDocument document in documents)
            {
                if (document.Kind == "HorizontalPodAutoscaler")
                {
                    AssertNotEqual(AdmiralName, ScaleTargetName(document.Text), label + ": HorizontalPodAutoscaler " + document.Name + " targets the Admiral");
                }

                if (document.Kind == "ScaledObject")
                {
                    AssertFalse(Regex.IsMatch(document.Text, @"^\s+name:\s*" + AdmiralName + @"\s*$", RegexOptions.Multiline), label + ": ScaledObject " + document.Name + " targets the Admiral");
                }
            }
        }

        private static void AssertImagesPinned(string text, string label, string expectedTag, HashSet<string> seen)
        {
            foreach (Match match in Regex.Matches(text, @"image:\s*[""']?(jchristn77/armada-[a-z-]+)(?::([^\s""']+))?"))
            {
                string image = match.Groups[1].Value;
                seen.Add(image);
                AssertTrue(match.Groups[2].Success, label + " pins a tag on " + image);
                AssertEqual(expectedTag, match.Groups[2].Value, label + " pins " + image + " to the release tag");
            }

            foreach (Match match in Regex.Matches(text, @"^\s*newTag:\s*[""']?([^\s""']+)", RegexOptions.Multiline))
            {
                AssertEqual(expectedTag, match.Groups[1].Value, label + " sets images: newTag to the release tag");
            }
        }

        private static int AssertPodsHardened(List<KubernetesManifestDocument> documents, string label)
        {
            int workloads = 0;
            foreach (KubernetesManifestDocument document in documents)
            {
                if (!_WorkloadKinds.Contains(document.Kind)) continue;
                workloads++;
                string where = label + ": " + document.Kind + " " + document.Name;
                AssertTrue(Regex.IsMatch(document.Text, @"^\s+runAsNonRoot:\s*true\s*$", RegexOptions.Multiline), where + " sets runAsNonRoot: true");
                // Without it Kubernetes sets ARMADA_ONBOARDING_PORT=tcp://... for the Service, and the onboarding service refuses its settings.
                AssertTrue(Regex.IsMatch(document.Text, @"^\s+enableServiceLinks:\s*false\s*$", RegexOptions.Multiline), where + " sets enableServiceLinks: false");
                int containers = Regex.Matches(document.Text, @"^[\s-]+image:\s*\S+", RegexOptions.Multiline).Count;
                AssertTrue(containers > 0, where + " has containers");
                AssertEqual(containers, Regex.Matches(document.Text, @"^\s+allowPrivilegeEscalation:\s*false\s*$", RegexOptions.Multiline).Count, where + " forbids privilege escalation in every container");
                AssertEqual(containers, Regex.Matches(document.Text, @"^\s+limits:\s*$", RegexOptions.Multiline).Count, where + " sets resource limits on every container");
                AssertTrue(Regex.IsMatch(document.Text, @"^\s+readinessProbe:", RegexOptions.Multiline), where + " has a readiness probe");
                AssertTrue(Regex.IsMatch(document.Text, @"^\s+livenessProbe:", RegexOptions.Multiline), where + " has a liveness probe");
            }

            return workloads;
        }

        private static List<string> SecretValues(string text)
        {
            List<string> values = new List<string>();
            bool inData = false;
            foreach (string line in text.Split('\n'))
            {
                if (Regex.IsMatch(line, @"^(stringData|data):\s*$"))
                {
                    inData = true;
                    continue;
                }

                if (line.Length > 0 && !line.StartsWith(" ", StringComparison.Ordinal) && !line.StartsWith("#", StringComparison.Ordinal))
                {
                    inData = false;
                    continue;
                }

                if (!inData) continue;
                Match entry = Regex.Match(line, @"^  [A-Za-z0-9_.-]+:\s*(.*)$");
                if (entry.Success) values.Add(entry.Groups[1].Value.Trim());
            }

            return values;
        }

        private static List<KustomizePatch> Patches(string kustomizationFile)
        {
            List<KustomizePatch> patches = new List<KustomizePatch>();
            string directory = Path.GetDirectoryName(kustomizationFile)!;
            string text = File.ReadAllText(kustomizationFile).Replace("\r\n", "\n", StringComparison.Ordinal);
            Match section = Regex.Match(text, @"^patches:\s*\n((?:(?:[ \t]+.*)?\n)*)", RegexOptions.Multiline);
            if (!section.Success) return patches;

            List<string> blocks = new List<string>();
            StringBuilder current = new StringBuilder();
            foreach (string line in section.Groups[1].Value.Split('\n'))
            {
                if (line.StartsWith("  - ", StringComparison.Ordinal) && current.Length > 0)
                {
                    blocks.Add(current.ToString());
                    current.Clear();
                }

                current.Append(line).Append('\n');
            }

            if (current.Length > 0) blocks.Add(current.ToString());

            foreach (string block in blocks)
            {
                Match target = Regex.Match(block, @"target:\s*\n(?:\s+(?!name:)\S.*\n)*?\s+name:\s*(\S+)");
                // An entry-level "path:" names a patch file; deeper ones are JSON6902 operation paths inside an inline patch.
                Match path = Regex.Match(block, @"^(?:  - |    )path:\s*(\S+)\s*$", RegexOptions.Multiline);
                string patchText = block;
                string name = target.Success ? target.Groups[1].Value : "";
                if (path.Success)
                {
                    patchText = File.ReadAllText(Path.Combine(directory, path.Groups[1].Value));
                    if (name.Length == 0) name = MetadataName(patchText);
                }

                patches.Add(new KustomizePatch(name, patchText));
            }

            return patches;
        }

        private static string RunKustomize(string kubectl, string directory)
        {
            using Process process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = kubectl,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            process.StartInfo.ArgumentList.Add("kustomize");
            process.StartInfo.ArgumentList.Add(directory);
            process.Start();
            Task<string> stdout = process.StandardOutput.ReadToEndAsync();
            Task<string> stderr = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(120000))
            {
                try { process.Kill(true); } catch (InvalidOperationException) { }
                throw new TimeoutException("kubectl kustomize " + directory + " did not finish within 120 seconds");
            }

            process.WaitForExit();
            AssertEqual(0, process.ExitCode, "kubectl kustomize " + directory + " succeeds: " + stderr.Result);
            return stdout.Result;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, string? skipReason, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag },
                skip: skipReason != null,
                skipReason: skipReason);
        }

        #endregion
    }
}
