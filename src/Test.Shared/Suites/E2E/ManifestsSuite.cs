namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Organization manifests, advice and the stage resolution preview over REST, the .NET client, the WebSocket and MCP
    /// (AG-3.12, AG-3.14, AG-3.15, AG-3.32).
    /// </summary>
    public sealed class ManifestsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Manifests";
        private const string Head = "apiVersion: armada.organization/v1\nkind: Organization\n";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("export_apply_revert", "An export previews as no change; an apply hires, changes and is recorded; a revert undoes it once", TestTags.Positive, ExportApplyRevertAsync),
                Case("refused_with_lines", "A broken manifest is refused with ManifestInvalid and its lines; the hand-written guide example previews clean (AG-3.32)", TestTags.Negative, RefusedAsync),
                Case("asking_too_much", "Authority is a request: a token may not grant it, a signed-in person grants it, and a revert revokes it", TestTags.Negative, AuthorityAsync),
                Case("advice_and_stage_preview", "Advice names the employees no captain may serve, and the stage preview names the nearest employee below the dispatcher", TestTags.Positive, AdviceAsync),
                Case("socket_and_mcp", "The commands and tools answer over the WebSocket and MCP", TestTags.Positive, SocketAndMcpAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Organization manifests, advice and stage resolution", cases);
        }

        private static async Task ExportApplyRevertAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            using HttpClient person = admin.CreateSessionClient(fx);

            ManifestExport export = (await client.Manifest.ExportAsync().ConfigureAwait(false))!;
            AssertContains("apiVersion: armada.organization/v1", export.Text);
            ManifestPlan same = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = export.Text }).ConfigureAwait(false))!;
            AssertTrue(same.Valid, String.Join(" | ", same.Errors.Select(e => e.Line + ": " + e.Message)));
            AssertEqual(0, same.Steps.Count, "the organization matches its own export: " + String.Join(" | ", same.Steps.Select(s => s.Kind + " " + s.EmployeeName)));

            string text = Head + "name: Platform\nemployees:\n"
                + "  - name: Platform Lead\n    duties: [Plan]\n"
                + "  - name: Platform Builder\n    manager: Platform Lead\n    duties: [Build]\n    instructions: |\n      Build it well.\n"
                + "    routing:\n      defaultCaptain: no-such-captain\n";
            ManifestApply apply = await PostAsync<ManifestApply>(person, "/api/v1/organization/manifest/apply", new ManifestApplyRequest { Manifest = text, Reason = "platform" }, HttpStatusCode.Created).ConfigureAwait(false);
            AssertStartsWith("mfa_", apply.Id);
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            AssertEqual("CreateTemplate,Create,Create", String.Join(",", apply.Steps.Select(s => s.Kind)));
            AssertEqual(ManifestChecklistKindEnum.Captain, apply.Checklist.First().Kind, "the checklist starts with the captain to add");
            AssertContains("then apply the manifest again", apply.Checklist.First().Text, "adding the captain alone does not route to it");
            Employee builder = (await client.Employees.GetByNameAsync("Platform Builder").ConfigureAwait(false))!;
            AssertEqual("custom.platform-builder", builder.PromptTemplateName);
            AssertEqual(apply.Id, (await client.Manifest.GetApplyAsync(apply.Id).ConfigureAwait(false))?.Id);
            AssertEqual(apply.Id, (await client.Manifest.EnumerateAppliesAsync().ConfigureAwait(false))!.Objects.First().Id, "newest first");

            ManifestPlan change = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = text.Replace("duties: [Build]", "duties: [Build, Test]", StringComparison.Ordinal) }).ConfigureAwait(false))!;
            AssertEqual("Change", String.Join(",", change.Steps.Select(s => s.Kind)), "only the change is planned");
            AssertEqual("duties", change.Steps.Single().Changes.Single().Field);

            await ExpectAsync(403, "PersonOnly", () => client.Manifest.RevertAsync(apply.Id)).ConfigureAwait(false);
            ManifestApply reverted = await PostAsync<ManifestApply>(person, "/api/v1/organization/manifest/applies/" + apply.Id + "/revert", new ManifestRevertRequest { Reason = "not yet" }, HttpStatusCode.OK).ConfigureAwait(false);
            AssertEqual(ManifestApplyStatusEnum.Reverted, reverted.Status, String.Join(" | ", reverted.Steps.Select(s => s.Kind + " " + s.Outcome + " " + s.Message)));
            AssertEqual(EmployeeStatusEnum.Retired, (await client.Employees.GetAsync(builder.Id).ConfigureAwait(false))?.Status);
            using HttpResponseMessage twice = await person.PostAsync("/api/v1/organization/manifest/applies/" + apply.Id + "/revert", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Conflict, twice.StatusCode, "reverted once");

            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa-b").ConfigureAwait(false);
            using ArmadaClient other = Client(fx, stranger);
            await ExpectAsync(404, null, () => other.Manifest.GetApplyAsync(apply.Id)).ConfigureAwait(false);
            AssertFalse((await other.Manifest.ExportAsync().ConfigureAwait(false))!.Text.Contains("Platform Builder", StringComparison.Ordinal), "another tenant exports its own organization");
        }

        private static async Task RefusedAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa-bad").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            string broken = Head + "employees:\n  - name: A\n    dutys: [Build]\n  - name: B\n    manager: Nobody Here\n";
            ArmadaApiException refusal = await ExpectAsync(400, "ManifestInvalid", () => client.Manifest.ApplyAsync(new ManifestApplyRequest { Manifest = broken })).ConfigureAwait(false);
            AssertContains("line 5", refusal.Message, "the line of the unknown field");
            AssertContains("Did you mean duties?", refusal.Message);
            ManifestPlan plan = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = broken }).ConfigureAwait(false))!;
            AssertFalse(plan.Valid, "the preview says it does not validate");
            AssertEqual(5, plan.Errors.Single().Line);
            ManifestPlan unknownManager = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = broken.Replace("dutys", "duties", StringComparison.Ordinal) }).ConfigureAwait(false))!;
            AssertEqual(7, unknownManager.Errors.Single().Line, "a manager the organization does not have: " + String.Join(" | ", unknownManager.Errors.Select(e => e.Message)));
            AssertEqual(0L, (await client.Manifest.EnumerateAppliesAsync().ConfigureAwait(false))!.TotalRecords, "nothing was recorded");

            string guide = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", "ORG_MANIFESTS.md")).Replace("\r\n", "\n");
            string example = Regex.Match(guide, "```yaml\n(.*?)```", RegexOptions.Singleline).Groups[1].Value;
            ManifestPlan written = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = example }).ConfigureAwait(false))!;
            AssertTrue(written.Valid, String.Join(" | ", written.Errors.Select(e => e.Line + ": " + e.Message)));
            AssertTrue(written.Steps.Count(s => s.Kind == ManifestStepKindEnum.Create) == 2, "the guide's example hires its two employees");
        }

        private static async Task AuthorityAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa-auth").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            using HttpClient person = admin.CreateSessionClient(fx);
            string text = Head + "employees:\n  - name: Dispatcher\n    duties: [Plan]\n    authority:\n      - kind: Retire\n        reason: Tidies up.\n";

            ManifestApply asked = (await client.Manifest.ApplyAsync(new ManifestApplyRequest { Manifest = text }).ConfigureAwait(false))!;
            ManifestChecklistItem item = asked.Checklist.Single(c => c.Kind == ManifestChecklistKindEnum.Authority);
            AssertContains("armada authority grant \"Dispatcher\" Retire", item.Command ?? "", "without GrantAuthority the ask goes on the checklist");
            Employee dispatcher = (await client.Employees.GetByNameAsync("Dispatcher").ConfigureAwait(false))!;
            AssertEqual(0L, (await client.Authority.EnumerateAsync(dispatcher.Id).ConfigureAwait(false))!.TotalRecords, "and nothing is granted");

            await ExpectAsync(403, "PersonOnly", () => client.Manifest.ApplyAsync(new ManifestApplyRequest { Manifest = text, GrantAuthority = true })).ConfigureAwait(false);
            ManifestPlan preview = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = text, GrantAuthority = true }).ConfigureAwait(false))!;
            AssertTrue(preview.WidensAuthority, "the preview says the apply would grant");
            ManifestApply granted = await PostAsync<ManifestApply>(person, "/api/v1/organization/manifest/apply", new ManifestApplyRequest { Manifest = text, GrantAuthority = true }, HttpStatusCode.Created).ConfigureAwait(false);
            ManifestStep grant = granted.Steps.Single();
            AssertEqual(ManifestStepKindEnum.GrantAuthority, grant.Kind);
            AssertEqual(ManifestStepOutcomeEnum.Applied, grant.Outcome, grant.Message ?? "");
            AssertEqual(1L, (await client.Authority.EnumerateAsync(dispatcher.Id).ConfigureAwait(false))!.TotalRecords, "a signed-in person granted it");
            ManifestPlan held = (await client.Manifest.PreviewAsync(new ManifestApplyRequest { Manifest = text, GrantAuthority = true }).ConfigureAwait(false))!;
            AssertEqual(0, held.Steps.Count, "an authority held is not granted twice");

            await PostAsync<ManifestApply>(person, "/api/v1/organization/manifest/applies/" + granted.Id + "/revert", new ManifestRevertRequest(), HttpStatusCode.OK).ConfigureAwait(false);
            EnumerationResult<AuthorityItem> after = (await client.Authority.EnumerateAsync(dispatcher.Id).ConfigureAwait(false))!;
            AssertTrue(after.Objects.All(i => i.RevokedUtc != null), "the revert revoked it");
        }

        private static async Task AdviceAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa-adv").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, admin);
            string text = Head + "employees:\n"
                + "  - name: Area Lead\n    duties: [Plan]\n"
                + "  - name: Team Lead\n    manager: Area Lead\n    duties: [Plan]\n"
                + "  - name: Area Tester\n    manager: Team Lead\n    duties: [Test]\n";
            await client.Manifest.ApplyAsync(new ManifestApplyRequest { Manifest = text }).ConfigureAwait(false);
            EnumerationResult<OrganizationAdvice> advice = (await client.Organization.GetAdviceAsync(new OrganizationAdviceQuery { Kind = OrganizationAdviceKindEnum.NoCaptain }).ConfigureAwait(false))!;
            AssertTrue(advice.Objects.Any(a => a.EmployeeName == "Area Tester"), "no captain in this tenant may test: " + String.Join(", ", advice.Objects.Select(a => a.EmployeeName)));
            AssertTrue(advice.Objects.All(a => a.Kind == OrganizationAdviceKindEnum.NoCaptain), "the kind filter");
            AssertEqual(advice.TotalRecords, (await client.Organization.EnumerateAdviceAsync(new OrganizationAdviceQuery { Kind = OrganizationAdviceKindEnum.NoCaptain }).ConfigureAwait(false))!.TotalRecords, "both forms agree");

            Pipeline pipeline = (await client.Pipelines.CreateAsync(new Pipeline("mfa-adv-pipeline") { Stages = new List<PipelineStage> { new PipelineStage(1, "Tester") { Duty = DutyEnum.Test } } }).ConfigureAwait(false))!;
            StageResolutionPreview nearest = (await client.Pipelines.PreviewResolutionAsync(pipeline.Name, new StageResolutionPreviewRequest { DispatchingEmployee = "Area Lead" }).ConfigureAwait(false))!;
            StageResolutionLine line = nearest.Stages.Single();
            AssertEqual(StageEmployeeSourceEnum.Subtree, line.Source, line.Explanation);
            AssertEqual("Area Tester", line.EmployeeName);
            AssertContains("2 levels below Area Lead", line.Explanation);
            StageResolutionPreview nobody = (await client.Pipelines.PreviewResolutionAsync(pipeline.Name).ConfigureAwait(false))!;
            AssertTrue(nobody.Stages.Single().EmployeeName != "Area Tester", "without a dispatcher the organization is not searched: " + nobody.Stages.Single().Explanation);
            await ExpectAsync(404, null, () => client.Pipelines.PreviewResolutionAsync("no-such-pipeline")).ConfigureAwait(false);
        }

        private static async Task SocketAndMcpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "mfa-ws").ConfigureAwait(false);
            using ArmadaSocket socket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            string text = Head + "employees:\n  - name: Socket Builder\n    duties: [Build]\n";
            ManifestExport export = (await socket.CommandAsync<ManifestExport>("export_manifest").ConfigureAwait(false))!;
            AssertContains("apiVersion", export.Text);
            ManifestPlan plan = (await socket.CommandAsync<ManifestPlan>("preview_manifest", new ArmadaSocketCommand { Data = new ManifestApplyRequest { Manifest = text } }).ConfigureAwait(false))!;
            AssertEqual("Create", String.Join(",", plan.Steps.Select(s => s.Kind)));
            ManifestApply apply = (await socket.CommandAsync<ManifestApply>("apply_manifest", new ArmadaSocketCommand { Data = new ManifestApplyRequest { Manifest = text } }).ConfigureAwait(false))!;
            AssertEqual(apply.Id, (await socket.CommandAsync<ManifestApply>("get_manifest_apply", new ArmadaSocketCommand(apply.Id)).ConfigureAwait(false))?.Id);
            AssertEqual(1L, (await socket.CommandAsync<EnumerationResult<ManifestApply>>("list_manifest_applies").ConfigureAwait(false))!.TotalRecords);
            AssertNotNull(await socket.CommandAsync<EnumerationResult<OrganizationAdvice>>("get_organization_advice").ConfigureAwait(false), "advice");

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            AssertContains("Socket Builder", await CallAsync(mcp, "export_manifest", new { }).ConfigureAwait(false));
            AssertContains("apiVersion is missing", await CallAsync(mcp, "preview_manifest", new { manifest = "kind: Organization\n" }).ConfigureAwait(false));
            AssertContains("line 4", await CallAsync(mcp, "apply_manifest", new { manifest = Head + "employees:\n  - nam: x\n" }).ConfigureAwait(false));
            AssertContains("PersonOnly", await CallAsync(mcp, "revert_manifest", new { applyId = apply.Id }).ConfigureAwait(false), "a token reverts nothing");
            AssertContains("Socket Builder", await CallAsync(mcp, "get_organization_advice", new { kind = "NoCaptain" }).ConfigureAwait(false), "no captain may build in this tenant");
        }

        private static async Task<T> PostAsync<T>(HttpClient client, string path, object body, HttpStatusCode expected)
        {
            using HttpResponseMessage response = await client.PostAsync(path, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertEqual(expected, response.StatusCode, path + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<T>(response).ConfigureAwait(false);
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx, string token)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => token));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static async Task<ArmadaApiException> ExpectAsync(int status, string? code, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                if (code != null) AssertEqual(code, ex.Code);
                return ex;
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
