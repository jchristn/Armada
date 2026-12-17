namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>REST employee routing configuration, validation, and partial-update regression descriptors.</summary>
    public sealed class EmployeePriorityApiSuite : IArmadaTestSuite
    {
        /// <summary>Build the REST round-trip descriptors.</summary>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor("E2E.EmployeePriorityApi", "Employee priority REST API", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor("E2E.EmployeePriorityApi", "routing_roundtrip", "REST ordered routing: create, preserve, reject, replace, clear", async token =>
                {
                    E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                    string name = "rest-priority-" + Guid.NewGuid().ToString("N");
                    using (StringContent content = JsonHelper.ToJsonContent(new
                    {
                        name, promptTemplateName = "employee.worker",
                        captainPriorities = new object[] { new { runtime = "Mux", endpoint = "test", model = "gpt-oss:120b", minimumTier = "Economy" }, new { runtime = "ApiEndpoint", endpoint = "mep_specific" } },
                        priorityAvailability = "FallThrough", priorityExhaustion = "Wait",
                        ladder = new object[] { new { model = "qwen3.8" }, new { model = "gpt-6.1" }, new { model = "claude-opus-5-5" } }
                    }))
                    using (HttpResponseMessage response = await fixture.AuthClient.PostAsync("/api/v1/employees", content, token).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.Created, response.StatusCode);
                        Employee employee = JsonHelper.Deserialize<Employee>(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                        AssertEqual(2, employee.CaptainPriorities.Count);
                        AssertEqual(AgentRuntimeEnum.Mux, employee.CaptainPriorities[0].Runtime);
                        AssertEqual("mep_specific", employee.CaptainPriorities[1].Endpoint);
                        AssertEqual(3, employee.Ladder.Count);
                        AssertEqual("gpt-6.1", employee.Ladder[1].Model);
                    }
                    await PutAsync(fixture.AuthClient, name, new { description = "unrelated edit" }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    Employee preserved = await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false);
                    AssertEqual(2, preserved.CaptainPriorities.Count);
                    AssertEqual("test", preserved.CaptainPriorities[0].Endpoint);
                    AssertEqual("mep_specific", preserved.CaptainPriorities[1].Endpoint);
                    AssertEqual(3, preserved.Ladder.Count, "an omitted ladder is kept");
                    await PutAsync(fixture.AuthClient, name, new { ladder = new object[] { new { } } }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    await PutAsync(fixture.AuthClient, name, new { ladder = new object[] { new { model = "gpt-6.1" } } }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    AssertEqual(1, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).Ladder.Count, "a ladder replaces the old one");
                    await PutAsync(fixture.AuthClient, name, new { ladder = Array.Empty<object>() }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    AssertEqual(0, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).Ladder.Count, "an empty ladder clears it");
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = new object[] { new { } } }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = new object[] { new { runtime = "Codex", endpoint = "test" } } }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    await PutAsync(fixture.AuthClient, name, new { priorityAvailability = 999 }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = new object[] { new { model = new string('m', 1025) } } }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    AssertEqual(2, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).CaptainPriorities.Count);
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = new object[] { new { runtime = "Gemini" } }, priorityAvailability = "WaitForFirstPriority" }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    Employee replaced = await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false);
                    AssertEqual(1, replaced.CaptainPriorities.Count);
                    AssertEqual(EmployeePriorityAvailabilityEnum.WaitForFirstPriority, replaced.PriorityAvailability);
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = Array.Empty<object>() }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    AssertEqual(0, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).CaptainPriorities.Count);
                    using (HttpResponseMessage deleted = await fixture.AuthClient.DeleteAsync(await EmployeeStore.PathOfAsync(fixture.AuthClient, name, token).ConfigureAwait(false), token).ConfigureAwait(false))
                        AssertTrue(deleted.IsSuccessStatusCode);
                }),
                new TestCaseDescriptor("E2E.EmployeePriorityApi", "login_matchers_and_strategy", "REST captain and login matchers and the employee selection strategy (1.6.0)", async token =>
                {
                    E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                    string name = "rest-login-priority-" + Guid.NewGuid().ToString("N");
                    // Matchers must name logins and captains that exist in the tenant (ML-5 reference check).
                    string loginA = await CreateLoginAsync(fixture.AuthClient, name + "-a", token).ConfigureAwait(false);
                    string loginB = await CreateLoginAsync(fixture.AuthClient, name + "-b", token).ConfigureAwait(false);
                    string strong = await CreateCaptainAsync(fixture.AuthClient, name + "-strong", token).ConfigureAwait(false);
                    using (StringContent content = JsonHelper.ToJsonContent(new
                    {
                        name, promptTemplateName = "employee.worker", selectionStrategy = "MostRemainingAllowance",
                        captainPriorities = new object[] { new { loginId = loginA }, new { loginId = loginB, runtime = "ClaudeCode" }, new { runtime = "ClaudeCode" } },
                        ladder = new object[] { new { captainId = strong } }
                    }))
                    using (HttpResponseMessage response = await fixture.AuthClient.PostAsync("/api/v1/employees", content, token).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                        Employee employee = JsonHelper.Deserialize<Employee>(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                        AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, employee.SelectionStrategy);
                        AssertEqual(loginA, employee.CaptainPriorities[0].LoginId);
                    }
                    Employee read = await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false);
                    AssertEqual(3, read.CaptainPriorities.Count);
                    AssertEqual(loginB, read.CaptainPriorities[1].LoginId);
                    AssertEqual(AgentRuntimeEnum.ClaudeCode, read.CaptainPriorities[1].Runtime);
                    AssertEqual(strong, read.Ladder[0].CaptainId);
                    await PutAsync(fixture.AuthClient, name, new { description = "unrelated edit" }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    AssertEqual(CaptainSelectionStrategyEnum.MostRemainingAllowance, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).SelectionStrategy, "an omitted strategy is kept");
                    await PutAsync(fixture.AuthClient, name, new { selectionStrategy = "MostUsedAllowance" }, HttpStatusCode.OK, token).ConfigureAwait(false);
                    AssertEqual(CaptainSelectionStrategyEnum.MostUsedAllowance, (await ReadAsync(fixture.AuthClient, name, token).ConfigureAwait(false)).SelectionStrategy);
                    await PutAsync(fixture.AuthClient, name, new { captainPriorities = new object[] { new { loginId = " " } } }, HttpStatusCode.BadRequest, token).ConfigureAwait(false);
                    using (HttpResponseMessage deleted = await fixture.AuthClient.DeleteAsync(await EmployeeStore.PathOfAsync(fixture.AuthClient, name, token).ConfigureAwait(false), token).ConfigureAwait(false))
                        AssertTrue(deleted.IsSuccessStatusCode);
                })
            });
        }

        private static async Task<string> CreateLoginAsync(HttpClient client, string name, CancellationToken token)
        {
            string directory = TestLoginPaths.For(name);
            using StringContent content = JsonHelper.ToJsonContent(new { Name = name, Runtime = "ClaudeCode", ConfigDirectory = directory });
            using HttpResponseMessage response = await client.PostAsync("/api/v1/runtime-logins", content, token).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Created, response.StatusCode, body);
            return JsonHelper.Deserialize<RuntimeLogin>(body).Id;
        }

        private static async Task<string> CreateCaptainAsync(HttpClient client, string name, CancellationToken token)
        {
            using StringContent content = JsonHelper.ToJsonContent(new { Name = name, Runtime = "ClaudeCode" });
            using HttpResponseMessage response = await client.PostAsync("/api/v1/captains", content, token).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertTrue(response.IsSuccessStatusCode, body);
            return JsonHelper.Deserialize<Captain>(body).Id;
        }

        private static async Task<Employee> ReadAsync(HttpClient client, string name, CancellationToken token)
        {
            using (HttpResponseMessage response = await client.GetAsync(await EmployeeStore.PathOfAsync(client, name, token).ConfigureAwait(false), token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, response.StatusCode);
                return JsonHelper.Deserialize<Employee>(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            }
        }

        private static async Task PutAsync(HttpClient client, string name, object body, HttpStatusCode expected, CancellationToken token)
        {
            using (StringContent content = JsonHelper.ToJsonContent(body))
            using (HttpResponseMessage response = await client.PutAsync(await EmployeeStore.PathOfAsync(client, name, token).ConfigureAwait(false), content, token).ConfigureAwait(false))
                AssertEqual(expected, response.StatusCode, await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
        }
    }
}
