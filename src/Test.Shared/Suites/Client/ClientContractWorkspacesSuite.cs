namespace Test.Shared.Suites.Client
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for artifacts and scratch workspaces (AG-6.7 to AG-6.9).
    /// </summary>
    public sealed class ClientContractWorkspacesSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ContractWorkspaces";

        /// <summary>
        /// Build the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "artifacts", "A file is uploaded, listed, attached, downloaded and deleted; a credential in it is refused by rule", ArtifactsAsync),
                ClientContract.Case(Suite, this, "scratch_workspaces", "A scratch workspace is listed, browsed, edited, searched and cleaned", ScratchAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: workspaces and artifacts", cases: cases);
        }

        private static async Task ArtifactsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            byte[] content = new byte[] { 0x89, 0x50, 0x00, 0xFF, 0x0D, 0x0A, 0x2D, 0x2D };
            Artifact stored = (await c.Artifacts.UploadAsync("chart " + ClientContract.Suffix() + ".png", content, new ArtifactPutRequest { RetentionDays = 3 }))!;
            AssertStartsWith(Constants.ArtifactIdPrefix, stored.Id, "id prefix");
            AssertEqual("image/png", stored.MediaType, "from the name");
            AssertEqual((long)content.Length, stored.SizeBytes);
            AssertNotNull(stored.ExpiresUtc, "retention");
            AssertTrue((await c.Artifacts.ListAsync())!.Objects.Any(a => a.Id == stored.Id), "listed");
            AssertTrue((await c.Artifacts.EnumerateAsync(new EnumerationQuery { MaxResults = 100 }))!.Objects.Any(a => a.Id == stored.Id), "enumerated");
            AssertTrue(content.SequenceEqual(await c.Artifacts.DownloadAsync(stored.Id)), "the same bytes");

            Mission mission = await fx.Server.Database.Missions.CreateAsync(new Mission("Contract", "Contract") { TenantId = stored.TenantId, UserId = stored.UserId, WorkspaceKind = WorkspaceKindEnum.Scratch, Status = MissionStatusEnum.Complete });
            await c.Artifacts.AttachAsync(stored.Id, ArtifactAttachmentKindEnum.Mission, mission.Id);
            AssertEqual(mission.Id, (await c.Artifacts.GetAsync(stored.Id))!.Attachments.Single().TargetId, "attached");
            AssertEqual(stored.Id, (await c.Artifacts.ListAsync(mission.Id))!.Objects.Single().Id, "found by its mission");
            AssertEqual(0, (await c.Artifacts.EnumerateAsync(new EnumerationQuery { LineageId = "lin_none" }))!.Objects.Count, "no other lineage's");
            AssertEqual(0, (await c.Artifacts.EnumerateAsync(new EnumerationQuery { ConversationId = "ath_none" }))!.Objects.Count, "no other conversation's");

            string secret = "ghp_" + new string('a', 18) + new string('B', 18);
            ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => c.Artifacts.UploadAsync("log.txt", Encoding.UTF8.GetBytes("token " + secret)), "a credential", 400, 400);
            AssertEqual("SecretInContent", refused.Code);
            AssertFalse(refused.Message.Contains(secret), "the value is not repeated");

            await c.Artifacts.DeleteAsync(stored.Id);
            await ClientContract.ExpectErrorAsync(() => c.Artifacts.GetAsync(stored.Id), "deleted", 404, 404);
        }

        private static async Task ScratchAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ScratchWorkspace made = new ScratchWorkspace { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Status = ScratchWorkspaceStatusEnum.Ready };
            made.Path = Path.Combine(fx.Settings.DataDirectory, "scratch", made.Id);
            Directory.CreateDirectory(made.Path);
            await fx.Server.Database.ScratchWorkspaces.CreateAsync(made);
            AssertTrue((await c.ScratchWorkspaces.ListAsync())!.Objects.Any(w => w.Id == made.Id), "listed");
            AssertTrue((await c.ScratchWorkspaces.EnumerateAsync(new EnumerationQuery { MaxResults = 100 }))!.Objects.Any(w => w.Id == made.Id), "enumerated");
            await c.ScratchWorkspaces.SaveFileAsync(made.Id, new WorkspaceSaveRequest { Path = "notes.txt", Content = "check the totals" });
            AssertEqual("check the totals", (await c.ScratchWorkspaces.GetFileAsync(made.Id, "notes.txt"))!.Content);
            AssertTrue((await c.ScratchWorkspaces.GetTreeAsync(made.Id))!.Entries.Any(e => e.Name == "notes.txt"), "in the tree");
            AssertTrue((await c.ScratchWorkspaces.ListDirectoryAsync(made.Id)).Any(e => e.Name == "notes.txt"), "in the whole list");
            AssertEqual(1, (await c.ScratchWorkspaces.SearchAsync(made.Id, "totals"))!.Matches.Count, "found");
            await c.ScratchWorkspaces.CleanAsync(made.Id);
            AssertEqual(ScratchWorkspaceStatusEnum.Cleaned, (await c.ScratchWorkspaces.GetAsync(made.Id))!.Status);
            AssertFalse(Directory.Exists(made.Path), "the directory is gone");
        }
    }
}
