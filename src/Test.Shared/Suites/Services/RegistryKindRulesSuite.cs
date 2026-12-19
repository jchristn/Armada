namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What each kind of registry promises (AG-8.9): how it writes a version, what its answer about a version means, when
    /// its key is due, and that a registry away from this computer is refused when only local ones are allowed.
    /// </summary>
    public sealed class RegistryKindRulesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RegistryKindRules";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("every_kind_has_a_rule", "Every kind has a name, a key variable, a push command and a word about what cannot be undone", () =>
                {
                    foreach (RegistryKindEnum kind in Enum.GetValues<RegistryKindEnum>())
                    {
                        RegistryKindRule rule = RegistryKindRules.For(kind);
                        AssertEqual(kind, rule.Kind);
                        AssertTrue(rule.Name.Length > 0 && rule.KeyVariable.Length > 0 && rule.PublishCommand.Contains(kind == RegistryKindEnum.Oci ? "{version}" : "{artifact}") && rule.Permanence.Length > 0 && rule.WithdrawalAct.Length > 0, kind.ToString());
                    }

                    AssertTrue(Catch(() => RegistryKindRules.For((RegistryKindEnum)99)) is ArgumentOutOfRangeException, "a kind without a rule");
                    return Task.CompletedTask;
                }),
                Case("versions_are_compared_as_the_registry_does", "Two spellings that a registry treats as one version make one claim", () =>
                {
                    Same(RegistryKindEnum.NuGet, "1.2", "1.2.0"); Same(RegistryKindEnum.NuGet, "1.02.0.0", "1.2.0"); Same(RegistryKindEnum.NuGet, "1.2.0+build.5", "1.2.0"); Same(RegistryKindEnum.NuGet, "1.2.0-RC.1", "1.2.0-rc.1");
                    Same(RegistryKindEnum.PyPi, "1.2", "1.2.0"); Same(RegistryKindEnum.PyPi, "1.0.0-rc.1", "1.0.0rc1"); Same(RegistryKindEnum.PyPi, "1.0-beta2", "1.0b2"); Same(RegistryKindEnum.PyPi, "v1.0.post1", "1.0-1");
                    Same(RegistryKindEnum.Npm, "1.2.0+5", "1.2.0"); Same(RegistryKindEnum.Npm, "v1.2.0", "1.2.0");
                    Other(RegistryKindEnum.NuGet, "1.2.0", "1.2.0.1"); Other(RegistryKindEnum.NuGet, "1.2.0", "1.2.0-rc.1"); Other(RegistryKindEnum.PyPi, "1.0", "1.0.dev1"); Other(RegistryKindEnum.PyPi, "1.10", "1.1"); Other(RegistryKindEnum.Npm, "1.2.0-a", "1.2.0-A");
                    Other(RegistryKindEnum.Oci, "1.2", "1.2.0"); Other(RegistryKindEnum.GitHubReleases, "1.2", "1.2.0");
                    PackageRegistry pypi = new PackageRegistry { Kind = RegistryKindEnum.PyPi };
                    AssertEqual(RegistryKindRules.ClaimKey(pypi, "My_Tool.kit", "1.2"), RegistryKindRules.ClaimKey(pypi, "my-tool-kit", "1.2.0"));
                    AssertEqual("1.0.0_5", RegistryKindRules.NormalizeVersion(RegistryKindEnum.Oci, "1.0.0+5"), "a tag holds no plus");
                    return Task.CompletedTask;
                }),
                Case("absent_means_free_only_where_it_does", "A deleted version is free again at a container registry and at GitHub, and nowhere else", () =>
                {
                    foreach (RegistryKindEnum kind in Enum.GetValues<RegistryKindEnum>())
                    {
                        AssertTrue(RegistryKindRules.AbsentIsFree(kind, false), kind + ": never published");
                        AssertEqual(kind == RegistryKindEnum.Oci || kind == RegistryKindEnum.GitHubReleases, RegistryKindRules.AbsentIsFree(kind, true), kind + ": published before");
                    }

                    return Task.CompletedTask;
                }),
                Case("the_key_is_due_in_its_last_quarter", "A key is due in the last quarter of its life, needs a person in its last three days, and is expired after", () =>
                {
                    DateTime issued = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    DateTime expires = issued.AddDays(100);
                    AssertEqual(RegistryKeyWindowEnum.None, RegistryKindRules.KeyWindow(null, issued, issued.AddYears(9)));
                    AssertEqual(RegistryKeyWindowEnum.Fine, RegistryKindRules.KeyWindow(expires, issued, issued.AddDays(74)));
                    AssertEqual(RegistryKeyWindowEnum.Notice, RegistryKindRules.KeyWindow(expires, issued, issued.AddDays(75)));
                    AssertEqual(RegistryKeyWindowEnum.Notice, RegistryKindRules.KeyWindow(expires, issued, issued.AddDays(96.9)));
                    AssertEqual(RegistryKeyWindowEnum.Decision, RegistryKindRules.KeyWindow(expires, issued, issued.AddDays(97)));
                    AssertEqual(RegistryKeyWindowEnum.Expired, RegistryKindRules.KeyWindow(expires, issued, expires));
                    return Task.CompletedTask;
                }),
                Case("a_command_takes_plain_values_only", "A value that a shell would read as more than a name never reaches a release command", () =>
                {
                    PackageRegistry npm = new PackageRegistry { Kind = RegistryKindEnum.Npm, Url = "https://registry.example" };
                    string template = RegistryKindRules.For(RegistryKindEnum.Npm).PublishCommand;
                    AssertContains("\"./widgets-1.0.0.tgz\"", RegistryKindRules.Fill(template, npm, "widgets", "1.0.0", "widgets-1.0.0.tgz"));
                    AssertFalse(RegistryKindRules.Fill(template, npm, "widgets", "1.0.0+a-b", "a.tgz").Contains("--tag", StringComparison.Ordinal), "a release is the latest one");
                    AssertContains("--ignore-scripts --tag next", RegistryKindRules.Fill(template, npm, "widgets", "1.1.0-rc.1", "a.tgz"), "npm refuses a prerelease without a tag");
                    foreach (string bad in new[] { "a\"; rm -rf x", "$(id)", "`id`", "a b", "a\nb", "-rf", "a&b", "a|b", "a'b", "a>b", "a;b" })
                        AssertTrue(Catch(() => RegistryKindRules.Fill(template, npm, "widgets", "1.0.0", bad)) is ArgumentException, bad);
                    return Task.CompletedTask;
                }),
                Case("github_marks_a_prerelease", "The GitHub release of a prerelease version is created as a prerelease, that of a release is not; a stub stands in for gh", GitHubPrereleaseAsync),
                Case("only_this_computer", "With local registries only, an address away from this computer is refused before anything is sent, also after a redirect", OnlyLoopbackAsync),
                Case("probe_npm", "npm: absent, present with the digest, deprecated, and removed for good", ProbeNpmAsync),
                Case("probe_python", "PyPI: each file is told apart by its hash, and another version of the package is not this one", ProbePythonAsync),
                Case("probe_nuget_folder", "A folder feed: the digest is of the content, whichever way the package is spelled", ProbeFolderAsync),
                Case("probe_image", "Container registry: the digest is of the served bytes, with a Bearer challenge or without", ProbeImageAsync),
                Case("private_package_is_asked_with_the_key", "A private package that answers 404 to anybody without the key is asked again with it, and only a clear answer replaces the absence", PrivatePackageAsync),
                Case("no_answer_is_no_absence", "A registry that is down, refuses or answers nonsense never reads as absent", NoAnswerAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Registry kinds", cases);
        }

        private static async Task GitHubPrereleaseAsync()
        {
            PackageRegistry files = new PackageRegistry { Kind = RegistryKindEnum.GitHubReleases, Url = "https://registry.example" };
            string template = RegistryKindRules.For(RegistryKindEnum.GitHubReleases).PublishCommand;
            foreach (string version in new[] { "1.1.0-rc.1", "1.1.0", "1.1.0+a-b" })
            {
                string command = RegistryKindRules.Fill(template.Replace("{tag}", "v" + version, StringComparison.Ordinal), files, "owner/name", version, "a.zip");
                AssertFalse(command.Contains('{', StringComparison.Ordinal), command);
                AssertEqual(version == "1.1.0-rc.1", command.Contains("--verify-tag --prerelease --title", StringComparison.Ordinal), command);
                if (OperatingSystem.IsWindows()) continue;

                string directory = TestTemp.NewDirectory("gh-stub");
                string log = Path.Combine(directory, "calls.txt");
                string stub = Path.Combine(directory, "gh");
                await File.WriteAllTextAsync(stub, "#!/bin/sh\necho \"$@\" >> \"" + log + "\"\n[ \"$2\" != view ]\n").ConfigureAwait(false);
                File.SetUnixFileMode(stub, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                ProcessStartInfo start = new ProcessStartInfo("/bin/sh") { WorkingDirectory = directory };
                start.ArgumentList.Add("-c");
                start.ArgumentList.Add(command);
                // Only the stub can be found, so nothing can reach GitHub.
                start.Environment["PATH"] = directory;
                using Process run = Process.Start(start)!;
                await run.WaitForExitAsync().ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, command);
                string[] calls = await File.ReadAllLinesAsync(log).ConfigureAwait(false);
                AssertEqual(3, calls.Length, "view, create, upload");
                AssertEqual(version == "1.1.0-rc.1", calls[1].Split(' ').Contains("--prerelease"), calls[1]);
                AssertTrue(calls[1].StartsWith("release create v" + version + " ", StringComparison.Ordinal), calls[1]);
            }
        }

        private static async Task OnlyLoopbackAsync()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Publishing.LoopbackOnly = true;
            foreach (string url in new[] { "https://api.nuget.org/v3/index.json", "https://registry.npmjs.org", "https://192.0.2.7/", "http://10.0.0.1/" })
                AssertNotNull(await RegistryHttp.ProblemAsync(settings, url).ConfigureAwait(false), url);
            AssertNull(await RegistryHttp.ProblemAsync(settings, "http://127.0.0.1:5000/").ConfigureAwait(false));
            AssertNull(await RegistryHttp.ProblemAsync(settings, TestTemp.NewDirectory("feed")).ConfigureAwait(false));
            AssertContains("vault", await RegistryHttp.ProblemAsync(settings, "http://user:word@127.0.0.1/").ConfigureAwait(false) ?? "");

            using RegistryHttp http = new RegistryHttp(settings);
            Exception? direct = await CatchAsync(() => http.SendAsync(HttpMethod.Put, "http://192.0.2.7/widgets")).ConfigureAwait(false);
            AssertTrue(direct is HttpRequestException, "a client asked directly refuses too: " + direct);
            System.Net.HttpListener redirects = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out int port);
            try
            {
                _ = Task.Run(async () =>
                {
                    System.Net.HttpListenerContext context = await redirects.GetContextAsync().ConfigureAwait(false);
                    context.Response.Redirect("http://192.0.2.7/stolen");
                    context.Response.Close();
                });
                Exception? followed = await CatchAsync(() => http.SendAsync(HttpMethod.Get, "http://127.0.0.1:" + port + "/", "Bearer canary")).ConfigureAwait(false);
                AssertTrue(followed is HttpRequestException, "a redirect leaves this computer no better: " + followed);
            }
            finally
            {
                redirects.Close();
            }

            // A HEAD of a layer larger than any answer that is read is fine: nothing is read.
            System.Net.Sockets.TcpListener layers = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            layers.Start();
            try
            {
                Task served = Task.Run(async () =>
                {
                    using System.Net.Sockets.TcpClient client = await layers.AcceptTcpClientAsync().ConfigureAwait(false);
                    System.Net.Sockets.NetworkStream stream = client.GetStream();
                    await stream.ReadAsync(new byte[4096]).ConfigureAwait(false);
                    await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 5000000000\r\nConnection: close\r\n\r\n")).ConfigureAwait(false);
                });
                RegistryResponse there = await http.SendAsync(HttpMethod.Head, "http://127.0.0.1:" + ((System.Net.IPEndPoint)layers.LocalEndpoint).Port + "/blob").ConfigureAwait(false);
                await served.ConfigureAwait(false);
                AssertEqual(200, there.Status);
            }
            finally
            {
                layers.Stop();
            }
        }

        private static async Task ProbeNpmAsync()
        {
            using LocalRegistryHost host = new LocalRegistryHost();
            byte[] file = ReleaseFiles.Npm("@acme/widgets", "1.2.0");
            AssertEqual(RegistryVersionStateEnum.Absent, (await ProbeAsync(RegistryKindEnum.Npm, host.NpmUrl, "@acme/widgets", "1.2.0").ConfigureAwait(false)).State);
            host.SeedNpm("@acme/widgets", "1.2.0", file);
            RegistryProbeResult there = await ProbeAsync(RegistryKindEnum.Npm, host.NpmUrl, "@acme/widgets", "1.2.0").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, there.State, there.Message);
            AssertEqual(ReleaseArtifactDigests.Of(RegistryKindEnum.Npm, file), there.Digest);
            host.RemoveNpm("@acme/widgets", "1.2.0");
            RegistryProbeResult gone = await ProbeAsync(RegistryKindEnum.Npm, host.NpmUrl, "@acme/widgets", "1.2.0").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Absent, gone.State);
            AssertTrue(gone.RemovedForever, "npm keeps the time of a version it deleted");
        }

        private static async Task ProbePythonAsync()
        {
            using LocalRegistryHost host = new LocalRegistryHost();
            byte[] wheel = { 1, 2, 3 };
            host.SeedPython("my_tool-1.2.0-py3-none-any.whl", wheel);
            host.SeedPython("my_tool-1.2.1.tar.gz", new byte[] { 4 });
            RegistryProbeResult there = await ProbeAsync(RegistryKindEnum.PyPi, host.PythonUrl, "My.Tool", "1.2").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, there.State, there.Message);
            AssertEqual(1, there.Files.Count, "the file of 1.2.1 is not of 1.2.0");
            AssertEqual("sha256:" + ReleaseArtifactDigests.Sha256(wheel), there.Files[0].Digest);
            AssertEqual(RegistryVersionStateEnum.Absent, (await ProbeAsync(RegistryKindEnum.PyPi, host.PythonUrl, "my-tool", "1.2.2").ConfigureAwait(false)).State);
        }

        private static async Task ProbeFolderAsync()
        {
            string feed = TestTemp.NewDirectory("nuget-feed");
            byte[] file = ReleaseFiles.NuGet("Acme.Widgets", "1.2.0");
            AssertEqual(RegistryVersionStateEnum.Absent, (await ProbeAsync(RegistryKindEnum.NuGet, feed, "Acme.Widgets", "1.2.0").ConfigureAwait(false)).State);
            File.WriteAllBytes(Path.Combine(feed, "Acme.Widgets.1.2.0.nupkg"), file);
            RegistryProbeResult there = await ProbeAsync(RegistryKindEnum.NuGet, feed, "acme.widgets", "1.2").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, there.State, there.Message);
            AssertEqual(ReleaseArtifactDigests.OfNuGet(file), there.Digest);
            AssertEqual(RegistryVersionStateEnum.Unreachable, (await ProbeAsync(RegistryKindEnum.NuGet, Path.Combine(feed, "missing"), "Acme.Widgets", "1.2.0").ConfigureAwait(false)).State, "a missing folder is no empty feed");
        }

        private static async Task ProbeImageAsync()
        {
            using LocalRegistryHost host = new LocalRegistryHost();
            PackageRegistry registry = new PackageRegistry { Kind = RegistryKindEnum.Oci, Url = host.ImageUrl };
            ArmadaSettings settings = Local();
            using RegistryHttp http = new RegistryHttp(settings);
            byte[] image = ReleaseFiles.Image("one", "amd64", "arm64");
            AssertEqual(RegistryVersionStateEnum.Absent, (await ProbeAsync(RegistryKindEnum.Oci, host.ImageUrl, "acme/widgets", "1.2.0").ConfigureAwait(false)).State);
            await new OciRegistryClient(http, registry, "acme/widgets", null).PushAsync(ReleaseArtifactDigests.ReadLayout(image), "1.2.0").ConfigureAwait(false);
            RegistryProbeResult there = await ProbeAsync(RegistryKindEnum.Oci, host.ImageUrl, "acme/widgets", "1.2.0").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, there.State, there.Message);
            AssertEqual(ReleaseArtifactDigests.Of(RegistryKindEnum.Oci, image), there.Digest);
            AssertEqual(2, there.Files.Count, "both platforms are named");
            List<string> taken = host.Taken.Where(t => t.StartsWith("manifest", StringComparison.Ordinal)).ToList();
            AssertEqual("manifest acme/widgets 1.2.0", taken.Last(), "the tag points at the index after every image is there");
            AssertEqual(3, taken.Count);
        }

        private static async Task PrivatePackageAsync()
        {
            using ReleaseWorld world = await ReleaseWorld.CreateAsync().ConfigureAwait(false);
            world.Host.Key = StandingReleaseKeys.Canary;
            world.Host.HiddenFromAnonymous = true;
            world.Host.SeedNpm("widgets", "1.2.0", ReleaseFiles.Npm("widgets", "1.2.0"));
            PackageRegistry registry = await world.RegistryAsync(RegistryKindEnum.Npm, "widgets").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Absent, (await world.Now.Registries.ProbeAsync(registry, "widgets", "1.2.0", "run_a").ConfigureAwait(false)).State, "without a key there is nothing else to ask");

            registry.SecretId = (await world.Db.VaultSecrets.CreateAsync(new Secret { TenantId = EmployeeFixture.TenantA, Name = "npm-key" }, null).ConfigureAwait(false)).Id;
            RegistryProbeResult there = await world.Now.Registries.ProbeAsync(registry, "widgets", "1.2.0", "run_a").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Present, there.State, there.Message);
            AssertTrue(there.UsedCredential, "the key told it");
            RegistryProbeResult free = await world.Now.Registries.ProbeAsync(registry, "widgets", "1.3.0", "run_a").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Absent, free.State, free.Message);

            // Down for whoever has the key: the answer without it stands, with what it said.
            world.Host.Down = true;
            RegistryProbeResult unclear = await world.Now.Registries.ProbeAsync(registry, "widgets", "1.2.0", "run_a").ConfigureAwait(false);
            AssertEqual(RegistryVersionStateEnum.Absent, unclear.State, unclear.Message);
            AssertFalse(unclear.UsedCredential, "the answer is the one without the key");
        }

        private static async Task NoAnswerAsync()
        {
            using LocalRegistryHost host = new LocalRegistryHost { Down = true };
            foreach (RegistryKindEnum kind in new[] { RegistryKindEnum.Npm, RegistryKindEnum.PyPi, RegistryKindEnum.Oci })
                AssertEqual(RegistryVersionStateEnum.Unreachable, (await ProbeAsync(kind, kind == RegistryKindEnum.Npm ? host.NpmUrl : kind == RegistryKindEnum.PyPi ? host.PythonUrl : host.ImageUrl, "widgets", "1.0.0").ConfigureAwait(false)).State, kind.ToString());
            AssertEqual(RegistryVersionStateEnum.Unreachable, (await ProbeAsync(RegistryKindEnum.Npm, "http://127.0.0.1:1/", "widgets", "1.0.0").ConfigureAwait(false)).State, "nothing listens");
            AssertEqual(RegistryVersionStateEnum.Unreachable, (await ProbeAsync(RegistryKindEnum.NuGet, host.ImageUrl + "/v3/index.json", "widgets", "1.0.0").ConfigureAwait(false)).State, "no service index");
        }

        private static ArmadaSettings Local()
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Publishing.LoopbackOnly = true;
            return settings;
        }

        private static async Task<RegistryProbeResult> ProbeAsync(RegistryKindEnum kind, string url, string package, string version)
        {
            ArmadaSettings settings = Local();
            using RegistryHttp http = new RegistryHttp(settings);
            return await new RegistryProbe(settings, http).CheckAsync(new PackageRegistry { Kind = kind, Url = url }, package, version).ConfigureAwait(false);
        }

        private static void Same(RegistryKindEnum kind, string one, string other)
        {
            AssertEqual(RegistryKindRules.VersionKey(kind, one), RegistryKindRules.VersionKey(kind, other), kind + " " + one + " is " + other);
        }

        private static void Other(RegistryKindEnum kind, string one, string other)
        {
            AssertFalse(RegistryKindRules.VersionKey(kind, one) == RegistryKindRules.VersionKey(kind, other), kind + " " + one + " is not " + other);
        }

        private static Exception? Catch(Action act)
        {
            try { act(); return null; }
            catch (Exception ex) { return ex; }
        }

        private static async Task<Exception?> CatchAsync(Func<Task> act)
        {
            try { await act().ConfigureAwait(false); return null; }
            catch (Exception ex) { return ex; }
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, _ => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
