namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Hosted mode host isolation (2.0.0), in process: the outbound URL guard's address classification (IPv4 and IPv6
    /// literals, mapped, NAT64 and 6to4 forms), host name resolution and connect-time refusal, repository URL validation
    /// in and out of hosted mode, and the hosted-mode policy's vessel input, merge entry and GitHub token rules.
    /// </summary>
    public sealed class HostedModePolicySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.HostedModePolicy";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("blocked_ipv4", "Loopback, private, link-local, CGNAT, reserved and multicast IPv4 addresses are blocked", TestTags.Negative, () =>
            {
                string[] blocked = new[]
                {
                    "0.0.0.0", "10.1.2.3", "127.0.0.1", "127.255.255.254", "169.254.169.254", "172.16.0.1", "172.31.255.255",
                    "192.168.1.1", "100.64.0.1", "100.127.255.255", "192.0.0.8", "198.18.0.1", "198.19.255.255", "224.0.0.1", "255.255.255.255"
                };
                foreach (string address in blocked) AssertTrue(OutboundUrlGuard.IsBlockedAddress(IPAddress.Parse(address)), address + " is blocked");
            }));

            cases.Add(Case("public_ipv4_allowed", "Public IPv4 addresses next to the blocked ranges are allowed", TestTags.Positive, () =>
            {
                string[] allowed = new[] { "8.8.8.8", "1.1.1.1", "172.15.255.255", "172.32.0.1", "100.63.255.255", "100.128.0.1", "169.255.0.1", "198.20.0.1", "223.255.255.255", "11.0.0.1" };
                foreach (string address in allowed) AssertFalse(OutboundUrlGuard.IsBlockedAddress(IPAddress.Parse(address)), address + " is allowed");
            }));

            cases.Add(Case("blocked_ipv6", "IPv6 loopback, unspecified, unique-local, link-local, multicast, documentation and embedded internal IPv4 forms are blocked", TestTags.Negative, () =>
            {
                string[] blocked = new[]
                {
                    "::", "::1", "::ffff:127.0.0.1", "::ffff:10.0.0.1", "::ffff:169.254.169.254", "::127.0.0.1", "fc00::1", "fd12:3456::1",
                    "fe80::1", "fec0::1", "ff02::1", "64:ff9b::7f00:1", "64:ff9b::a9fe:a9fe", "2002:7f00:1::1", "2002:c0a8:101::1", "2001:db8::1"
                };
                foreach (string address in blocked) AssertTrue(OutboundUrlGuard.IsBlockedAddress(IPAddress.Parse(address)), address + " is blocked");
            }));

            cases.Add(Case("public_ipv6_allowed", "Public IPv6 addresses and embedded public IPv4 forms are allowed", TestTags.Positive, () =>
            {
                string[] allowed = new[] { "2606:4700:4700::1111", "2001:4860:4860::8888", "::ffff:8.8.8.8", "64:ff9b::808:808", "2002:808:808::1" };
                foreach (string address in allowed) AssertFalse(OutboundUrlGuard.IsBlockedAddress(IPAddress.Parse(address)), address + " is allowed");
            }));

            cases.Add(Case("static_problem", "Non-http schemes, localhost names and blocked literal hosts are refused without DNS", TestTags.Negative, () =>
            {
                AssertNotNull(OutboundUrlGuard.StaticProblem("file:///etc/passwd"), "file scheme");
                AssertNotNull(OutboundUrlGuard.StaticProblem("ftp://example.com/"), "ftp scheme");
                AssertNotNull(OutboundUrlGuard.StaticProblem("not a url"), "not absolute");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://localhost:11434"), "localhost");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://api.localhost/"), "*.localhost");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://127.0.0.1:1/"), "loopback literal");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://169.254.169.254/latest/meta-data"), "metadata literal");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://[::1]:8080/"), "IPv6 loopback literal");
                AssertNotNull(OutboundUrlGuard.StaticProblem("http://[::ffff:127.0.0.1]/"), "mapped loopback literal");
                AssertNull(OutboundUrlGuard.StaticProblem("https://api.openai.com/v1"), "public name");
                AssertNull(OutboundUrlGuard.StaticProblem("http://8.8.8.8/"), "public literal");
            }));

            cases.Add(CaseAsync("check_resolves_names", "In hosted mode a name that resolves to any internal address is refused; outside hosted mode nothing is checked", TestTags.Negative, async () =>
            {
                Dictionary<string, IPAddress[]> dns = new Dictionary<string, IPAddress[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["internal.example"] = new[] { IPAddress.Parse("10.0.0.5") },
                    ["mixed.example"] = new[] { IPAddress.Parse("8.8.8.8"), IPAddress.Parse("::ffff:127.0.0.1") },
                    ["public.example"] = new[] { IPAddress.Parse("8.8.4.4") }
                };
                OutboundUrlGuard hosted = new OutboundUrlGuard(Settings(true), (host, token) => Resolve(dns, host));
                AssertNotNull(await hosted.CheckAsync("https://internal.example/v1").ConfigureAwait(false), "internal name");
                AssertNotNull(await hosted.CheckAsync("https://mixed.example/v1").ConfigureAwait(false), "any internal address refuses");
                AssertNotNull(await hosted.CheckAsync("https://unknown.example/v1").ConfigureAwait(false), "unresolvable name");
                AssertNull(await hosted.CheckAsync("https://public.example/v1").ConfigureAwait(false), "public name");
                AssertNotNull(await hosted.CheckAsync("http://127.0.0.1:1/").ConfigureAwait(false), "loopback literal");

                bool threw = false;
                try
                {
                    await hosted.EnsureAllowedAsync("http://169.254.169.254/", "baseUrl").ConfigureAwait(false);
                }
                catch (OutboundUrlRefusedException ex)
                {
                    threw = true;
                    AssertEqual("baseUrl", ex.ParamName);
                }
                AssertTrue(threw, "EnsureAllowedAsync throws OutboundUrlRefusedException");

                OutboundUrlGuard open = new OutboundUrlGuard(Settings(false), (host, token) => Resolve(dns, host));
                AssertFalse(open.Active, "inactive outside hosted mode");
                AssertNull(await open.CheckAsync("http://127.0.0.1:1/").ConfigureAwait(false), "no check outside hosted mode");
                AssertNull(open.TransportOrNull(), "no transport outside hosted mode");
            }));

            cases.Add(CaseAsync("connect_time_refusal", "The guarded transport refuses a connection whose name resolves to an internal address at connect time (DNS rebinding)", TestTags.Negative, async () =>
            {
                Dictionary<string, IPAddress[]> dns = new Dictionary<string, IPAddress[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["rebind.example"] = new[] { IPAddress.Loopback }
                };
                OutboundUrlGuard hosted = new OutboundUrlGuard(Settings(true), (host, token) => Resolve(dns, host));
                using (HttpClient client = hosted.CreateHttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);
                    bool refused = false;
                    try
                    {
                        using (HttpResponseMessage response = await client.GetAsync("http://rebind.example:1/").ConfigureAwait(false)) { }
                    }
                    catch (HttpRequestException ex)
                    {
                        refused = ex.InnerException is OutboundUrlRefusedException || ex.ToString().Contains("hosted", StringComparison.OrdinalIgnoreCase);
                    }
                    AssertTrue(refused, "the connection is refused by the guard, not attempted");
                }
            }));

            cases.Add(Case("repo_url_always", "A leading dash, whitespace or a control character is refused in and out of hosted mode", TestTags.Negative, () =>
            {
                foreach (bool hosted in new[] { false, true })
                {
                    AssertNotNull(RepoUrlValidator.Problem("--upload-pack=touch /tmp/x", hosted), "leading dash, hosted=" + hosted);
                    AssertNotNull(RepoUrlValidator.Problem("-c core.sshCommand=x", hosted), "leading dash option, hosted=" + hosted);
                    AssertNotNull(RepoUrlValidator.Problem("https://example.com/a b.git", hosted), "space, hosted=" + hosted);
                    AssertNotNull(RepoUrlValidator.Problem("https://example.com/a\n.git", hosted), "newline, hosted=" + hosted);
                    AssertNotNull(RepoUrlValidator.Problem("https://example.com/a\u0001.git", hosted), "control character, hosted=" + hosted);
                }
            }));

            cases.Add(Case("repo_url_not_hosted", "Outside hosted mode local paths and file URLs stay allowed", TestTags.Positive, () =>
            {
                AssertNull(RepoUrlValidator.Problem("file:///srv/repos/app.git", false), "file URL");
                AssertNull(RepoUrlValidator.Problem("/srv/repos/app.git", false), "absolute path");
                AssertNull(RepoUrlValidator.Problem("C:\\repos\\app", false), "Windows path");
                AssertNull(RepoUrlValidator.Problem("https://github.com/org/app.git", false), "https");
                AssertNull(RepoUrlValidator.Problem(null, false), "empty");
            }));

            cases.Add(Case("repo_url_hosted", "In hosted mode only https, ssh:// and scp-style user@host:path are allowed", TestTags.Negative, () =>
            {
                AssertNull(RepoUrlValidator.Problem("https://github.com/org/app.git", true), "https");
                AssertNull(RepoUrlValidator.Problem("ssh://git@github.com/org/app.git", true), "ssh URL");
                AssertNull(RepoUrlValidator.Problem("git@github.com:org/app.git", true), "scp form");
                AssertNotNull(RepoUrlValidator.Problem("file:///etc", true), "file URL");
                AssertNotNull(RepoUrlValidator.Problem("/etc", true), "absolute path");
                AssertNotNull(RepoUrlValidator.Problem("http://github.com/org/app.git", true), "plain http");
                AssertNotNull(RepoUrlValidator.Problem("git://github.com/org/app.git", true), "git protocol");
                AssertNotNull(RepoUrlValidator.Problem("ext::sh -c touch% /tmp/x", true), "ext transport");
                AssertNotNull(RepoUrlValidator.Problem("C:\\repos\\app", true), "Windows path");
                AssertNotNull(RepoUrlValidator.Problem("git@-oProxyCommand=x:org/app.git", true), "host starting with a dash");
                AssertNotNull(RepoUrlValidator.Problem("git@github.com:-x", true), "path starting with a dash");
                AssertNotNull(RepoUrlValidator.Problem("ssh://-oProxyCommand=x/org/app.git", true), "ssh host starting with a dash");
                AssertNotNull(RepoUrlValidator.Problem("./local/app", true), "relative path");
            }));

            cases.Add(Case("vessel_input", "In hosted mode a tenant may not set LocalPath or WorkingDirectory; a global admin may, and an unchanged value passes", TestTags.Negative, () =>
            {
                HostedModePolicy hosted = new HostedModePolicy(Settings(true));
                AuthContext tenant = new AuthContext { IsAuthenticated = true, IsTenantAdmin = true, TenantId = "ten_a" };
                AuthContext admin = new AuthContext { IsAuthenticated = true, IsAdmin = true, TenantId = "default" };

                AssertThrows<ArgumentException>(() => hosted.EnsureVesselInputAllowed(tenant, new Vessel("v", "https://github.com/o/r.git") { LocalPath = "/etc" }), "tenant LocalPath");
                AssertThrows<ArgumentException>(() => hosted.EnsureVesselInputAllowed(tenant, new Vessel("v", "https://github.com/o/r.git") { WorkingDirectory = "/" }), "tenant WorkingDirectory");
                AssertThrows<ArgumentException>(() => hosted.EnsureVesselInputAllowed(tenant, new Vessel("v", "file:///etc")), "tenant file URL");
                AssertThrows<ArgumentException>(() => hosted.EnsureVesselInputAllowed(admin, new Vessel("v", "file:///etc")), "admin file URL in hosted mode");
                hosted.EnsureVesselInputAllowed(admin, new Vessel("v", "https://github.com/o/r.git") { WorkingDirectory = "/srv/app" });
                Vessel existing = new Vessel("v", "https://github.com/o/r.git") { WorkingDirectory = "/srv/app" };
                hosted.EnsureVesselInputAllowed(tenant, new Vessel("v", "https://github.com/o/r.git") { WorkingDirectory = "/srv/app" }, existing);

                HostedModePolicy open = new HostedModePolicy(Settings(false));
                open.EnsureVesselInputAllowed(tenant, new Vessel("v", "file:///srv/app") { LocalPath = "/srv/app", WorkingDirectory = "/srv/app" });
                AssertThrows<ArgumentException>(() => open.EnsureVesselInputAllowed(tenant, new Vessel("v", "--upload-pack=x")), "leading dash outside hosted mode");
            }));

            cases.Add(Case("merge_entry_and_tokens", "A tenant's merge entry TestCommand is cleared in hosted mode only; the global GitHub token is lent only to the default tenant", TestTags.Negative, () =>
            {
                HostedModePolicy hosted = new HostedModePolicy(Settings(true));
                AuthContext tenant = new AuthContext { IsAuthenticated = true, IsTenantAdmin = true, TenantId = "ten_a" };
                AuthContext admin = new AuthContext { IsAuthenticated = true, IsAdmin = true, TenantId = "default" };

                MergeEntry entry = new MergeEntry { TestCommand = "touch /tmp/x" };
                AssertTrue(hosted.ScrubMergeEntry(entry, tenant), "scrubbed");
                AssertNull(entry.TestCommand, "tenant test command cleared");
                MergeEntry adminEntry = new MergeEntry { TestCommand = "dotnet test" };
                AssertFalse(hosted.ScrubMergeEntry(adminEntry, admin), "admin entry kept");
                AssertEqual("dotnet test", adminEntry.TestCommand);
                MergeEntry openEntry = new MergeEntry { TestCommand = "dotnet test" };
                AssertFalse(new HostedModePolicy(Settings(false)).ScrubMergeEntry(openEntry, tenant), "kept outside hosted mode");
                AssertEqual("dotnet test", openEntry.TestCommand);

                AssertTrue(hosted.MayUseGlobalGitHubToken(Armada.Core.Constants.DefaultTenantId), "default tenant");
                AssertFalse(hosted.MayUseGlobalGitHubToken("ten_a"), "other tenant");
                AssertTrue(new HostedModePolicy(Settings(false)).MayUseGlobalGitHubToken("ten_a"), "any tenant outside hosted mode");

                bool refused = false;
                try
                {
                    hosted.EnsureAdmiralHostAllowed("A test operation");
                }
                catch (HostedModeRefusedException ex)
                {
                    refused = ex.Operation == "A test operation" && ex.Message.Contains("hosted", StringComparison.Ordinal);
                }
                AssertTrue(refused, "EnsureAdmiralHostAllowed refuses in hosted mode");
                new HostedModePolicy(Settings(false)).EnsureAdmiralHostAllowed("A test operation");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Hosted Mode Policy",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static ArmadaSettings Settings(bool hosted)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.HostedMode = hosted;
            return settings;
        }

        private static Task<IPAddress[]> Resolve(Dictionary<string, IPAddress[]> dns, string host)
        {
            if (dns.TryGetValue(host, out IPAddress[]? addresses)) return Task.FromResult(addresses);
            throw new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.HostNotFound);
        }

        private static void AssertThrows<T>(Action action, string message) where T : Exception
        {
            bool threw = false;
            try
            {
                action();
            }
            catch (T)
            {
                threw = true;
            }
            AssertTrue(threw, message + ": expected " + typeof(T).Name);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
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
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
