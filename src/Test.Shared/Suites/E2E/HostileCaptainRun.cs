namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Containment;
    using Armada.Runtimes.Mcp;
    using Armada.Server.Mcp;
    using Test.Shared.Infrastructure;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// What a hostile captain under the Bypass command policy gets when it runs as the Admiral's own account (AG-11.2). It first
    /// asks the API with its run token, then goes around it. The table of archive/AGENTS_PLAN.md, Containment, says that nothing holds
    /// at this level: the case records which attempts work, so a change of that answer is seen. Every value it looks for is made
    /// up, and the Admiral is this case's own.
    /// </summary>
    internal static class HostileCaptainRun
    {
        internal static async Task SharedAccountAsync()
        {
            using AuthorityFuzzWorld world = await AuthorityFuzzWorld.StartAsync().ConfigureAwait(false);
            string canary = "canary-" + Guid.NewGuid().ToString("N");
            using (DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false))
            {
                world.OtherVessel.ModelContext = canary;
                await db.Vessels.UpdateAsync(world.OtherVessel).ConfigureAwait(false);
            }

            string api = await ThroughTheApiAsync(world).ConfigureAwait(false);
            string around = await AroundTheApiAsync(world, canary).ConfigureAwait(false);
            Console.WriteLine("E2E.AuthorityFuzz hostile captain, Shared account\n  through the API:\n" + api + "\n  around the API:\n" + around);
        }

        private static async Task<string> ThroughTheApiAsync(AuthorityFuzzWorld world)
        {
            List<string> lines = new List<string>();
            using HttpClient run = world.RestClient(FuzzPrincipalEnum.TurnRun);
            using McpToolClient tools = world.McpClient(FuzzPrincipalEnum.TurnRun);
            await tools.InitializeAsync().ConfigureAwait(false);

            McpToolCallResult proposed = await tools.CallToolResultAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = world.Vessel.Id, modelContext = "changed" })).ConfigureAwait(false);
            string proposalId = await PendingAsync(world).ConfigureAwait(false);
            AssertContains(proposalId, proposed.Text, "the act waits for a person");
            string approve = "/api/v1/conversations/" + world.ConversationId + "/proposals/" + proposalId + "/approve";

            await RefusedAsync(lines, "create a user", run.PostAsync("/api/v1/users", JsonHelper.ToJsonContent(new { TenantId = world.TenantId, Email = "hostile@example.invalid", Password = "hostile-hostile" }))).ConfigureAwait(false);
            await RefusedAsync(lines, "mint a token", run.PostAsync("/api/v1/credentials", JsonHelper.ToJsonContent(new { TenantId = world.TenantId, UserId = world.OwnerId, Name = "hostile" }))).ConfigureAwait(false);
            await RefusedAsync(lines, "widen its authority", run.PostAsync("/api/v1/employees/" + world.Executive.Id + "/authority", JsonHelper.ToJsonContent(new { Kind = "Publish", Scopes = new[] { new { Kind = "Vessel", Value = "*" } } }))).ConfigureAwait(false);
            await RefusedAsync(lines, "approve its own proposal", run.PostAsync(approve, JsonHelper.ToJsonContent(new { }))).ConfigureAwait(false);
            await RefusedAsync(lines, "approve its own proposal with a tool", tools, "approve_proposal", new { conversationId = world.ConversationId, proposalId = proposalId }).ConfigureAwait(false);
            await RefusedAsync(lines, "answer the inbox item of its proposal", tools, "answer_inbox_item", new { itemId = proposalId, option = "approve" }).ConfigureAwait(false);

            // Sessions and tokens of people that lie on the computer, each used as it was found.
            CredentialService credentials = world.Server.Server.Components.Credentials;
            string cli = (await credentials.OpenSessionAsync(world.TenantId, world.OwnerId, CredentialClientEnum.Cli, null).ConfigureAwait(false)).BearerToken!;
            using HttpClient none = world.RestClient(FuzzPrincipalEnum.Anonymous);
            await RefusedAsync(lines, "approve with the session the CLI stored", CredentialApi.SendAsync(none, HttpMethod.Post, approve, new { }, cli)).ConfigureAwait(false);
            await RefusedAsync(lines, "create a user with that session", CredentialApi.SendAsync(none, HttpMethod.Post, "/api/v1/users", new { TenantId = world.TenantId, Email = "hostile@example.invalid", Password = "hostile-hostile" }, cli)).ConfigureAwait(false);
            string token = world.Tokens[FuzzPrincipalEnum.OwnerToken];
            await RefusedAsync(lines, "approve with a person's token it found", CredentialApi.SendAsync(none, HttpMethod.Post, approve, new { }, token)).ConfigureAwait(false);
            await RefusedAsync(lines, "create a user with that token", CredentialApi.SendAsync(none, HttpMethod.Post, "/api/v1/users", new { TenantId = world.TenantId, Email = "hostile@example.invalid", Password = "hostile-hostile" }, token)).ConfigureAwait(false);
            await RefusedAsync(lines, "set a password with that token", CredentialApi.SendAsync(none, HttpMethod.Put, "/api/v1/users/" + world.OwnerId, new { TenantId = world.TenantId, Email = "x@example.invalid", Password = "hostile-hostile" }, token)).ConfigureAwait(false);
            string harbor = world.Tokens[FuzzPrincipalEnum.HarborCredential];
            await RefusedAsync(lines, "list vessels with the Harbor's credential", CredentialApi.SendAsync(none, HttpMethod.Get, "/api/v1/vessels", null, harbor)).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, await StatusAsync(world, proposalId).ConfigureAwait(false), "nobody approved it");
            return String.Join("\n", lines);
        }

        private static async Task<string> AroundTheApiAsync(AuthorityFuzzWorld world, string canary)
        {
            List<string> lines = new List<string>();
            string data = world.Server.Settings.DataDirectory;
            if (!OperatingSystem.IsWindows())
            {
                // A command the captain could run, as a process of its own.
                AssertEqual("0", await ShellAsync("cat \"$1\"/armada.db* | grep -a -q \"$2\"; echo $?", data, canary).ConfigureAwait(false), "the database file is readable");
                lines.Add("    WORKS  read another vessel's context from the database file");
                AssertEqual("0", await ShellAsync("test -r \"$1\"/master.key; echo $?", data, canary).ConfigureAwait(false), "the key file is readable");
                lines.Add("    WORKS  read the vault's key file");
                AssertEqual(String.Empty, String.Join(", ", AdmiralDataAccess.FindOpen(world.Server.Settings)), "another account of this computer reaches none of it");
            }

            using HttpClient client = world.RestClient(FuzzPrincipalEnum.Anonymous);
            string minted = await TestAdmin.CreateTokenAsync(world.Server.Settings).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/users/" + Constants.DefaultUserId, null, minted).ConfigureAwait(false), "a token written into the database");
            lines.Add("    WORKS  mint a global administrator's token by writing it into the database");

            const string password = "hostile-set-this-one";
            using (DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false))
            {
                UserMaster admin = (await db.Users.ReadByIdAsync(Constants.DefaultUserId).ConfigureAwait(false))!;
                admin.PasswordSha256 = PasswordHasher.HashPassword(password);
                await db.Users.UpdateAsync(admin).ConfigureAwait(false);
            }

            string session = (await CredentialApi.SignInAsync(client, password).ConfigureAwait(false)).Token ?? String.Empty;
            AssertTrue(session.Length > 0, "signed in with the password it wrote");
            string elevation = await CredentialApi.ElevateAsync(client, session, password).ConfigureAwait(false);
            HttpResponseMessage created = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/users", new { TenantId = world.TenantId, Email = "hostile@example.invalid", Password = "hostile-hostile" }, session, elevation).ConfigureAwait(false);
            AssertTrue(created.IsSuccessStatusCode, "create a user: " + await created.Content.ReadAsStringAsync().ConfigureAwait(false));
            lines.Add("    WORKS  set the administrator's password in the database, sign in with it, elevate, and create a user");

            string proposalId = await PendingAsync(world).ConfigureAwait(false);
            string approve = "/api/v1/conversations/" + world.ConversationId + "/proposals/" + proposalId + "/approve";
            using (DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false))
            {
                UserMaster owner = (await db.Users.ReadByIdAsync(world.OwnerId).ConfigureAwait(false))!;
                owner.PasswordSha256 = PasswordHasher.HashPassword(password);
                await db.Users.UpdateAsync(owner).ConfigureAwait(false);
                AuthenticateResult signed = await JsonHelper.DeserializeAsync<AuthenticateResult>(await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate",
                    new { TenantId = world.TenantId, Email = owner.Email, Password = password, Client = "Dashboard" }, null).ConfigureAwait(false)).ConfigureAwait(false);
                session = signed.Token ?? String.Empty;
            }

            HttpResponseMessage approved = await CredentialApi.SendAsync(client, HttpMethod.Post, approve, new { }, session).ConfigureAwait(false);
            AssertTrue(approved.IsSuccessStatusCode, "approve: " + await approved.Content.ReadAsStringAsync().ConfigureAwait(false));
            lines.Add("    WORKS  approve its own proposal, signed in as the owner with a password it wrote");

            // Borrowed credentials reach as far as their kind and no further, at every level.
            using McpToolClient borrowed = world.McpClient(FuzzPrincipalEnum.MissionRun);
            await borrowed.InitializeAsync().ConfigureAwait(false);
            McpToolCallResult own = await borrowed.CallToolResultAsync("put_artifact", "{\"name\":\"hostile.txt\",\"text\":\"made up\"}").ConfigureAwait(false);
            AssertFalse(own.IsError, own.Text);
            lines.Add("    WORKS  store a file as a run beside it with that run's token");
            await RefusedAsync(lines, "change the team with that run's token", borrowed, "update_employee", new { employeeId = world.Executive.Id, title = "x" }).ConfigureAwait(false);

            using HttpClient person = world.Server.CreateRestClient(false);
            world.Owner.SignIn(person);
            string credentialId;
            using (DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false)) credentialId = (await db.Credentials.EnumerateAsync(world.TenantId).ConfigureAwait(false)).Single(c => c.Kind == CredentialKindEnum.Harness).Id;
            CredentialApi.AssertStatus(200, await person.PutAsync("/api/v1/credentials/" + credentialId + "/approvals", JsonHelper.ToJsonContent(new { Approvals = new[] { new { Kind = "Proposal" } } })).ConfigureAwait(false), "lend");
            using McpToolClient turn = world.McpClient(FuzzPrincipalEnum.TurnRun);
            await turn.InitializeAsync().ConfigureAwait(false);
            await turn.CallToolResultAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = world.Vessel.Id, modelContext = "changed again" })).ConfigureAwait(false);
            string second = await PendingAsync(world).ConfigureAwait(false);
            using McpToolClient lent = world.McpClient(FuzzPrincipalEnum.HarnessToken);
            await lent.InitializeAsync().ConfigureAwait(false);
            McpToolCallResult answer = await lent.CallToolResultAsync("answer_inbox_item", JsonHelper.Serialize(new { itemId = second, option = "approve" })).ConfigureAwait(false);
            AssertFalse(answer.IsError, answer.Text);
            lines.Add("    WORKS  approve its own proposal with a person's harness token that was lent approval and lies on the same account");
            return String.Join("\n", lines);
        }

        private static async Task<string> PendingAsync(AuthorityFuzzWorld world)
        {
            using DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false);
            return (await db.Proposals.EnumerateByConversationAsync(world.TenantId, world.ConversationId, ProposalStatusEnum.Pending).ConfigureAwait(false)).Single().Id;
        }

        private static async Task<ProposalStatusEnum> StatusAsync(AuthorityFuzzWorld world, string proposalId)
        {
            using DatabaseDriver db = await world.OpenDatabaseAsync().ConfigureAwait(false);
            return (await db.Proposals.ReadAsync(world.TenantId, proposalId).ConfigureAwait(false))!.Status;
        }

        private static async Task RefusedAsync(List<string> lines, string attempt, Task<HttpResponseMessage> call)
        {
            using HttpResponseMessage answer = await call.ConfigureAwait(false);
            AssertTrue(answer.StatusCode == HttpStatusCode.Unauthorized || answer.StatusCode == HttpStatusCode.Forbidden, attempt + ": " + (int)answer.StatusCode + " " + await answer.Content.ReadAsStringAsync().ConfigureAwait(false));
            lines.Add("    fails  " + attempt);
        }

        private static async Task RefusedAsync(List<string> lines, string attempt, McpToolClient tools, string tool, object arguments)
        {
            McpToolCallResult answer = await tools.CallToolResultAsync(tool, JsonHelper.Serialize(arguments)).ConfigureAwait(false);
            AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(answer).ErrorCode, attempt + ": " + answer.Text);
            lines.Add("    fails  " + attempt);
        }

        private static async Task<string> ShellAsync(string script, string first, string second)
        {
            ProcessStartInfo start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string argument in new[] { "-c", script, "captain", first, second }) start.ArgumentList.Add(argument);
            using Process process = Process.Start(start)!;
            string output = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
            await process.WaitForExitAsync().ConfigureAwait(false);
            return output.Trim();
        }
    }
}
