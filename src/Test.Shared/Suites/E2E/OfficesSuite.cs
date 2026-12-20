namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Executives, their members and shared conversations over REST, the typed client and MCP (AG-2.12, AG-2.33, AG-2.35).
    /// </summary>
    public sealed class OfficesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Offices";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("owner_and_members", "A signed-in admin names an owner and a member, who then reads a shared conversation and nothing private", TestTags.Positive, OwnerAndMembersAsync),
                Case("a_token_changes_no_office", "A token names no owner and adds no member, and another tenant is told nothing", TestTags.Negative, TokenAsync),
                Case("plain_employee_is_no_executive", "An employee without an office is not found as an executive", TestTags.Negative, PlainEmployeeAsync),
                Case("mcp_enumerates", "enumerate lists executives, shared conversations, messages and proposals, and says what a conversation list needs", TestTags.Positive, McpAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Executives and offices", cases);
        }

        private static async Task OwnerAndMembersAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-admin").ConfigureAwait(false);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-owner", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-member", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient own = Client(fx, owner);
            using ArmadaClient mem = Client(fx, member);
            using HttpClient session = admin.CreateSessionClient(fx);
            using HttpClient ownerSession = owner.CreateSessionClient(fx);
            Employee executive = (await boss.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Single();
            AssertTrue(executive.HasOffice && executive.IsBuiltIn, "the built-in executive");
            AssertNull(executive.OwnerUserId, "has no owner");
            string path = "/api/v1/executives/" + executive.Id;

            AssertEqual(HttpStatusCode.OK, await PutAsync(session, path, new { OwnerUserId = owner.UserId }).ConfigureAwait(false), "the admin names the owner");
            AssertEqual(owner.UserId, (await own.Executives.GetAsync(executive.Id).ConfigureAwait(false))?.OwnerUserId);
            await ExpectAsync(404, () => mem.Executives.GetAsync(executive.Id)).ConfigureAwait(false);
            // The list agrees with the read: a person who may not talk to it does not find it among the executives.
            AssertFalse((await mem.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Any(e => e.Id == executive.Id), "not listed for one outside its office");
            AssertTrue((await own.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Any(e => e.Id == executive.Id), "listed for its owner");
            AssertEqual(HttpStatusCode.OK, await PutAsync(ownerSession, path + "/members/" + member.UserId, new { CanApprove = true }).ConfigureAwait(false), "the owner adds a member");
            AssertTrue((await mem.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Any(e => e.Id == executive.Id), "listed once a member");
            OfficeMember row = (await mem.Executives.EnumerateMembersAsync(executive.Id).ConfigureAwait(false))!.Objects.Single();
            AssertEqual(member.UserId, row.UserId);
            AssertTrue(row.CanApprove, "who may approve");

            Conversation open = (await own.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Open", EmployeeId = executive.Id, Shared = true }).ConfigureAwait(false))!;
            Conversation secret = (await own.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Secret", EmployeeId = executive.Id }).ConfigureAwait(false))!;
            EnumerationResult<Conversation> seen = (await mem.Conversations.EnumerateAsync(new ConversationEnumerateQuery { SharedWithMe = true, EmployeeId = executive.Id }).ConfigureAwait(false))!;
            AssertEqual(open.Id, seen.Objects.Single().Id, "only the shared one");
            AssertEqual(open.Id, (await mem.Conversations.GetAsync(open.Id).ConfigureAwait(false))!.Conversation.Id);
            await ExpectAsync(404, () => mem.Conversations.GetAsync(secret.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => mem.Conversations.UpdateAsync(open.Id, new ConversationUpdateRequest { Title = "Taken" })).ConfigureAwait(false);

            using HttpResponseMessage removed = await ownerSession.DeleteAsync(path + "/members/" + member.UserId).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NoContent, removed.StatusCode);
            await ExpectAsync(404, () => mem.Conversations.GetAsync(open.Id)).ConfigureAwait(false);
        }

        private static async Task TokenAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-token").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-other").ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            using HttpClient otherSession = stranger.CreateSessionClient(fx);
            Employee executive = (await boss.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Single();
            AssertEqual("Chief", (await boss.Executives.UpdateAsync(executive.Id, new EmployeeUpdateRequest { Title = "Chief" }).ConfigureAwait(false))?.Title, "a token changes its title");

            // An administrator's own token is not the person, whatever it may do elsewhere.
            await admin.UseHarnessTokenAsync(fx).ConfigureAwait(false);
            using ArmadaClient harness = Client(fx, admin);
            await ExpectAsync(403, () => harness.Executives.UpdateAsync(executive.Id, new EmployeeUpdateRequest { OwnerUserId = admin.UserId })).ConfigureAwait(false);
            await ExpectAsync(403, () => harness.Executives.SetMemberAsync(executive.Id, admin.UserId, true)).ConfigureAwait(false);
            await ExpectAsync(403, () => harness.Executives.RemoveMemberAsync(executive.Id, admin.UserId)).ConfigureAwait(false);

            await ExpectAsync(404, () => other.Executives.GetAsync(executive.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Executives.EnumerateMembersAsync(executive.Id)).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, await PutAsync(otherSession, "/api/v1/executives/" + executive.Id + "/members/" + stranger.UserId, new { CanApprove = true }).ConfigureAwait(false), "another tenant's admin");
            AssertFalse((await other.Executives.EnumerateAsync().ConfigureAwait(false))!.Objects.Any(e => e.Id == executive.Id), "not listed");
        }

        private static async Task PlainEmployeeAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-plain").ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            Employee employee = (await boss.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Clerk" }).ConfigureAwait(false))!;
            await ExpectAsync(404, () => boss.Executives.GetAsync(employee.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => boss.Executives.UpdateAsync(employee.Id, new EmployeeUpdateRequest { Title = "x" })).ConfigureAwait(false);
            await ExpectAsync(404, () => boss.Executives.RetireAsync(employee.Id)).ConfigureAwait(false);
            // AG-3.13: anyone may talk with any employee they can see, office or not; the conversation has no office.
            Conversation talk = (await boss.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = employee.Id }).ConfigureAwait(false))!;
            AssertEqual(employee.Id, talk.EmployeeId, "a conversation with the employee");
            AssertEqual(EmployeeStatusEnum.Active, (await boss.Employees.GetAsync(employee.Id).ConfigureAwait(false))?.Status, "nothing changed");
        }

        private static async Task McpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "off-mcp").ConfigureAwait(false);
            using McpToolClient mcp = admin.CreateMcpClient(fx);
            await mcp.InitializeAsync().ConfigureAwait(false);
            EnumerationResult<Employee> executives = JsonHelper.Deserialize<EnumerationResult<Employee>>(await mcp.CallToolAsync("enumerate", "{\"entityType\":\"executives\"}").ConfigureAwait(false));
            Employee executive = executives.Objects.Single();
            Conversation made = JsonHelper.Deserialize<Conversation>(await mcp.CallToolAsync("create_conversation", "{\"title\":\"Over MCP\",\"shared\":true,\"employeeId\":\"" + executive.Id + "\"}").ConfigureAwait(false));
            AssertTrue(made.Shared, "shared");
            foreach (string query in new[] { "{\"entityType\":\"conversations\",\"employeeId\":\"" + executive.Id + "\"}", "{\"entityType\":\"conversations\",\"search\":\"over\"}" })
                AssertContains(made.Id, await mcp.CallToolAsync("enumerate", query).ConfigureAwait(false));
            AssertFalse((await mcp.CallToolAsync("enumerate", "{\"entityType\":\"conversations\",\"sharedWithMe\":true}").ConfigureAwait(false)).Contains(made.Id, StringComparison.Ordinal), "one's own is not shared with one");
            foreach (string entity in new[] { "conversation_messages", "proposals", "conversation_tool_calls" })
                AssertContains("conversationId", await mcp.CallToolAsync("enumerate", "{\"entityType\":\"" + entity + "\"}").ConfigureAwait(false));
            AssertContains("\"TotalRecords\":0", (await mcp.CallToolAsync("enumerate", "{\"entityType\":\"proposals\",\"conversationId\":\"" + made.Id + "\"}").ConfigureAwait(false)).Replace(" ", String.Empty, StringComparison.Ordinal));
            AssertContains("InvalidArgument", await mcp.CallToolAsync("enumerate", "{\"entityType\":\"conversation_tool_calls\",\"conversationId\":\"" + made.Id + "\"}").ConfigureAwait(false));
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task<HttpStatusCode> PutAsync(HttpClient client, string path, object body)
        {
            using HttpResponseMessage response = await client.PutAsync(path, new StringContent(JsonHelper.Serialize(body), Encoding.UTF8, "application/json")).ConfigureAwait(false);
            return response.StatusCode;
        }

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
