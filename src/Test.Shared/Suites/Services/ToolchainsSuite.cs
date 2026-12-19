namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Untrusted;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-8.17: what each host has, how often it is asked, and which hosts a release cannot use. The hosts are stubs.
    /// </summary>
    public sealed class ToolchainsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Toolchains";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Toolchains of each host", new List<TestCaseDescriptor>
            {
                Case("versions", "The version is read from the first line, and a tool that is not there is missing", TestTags.Positive, VersionsAsync),
                Case("sweep", "A host is asked once while its answer is fresh, and keeps its answer when it goes away", TestTags.Negative, SweepAsync),
                Case("required", "The tools come from the release commands of the workflow profile", TestTags.Positive, RequiredAsync),
                Case("unfit", "A host that lacks a tool a release needs is left out and says why", TestTags.Negative, UnfitAsync)
            });
        }

        private static async Task VersionsAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            StubToolHost host = Host();
            await Service(fx, host).ProbeAsync(EmployeeFixture.TenantA);
            Dictionary<string, HostToolchain> tools = (await fx.Db.HostToolchains.ListByHostAsync(ToolchainService.AdmiralHostId)).ToDictionary(t => t.Tool);
            AssertEqual(ToolchainService.Tools.Count, tools.Count);
            AssertEqual("10.0.100 29.1.3 3.13.1", tools["dotnet"].Version + " " + tools["docker"].Version + " " + tools["python"].Version);
            AssertFalse(tools["npm"].Available);
            AssertNull(tools["npm"].Version);
            List<HostToolchain> read = await ToolchainService.ReadHostAsync(new Harbor { Id = "hbr_here", Name = "Here" }, Host(), false);
            AssertEqual(String.Join(",", ToolchainService.Tools), String.Join(",", read.Select(t => t.Tool)), "what the Harbor app shows");
            AssertEqual("10.0.100", read[0].Version);
        }

        private static async Task SweepAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            StubToolHost host = Host();
            ToolchainService service = Service(fx, host);
            AssertEqual(1, await service.SweepAsync());
            int runs = host.Runs;
            AssertEqual(0, await service.SweepAsync(), "still fresh");
            AssertEqual(runs, host.Runs);
            host.Gone = true;
            AssertEqual(0, await service.ProbeAsync(EmployeeFixture.TenantA));
            AssertTrue((await fx.Db.HostToolchains.ListByHostAsync(ToolchainService.AdmiralHostId)).Single(t => t.Tool == "dotnet").Available, "what was known stays");
        }

        private static async Task RequiredAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            ToolchainService service = Service(fx, Host());
            AssertEqual(0, (await service.RequiredAsync(fx.Vessel)).Count, "no profile, no needs");
            AssertEqual("npm,docker,docker-buildx,python,twine", String.Join(",", ToolchainService.ToolsOf(new[] { "npx vite build", "docker buildx build .", "python3 -m twine upload dist/*", null })));
            AssertEqual("dotnet", String.Join(",", await service.RequiredAsync(fx.Vessel, new[] { "dotnet pack -c Release" })));
        }

        private static async Task UnfitAsync(CancellationToken ct)
        {
            using PublishingFixture fx = await PublishingFixture.CreateAsync();
            Harbor harbor = await fx.Db.Harbors.CreateAsync(new Harbor { TenantId = EmployeeFixture.TenantA, Name = "Bare host", OsPlatform = "linux" });
            StubToolHost bare = new StubToolHost();
            ToolchainService service = new ToolchainService(fx.Db, fx.Settings, fx.Logging, new WorkflowProfileService(fx.Db, fx.Logging), null, Host(), id => bare);
            Dictionary<string, string> unfit = await service.UnfitHostsAsync(fx.Vessel, new[] { "dotnet pack" });
            AssertEqual(harbor.Id, unfit.Keys.Single());
            AssertContains("Bare host lacks dotnet", unfit[harbor.Id]);
            AssertEqual(0, (await service.UnfitHostsAsync(fx.Vessel, new[] { "make release" })).Count, "a command Armada does not know leaves no host out");
        }

        private static StubToolHost Host()
        {
            StubToolHost host = new StubToolHost();
            host.Answers["dotnet --version"] = "10.0.100\n";
            host.Answers["docker --version"] = "Docker version 29.1.3, build abc\n";
            host.Answers["python3 --version"] = "Python 3.13.1\n";
            return host;
        }

        private static ToolchainService Service(PublishingFixture fx, StubToolHost host)
        {
            return new ToolchainService(fx.Db, fx.Settings, fx.Logging, new WorkflowProfileService(fx.Db, fx.Logging), null, host);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag });
        }
    }
}
