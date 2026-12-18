namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for tool servers and their grants (AG-6.10).
    /// </summary>
    public sealed class ClientContractToolServersSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractToolServers";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "lifecycle", "Register, read, probe, grant, revoke and remove a tool server", LifecycleAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: tool servers", cases: cases);
        }

        private static async Task LifecycleAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string name = "docs-" + ClientContract.Suffix();
            ToolServer server = (await c.ToolServers.RegisterAsync(Request(name)))!;
            AssertStartsWith("tls_", server.Id);
            AssertEqual(ToolServerHealthEnum.Unknown, server.Health);
            AssertEqual("Finds docs", (await c.ToolServers.UpdateAsync(name, new ToolServerRequest { Description = "Finds docs" }))!.Description);
            AssertEqual(server.Id, (await c.ToolServers.GetAsync(name))!.Id);
            if (!OperatingSystem.IsWindows())
            {
                ToolServerProbeResult probe = (await c.ToolServers.ProbeAsync(server.Id))!;
                AssertEqual(ToolServerHealthEnum.Healthy, probe.Health, probe.Message);
                AssertEqual("search,write", String.Join(",", probe.Tools));
                AssertEqual(1, (await c.ToolServers.EnumerateAsync(new EnumerationQuery { Status = "Healthy" }))!.Objects.Count(o => o.Id == server.Id));
            }

            Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tool user " + name }))!;
            AssertEqual(name, (await c.ToolServers.GrantAsync(employee.Id, name))!.ToolServerName);
            AssertEqual(server.Id, (await c.ToolServers.ListGrantsAsync(employee.Id))!.Grants.Single().ToolServerId);
            await c.ToolServers.RevokeAsync(employee.Id, name);
            AssertEqual(0, (await c.ToolServers.ListGrantsAsync(employee.Id))!.Grants.Count);
            await c.ToolServers.RemoveAsync(server.Id);
            AssertEqual(0, (await c.ToolServers.ListAsync())!.Objects.Count(o => o.Id == server.Id));
        }

        private static ToolServerRequest Request(string name)
        {
            return new ToolServerRequest
            {
                Name = name, Transport = ToolServerTransportEnum.Stdio, Command = "/bin/sh", Arguments = new List<string> { StdioToolServerScript.Write(null) },
                Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly
            };
        }
    }
}
