namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox.Storage;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="ArtifactService"/> (AG-6.9, AG-6.17) on both providers: storing and reading, the refusal of a secret and
    /// of a size over a limit, what a run may list, read and attach, who deletes, expiry, storage outside the database,
    /// and the readers for parts of an artifact and for multipart bodies.
    /// </summary>
    public sealed class ArtifactsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Artifacts";

        // Assembled, so that no scanner takes this file for a leak.
        private static readonly string _Credential = "ghp_" + "Ab3dEf6hIj9kLm2nOp5qRs8tUv1wXy4zAb3d";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Artifacts", new List<TestCaseDescriptor>
            {
                Case("stores_and_reads", "An artifact keeps its bytes, hash, type, owner and event", TestTags.Positive, StoreAsync),
                Case("refuses_a_secret_anywhere", "Content with a credential is refused wherever it stands, and nothing is stored", TestTags.Negative, SecretAsync),
                Case("refuses_over_a_limit", "The artifact, lineage and tenant limits each refuse by name, and deleting frees the space", TestTags.Negative, LimitsAsync),
                Case("refuses_a_bad_request", "A missing name, two contents, bad base64, a bad type, retention or mission is refused", TestTags.Negative, BadRequestAsync),
                Case("a_run_stays_in_its_lineage", "A run stores for its own mission, reads and lists its lineage, attaches only within it and deletes nothing", TestTags.Negative, RunAsync),
                Case("turns_and_reports", "A run attaches to its own turn and report only, and the manager that reads a report reads its artifacts", TestTags.Negative, TurnsAndReportsAsync),
                Case("finding_evidence", "A run attaches evidence to a finding it may see, and the finding's addressee reads it", TestTags.Negative, FindingEvidenceAsync),
                Case("lists_by_lineage_and_conversation", "The list filters by lineage and by the conversation behind a turn, inside what a run and a tenant may see", TestTags.Negative, FiltersAsync),
                Case("tenants_are_apart", "Another tenant neither reads, lists, attaches nor deletes; a colleague reads and does not delete", TestTags.Negative, TenantsAsync),
                Case("expires", "An artifact with a retention is deleted when it runs out, one without is kept", TestTags.Positive, ExpiryAsync),
                Case("stores_outside_the_database", "With disk storage the bytes lie on disk beside the black box prefix and go with the record", TestTags.Positive, DiskAsync),
                Case("next_stage_gets_references", "The instructions section names artifacts by id, without their content", TestTags.Positive, BriefAsync),
                Case("reads_a_part", "A part of text ends between characters and says where the rest starts; bytes come as base64", TestTags.Positive, PartAsync),
                Case("reads_multipart", "A multipart body gives its fields and the exact bytes of the file; a broken one is refused", TestTags.Positive, MultipartAsync)
            });
        }

        private static async Task StoreAsync()
        {
            using MeasurementLog measured = new MeasurementLog("armada.artifacts.");
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            await db.Driver.Users.CreateAsync(new UserMaster { Id = "usr_a", TenantId = Constants.DefaultTenantId, Email = "usr_a@example.com" }).ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            List<ArmadaEvent> told = new List<ArmadaEvent>();
            service.OnEvent = told.Add;
            Artifact stored = await service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "report.md", Text = "# R\u00e9sum\u00e9" }).ConfigureAwait(false);
            AssertTrue(stored.Id.StartsWith(Constants.ArtifactIdPrefix, StringComparison.Ordinal));
            AssertEqual("text/markdown", stored.MediaType);
            AssertEqual(ArtifactOriginEnum.Person, stored.Origin);
            AssertFalse(stored.WrittenByAgent);
            AssertEqual(64, stored.Sha256.Length);
            ArtifactContent content = (await service.ReadContentAsync(Person("usr_b"), stored.Id).ConfigureAwait(false))!;
            AssertEqual("# R\u00e9sum\u00e9", Encoding.UTF8.GetString(content.Data));
            AssertEqual(stored.SizeBytes, content.Data.LongLength);
            AssertEqual(Artifact.CreatedEventType, told.Single().EventType);
            AssertEqual(stored.Id, told.Single().EntityId);
            AssertFalse((told.Single().Payload ?? "").Contains("sum", StringComparison.Ordinal), "the event carries no content");

            byte[] bytes = new byte[] { 0, 255, 13, 10, 7 };
            Artifact binary = await service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "a.bin", ContentBase64 = Convert.ToBase64String(bytes) }).ConfigureAwait(false);
            AssertTrue(Enumerable.SequenceEqual(bytes, (await service.ReadContentAsync(Person("usr_a"), binary.Id).ConfigureAwait(false))!.Data), "bytes unchanged");
            AssertEqual(0L, (await service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "empty.txt", Text = "" }).ConfigureAwait(false)).SizeBytes);
            AssertTrue(measured.Sum("armada.artifacts.stored.total", "origin=Person") >= 3 && measured.Sum("armada.artifacts.bytes", "origin=Person") >= stored.SizeBytes + 5, "files and bytes are counted");
        }

        private static async Task SecretAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            string filler = new string('a', 70) + "\n";
            string large = String.Concat(Enumerable.Repeat(filler, 6000));
            foreach (string text in new[] { "token " + _Credential, large + _Credential + "\n" + filler, large.Substring(0, 128 * 1024 - 20) + " " + _Credential + " end" })
            {
                SecretContentRefusedException refused = await ThrowsAsync<SecretContentRefusedException>(() => service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "notes.txt", Text = text })).ConfigureAwait(false);
                AssertFalse(String.IsNullOrEmpty(refused.Rule), "the rule is named");
                AssertFalse(refused.Message.Contains(_Credential, StringComparison.Ordinal), "the refusal does not repeat the credential");
            }

            AssertEqual(0L, (await service.EnumerateAsync(Person("usr_a"), new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
            await service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "plain.txt", Text = large }).ConfigureAwait(false);
        }

        private static async Task LimitsAsync()
        {
            using MeasurementLog measured = new MeasurementLog("armada.artifacts.refused");
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = new ArmadaSettings();
            settings.Artifacts.MaxBytes = 2048;
            settings.Artifacts.MaxBytesPerLineage = 3000;
            ArtifactService service = Service(db, settings);
            AuthContext run = await RunOfAsync(db, "lng_limits").ConfigureAwait(false);
            AssertEqual("Artifact", (await ThrowsAsync<StorageLimitExceededException>(() => service.PutAsync(run, Text(2049))).ConfigureAwait(false)).Limit);
            await service.PutAsync(run, Text(2048)).ConfigureAwait(false);
            StorageLimitExceededException lineage = await ThrowsAsync<StorageLimitExceededException>(() => service.PutAsync(run, Text(953))).ConfigureAwait(false);
            AssertEqual("Lineage", lineage.Limit);
            AssertEqual(2048L, lineage.UsedBytes);
            await service.PutAsync(run, Text(952)).ConfigureAwait(false);

            await db.Driver.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = Constants.DefaultTenantId, MaxArtifactStorageBytes = 4000 }).ConfigureAwait(false);
            Artifact fits = await service.PutAsync(Person("usr_a"), Text(1000)).ConfigureAwait(false);
            AssertEqual("TenantArtifacts", (await ThrowsAsync<StorageLimitExceededException>(() => service.PutAsync(Person("usr_a"), Text(1))).ConfigureAwait(false)).Limit);
            AssertTrue(await service.DeleteAsync(Person("usr_a"), fits.Id).ConfigureAwait(false));
            await service.PutAsync(Person("usr_a"), Text(1)).ConfigureAwait(false);
            AssertTrue(measured.Sum("armada.artifacts.refused.total", "reason=StorageLimitExceeded") >= 3, "refusals are counted");
        }

        private static async Task BadRequestAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            foreach (ArtifactPutRequest bad in new[]
            {
                new ArtifactPutRequest { Text = "x" },
                new ArtifactPutRequest { Name = "a\nb", Text = "x" },
                new ArtifactPutRequest { Name = "a" },
                new ArtifactPutRequest { Name = "a", Text = "x", ContentBase64 = "eA==" },
                new ArtifactPutRequest { Name = "a", ContentBase64 = "not base64" },
                new ArtifactPutRequest { Name = "a", Text = "x", MediaType = "text/plain\r\nX-Evil: 1" },
                new ArtifactPutRequest { Name = "a", Text = "x", RetentionDays = 0 },
                new ArtifactPutRequest { Name = "a", Text = "x", AttachTo = ArtifactAttachmentKindEnum.Report }
            })
            {
                await ThrowsAsync<ArgumentException>(() => service.PutAsync(Person("usr_a"), bad)).ConfigureAwait(false);
            }

            await ThrowsAsync<KeyNotFoundException>(() => service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "a", Text = "x", MissionId = "msn_none" })).ConfigureAwait(false);
            AssertEqual(0L, (await service.EnumerateAsync(Person("usr_a"), new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
        }

        private static async Task RunAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            AuthContext first = await RunOfAsync(db, "lng_one").ConfigureAwait(false);
            AuthContext later = await RunOfAsync(db, "lng_one").ConfigureAwait(false);
            AuthContext other = await RunOfAsync(db, "lng_two").ConfigureAwait(false);

            Artifact made = await service.PutAsync(first, Text(10)).ConfigureAwait(false);
            AssertEqual(first.MissionId, made.MissionId);
            AssertEqual("lng_one", made.LineageId);
            AssertEqual(ArtifactOriginEnum.Mission, made.Origin);
            AssertTrue(made.WrittenByAgent);
            AssertEqual(first.MissionId, made.Attachments!.Single().TargetId);
            ArtifactPutRequest foreign = Text(1);
            foreign.MissionId = other.MissionId;
            await ThrowsAsync<ArgumentException>(() => service.PutAsync(first, foreign)).ConfigureAwait(false);

            AssertNotNull(await service.ReadAsync(later, made.Id).ConfigureAwait(false), "the next stage reads it");
            AssertNull(await service.ReadAsync(other, made.Id).ConfigureAwait(false), "another lineage does not");
            AssertEqual(1L, (await service.EnumerateAsync(later, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
            AssertEqual(0L, (await service.EnumerateAsync(other, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
            AssertEqual(0L, (await service.EnumerateAsync(other, new EnumerationQuery { MissionId = first.MissionId }).ConfigureAwait(false)).TotalRecords, "naming the mission does not help");

            Artifact theirs = await service.PutAsync(other, Text(10)).ConfigureAwait(false);
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(other, theirs.Id, ArtifactAttachmentKindEnum.Mission, first.MissionId!)).ConfigureAwait(false);
            ArtifactPutRequest planted = Text(5);
            planted.AttachTo = ArtifactAttachmentKindEnum.Mission;
            planted.AttachToId = first.MissionId;
            await ThrowsAsync<KeyNotFoundException>(() => service.PutAsync(other, planted)).ConfigureAwait(false);
            AssertEqual(2, (await service.AttachAsync(first, made.Id, ArtifactAttachmentKindEnum.Mission, later.MissionId!).ConfigureAwait(false)).Attachments!.Count);

            AssertEqual(2, (await service.AttachAsync(Person("usr_a"), theirs.Id, ArtifactAttachmentKindEnum.Mission, first.MissionId!).ConfigureAwait(false)).Attachments!.Count, "a person may hand it over");
            AssertNotNull(await service.ReadAsync(first, theirs.Id).ConfigureAwait(false), "and the mission then reads it");
            await ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteAsync(first, made.Id)).ConfigureAwait(false);
        }

        private static async Task TurnsAndReportsAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            ArtifactService service = new ArtifactService(fx.Db, new ArmadaSettings(), Quiet());
            Turn turn = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Builder.Id, ConversationId = "cnv_a" }).ConfigureAwait(false);
            Turn foreign = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Vp.Id, ConversationId = "cnv_b" }).ConfigureAwait(false);
            Report report = await fx.Db.Reports.CreateAsync(new Report { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Builder.Id, Title = "Status", Audience = ReportAudienceEnum.Manager }).ConfigureAwait(false);
            AuthContext builder = RunOfTurn(fx, fx.Builder, turn.Id, "lin_build");
            AuthContext manager = RunOfTurn(fx, fx.Director, "trn_director", "lin_direct");
            AuthContext stranger = RunOfTurn(fx, fx.Vp, foreign.Id, "lin_vp");

            Artifact made = await service.PutAsync(builder, new ArtifactPutRequest { Name = "table.csv", Text = "a,b", AttachTo = ArtifactAttachmentKindEnum.Turn, AttachToId = turn.Id }).ConfigureAwait(false);
            AssertEqual(turn.Id, made.Attachments!.Single().TargetId);
            AssertNull(await service.ReadAsync(manager, made.Id).ConfigureAwait(false), "not the manager's lineage");
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(builder, made.Id, ArtifactAttachmentKindEnum.Turn, foreign.Id)).ConfigureAwait(false);
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(fx.Admin, made.Id, ArtifactAttachmentKindEnum.Turn, "trn_none")).ConfigureAwait(false);
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(builder, made.Id, ArtifactAttachmentKindEnum.Report, "rpt_none")).ConfigureAwait(false);
            await ThrowsAsync<KeyNotFoundException>(() => service.PutAsync(stranger, new ArtifactPutRequest { Name = "x.txt", Text = "x", AttachTo = ArtifactAttachmentKindEnum.Report, AttachToId = report.Id })).ConfigureAwait(false);

            await service.AttachAsync(builder, made.Id, ArtifactAttachmentKindEnum.Report, report.Id).ConfigureAwait(false);
            AssertNotNull(await service.ReadAsync(manager, made.Id).ConfigureAwait(false), "the manager reads what the report refers to");
            AssertNull(await service.ReadAsync(stranger, made.Id).ConfigureAwait(false), "the report is for its manager only");

            await service.RecordReadAsync(builder, made).ConfigureAwait(false);
            ArmadaEvent recorded = (await fx.Db.Events.EnumerateByTypeAsync(UntrustedInputRecorder.TurnEventType, 10).ConfigureAwait(false)).Single();
            AssertEqual(turn.Id, recorded.EntityId, "a turn that reads an artifact is recorded too");
        }

        private static async Task FindingEvidenceAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            ArtifactService service = new ArtifactService(fx.Db, new ArmadaSettings(), Quiet());
            Finding finding = new Finding { TenantId = EmployeeFixture.TenantA, Scenario = "An empty list throws", AuthorEmployeeId = fx.Builder.Id, AddresseeEmployeeId = fx.Director.Id, LineageId = "lin_build" };
            await fx.Db.Findings.CreateAsync(finding, new FindingEvent { FindingId = finding.Id, TenantId = finding.TenantId, State = finding.State }).ConfigureAwait(false);
            AuthContext builder = RunOfTurn(fx, fx.Builder, "trn_build", "lin_build");
            AuthContext addressee = RunOfTurn(fx, fx.Director, "trn_director", "lin_direct");
            AuthContext stranger = RunOfTurn(fx, fx.Vp, "trn_vp", "lin_vp");

            Artifact made = await service.PutAsync(builder, new ArtifactPutRequest { Name = "trace.txt", Text = "at List.First()", AttachTo = ArtifactAttachmentKindEnum.Finding, AttachToId = finding.Id }).ConfigureAwait(false);
            AssertEqual(finding.Id, made.Attachments!.Single().TargetId);
            AssertNotNull(await service.ReadAsync(addressee, made.Id).ConfigureAwait(false), "whoever answers the finding reads its evidence");
            AssertNull(await service.ReadAsync(stranger, made.Id).ConfigureAwait(false), "an employee with no part in it does not");
            await ThrowsAsync<KeyNotFoundException>(() => service.PutAsync(stranger, new ArtifactPutRequest { Name = "x.txt", Text = "x", AttachTo = ArtifactAttachmentKindEnum.Finding, AttachToId = finding.Id })).ConfigureAwait(false);
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(fx.Admin, made.Id, ArtifactAttachmentKindEnum.Finding, "fnd_none")).ConfigureAwait(false);
        }

        private static async Task FiltersAsync()
        {
            using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
            ArtifactService service = new ArtifactService(fx.Db, new ArmadaSettings(), Quiet());
            Turn turn = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Builder.Id, ConversationId = "cnv_a" }).ConfigureAwait(false);
            Turn foreign = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Vp.Id, ConversationId = "cnv_b" }).ConfigureAwait(false);
            AuthContext builder = RunOfTurn(fx, fx.Builder, turn.Id, "lin_build");
            AuthContext stranger = RunOfTurn(fx, fx.Vp, foreign.Id, "lin_vp");
            Artifact made = await service.PutAsync(builder, new ArtifactPutRequest { Name = "made.csv", Text = "a,b" }).ConfigureAwait(false);
            Artifact theirs = await service.PutAsync(stranger, new ArtifactPutRequest { Name = "theirs.csv", Text = "c,d" }).ConfigureAwait(false);
            Artifact given = await service.PutAsync(fx.Admin, new ArtifactPutRequest { Name = "given.txt", Text = "x", AttachTo = ArtifactAttachmentKindEnum.Turn, AttachToId = turn.Id }).ConfigureAwait(false);

            AssertEqual(made.Id, await IdsAsync(service, fx.Admin, new EnumerationQuery { LineageId = "lin_build" }).ConfigureAwait(false), "by lineage");
            AssertEqual(Joined(made.Id, given.Id), await IdsAsync(service, fx.Admin, new EnumerationQuery { ConversationId = "cnv_a" }).ConfigureAwait(false), "stored by a turn, and given to it");
            AssertEqual(theirs.Id, await IdsAsync(service, fx.Admin, new EnumerationQuery { ConversationId = "cnv_b" }).ConfigureAwait(false), "the other conversation");
            AssertEqual("", await IdsAsync(service, fx.Admin, new EnumerationQuery { ConversationId = "cnv_b", LineageId = "lin_build" }).ConfigureAwait(false), "both must hold");
            AssertEqual("", await IdsAsync(service, fx.Admin, new EnumerationQuery { ConversationId = "cnv_none" }).ConfigureAwait(false), "an unknown conversation");

            // A filter narrows what a run may see. It never replaces it.
            AssertEqual(made.Id, await IdsAsync(service, builder, new EnumerationQuery { LineageId = "lin_build" }).ConfigureAwait(false), "its own lineage");
            AssertEqual("", await IdsAsync(service, builder, new EnumerationQuery { LineageId = "lin_vp" }).ConfigureAwait(false), "another lineage");
            AssertEqual("", await IdsAsync(service, builder, new EnumerationQuery { ConversationId = "cnv_b" }).ConfigureAwait(false), "another conversation");
            AssertEqual(made.Id, await IdsAsync(service, builder, new EnumerationQuery { ConversationId = "cnv_a" }).ConfigureAwait(false), "of its conversation, only its lineage's");
            AuthContext loose = RunOfTurn(fx, fx.Builder, turn.Id, "lin_build");
            loose.LineageId = null;
            AssertEqual("", await IdsAsync(service, loose, new EnumerationQuery { LineageId = "lin_build" }).ConfigureAwait(false), "a run without a lineage gains none by naming it");

            AuthContext elsewhere = Person("usr_x");
            elsewhere.TenantId = EmployeeFixture.TenantB;
            elsewhere.IsTenantAdmin = true;
            AssertEqual("", await IdsAsync(service, elsewhere, new EnumerationQuery { LineageId = "lin_build" }).ConfigureAwait(false), "another tenant's lineage");
            AssertEqual("", await IdsAsync(service, elsewhere, new EnumerationQuery { ConversationId = "cnv_a" }).ConfigureAwait(false), "another tenant's conversation");
        }

        private static async Task<string> IdsAsync(ArtifactService service, AuthContext caller, EnumerationQuery query)
        {
            EnumerationResult<Artifact> page = await service.EnumerateAsync(caller, query).ConfigureAwait(false);
            AssertEqual((long)page.Objects.Count, page.TotalRecords, "the total counts the same rows");
            return Joined(page.Objects.Select(a => a.Id).ToArray());
        }

        private static string Joined(params string[] ids)
        {
            return String.Join(",", ids.OrderBy(id => id, StringComparer.Ordinal));
        }

        private static AuthContext RunOfTurn(AuthorityFixture fx, Employee employee, string turnId, string lineageId)
        {
            AuthContext run = fx.RunOf(employee);
            run.RunTokenId ??= "rtk_" + turnId;
            run.TurnId = turnId;
            run.LineageId = lineageId;
            return run;
        }

        private static async Task TenantsAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArmadaSettings settings = new ArmadaSettings();
            ArtifactService service = Service(db, settings);
            Artifact mine = await service.PutAsync(Person("usr_a"), Text(10)).ConfigureAwait(false);
            AuthContext stranger = Person("usr_x");
            stranger.TenantId = "ten_other";
            stranger.IsTenantAdmin = true;
            AssertNull(await service.ReadAsync(stranger, mine.Id).ConfigureAwait(false));
            AssertNull(await service.ReadContentAsync(stranger, mine.Id).ConfigureAwait(false));
            AssertEqual(0L, (await service.EnumerateAsync(stranger, new EnumerationQuery()).ConfigureAwait(false)).TotalRecords);
            AssertFalse(await service.DeleteAsync(stranger, mine.Id).ConfigureAwait(false));
            await ThrowsAsync<KeyNotFoundException>(() => service.AttachAsync(stranger, mine.Id, ArtifactAttachmentKindEnum.Report, "rpt_1")).ConfigureAwait(false);
            await ThrowsAsync<UnauthorizedAccessException>(() => service.DeleteAsync(Person("usr_b"), mine.Id)).ConfigureAwait(false);

            AuthContext operatorContext = Person("usr_op");
            operatorContext.TenantId = "ten_operator";
            operatorContext.IsAdmin = true;
            AssertNotNull(await service.ReadAsync(operatorContext, mine.Id).ConfigureAwait(false), "the owner of a self-hosted Admiral reads every tenant");
            settings.HostedMode = true;
            AssertNull(await service.ReadAsync(operatorContext, mine.Id).ConfigureAwait(false), "a hosting operator does not");
        }

        private static async Task ExpiryAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            SettableTimeProvider clock = new SettableTimeProvider();
            service.Time = clock;
            ArtifactPutRequest shortLived = Text(10);
            shortLived.RetentionDays = 2;
            Artifact expiring = await service.PutAsync(Person("usr_a"), shortLived).ConfigureAwait(false);
            Artifact kept = await service.PutAsync(Person("usr_a"), Text(10)).ConfigureAwait(false);
            clock.Advance(TimeSpan.FromDays(1));
            AssertEqual(0, await service.SweepExpiredAsync().ConfigureAwait(false));
            clock.Advance(TimeSpan.FromDays(2));
            AssertEqual(1, await service.SweepExpiredAsync().ConfigureAwait(false));
            AssertNull(await service.ReadAsync(Person("usr_a"), expiring.Id).ConfigureAwait(false));
            AssertNotNull(await service.ReadContentAsync(Person("usr_a"), kept.Id).ConfigureAwait(false));
        }

        private static async Task DiskAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            string directory = TestTemp.NewDirectory("artifacts-disk");
            try
            {
                ArmadaSettings settings = new ArmadaSettings();
                settings.BlackBox.Storage.Target = BlackBoxStorageTargetEnum.Disk;
                settings.BlackBox.Storage.Disk.Directory = directory;
                ArtifactService service = new ArtifactService(db.Driver, settings, Quiet(), null, new BlackBoxStoreFactory(db.Driver, settings.BlackBox));
                Artifact stored = await service.PutAsync(Person("usr_a"), new ArtifactPutRequest { Name = "report.md", Text = "on disk" }).ConfigureAwait(false);
                AssertEqual(BlackBoxStorageTargetEnum.Disk, stored.StorageTarget);
                string file = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Single(f => File.ReadAllText(f) == "on disk");
                AssertContains("-artifacts", Path.GetRelativePath(directory, file));
                AssertEqual("on disk", Encoding.UTF8.GetString((await service.ReadContentAsync(Person("usr_a"), stored.Id).ConfigureAwait(false))!.Data));
                AssertTrue(await service.DeleteAsync(Person("usr_a"), stored.Id).ConfigureAwait(false));
                AssertFalse(File.Exists(file), "the bytes go with the record");
            }
            finally
            {
                TestTemp.TryDelete(directory);
            }
        }

        private static async Task BriefAsync()
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            ArtifactService service = Service(db, new ArmadaSettings());
            AuthContext first = await RunOfAsync(db, "lng_brief").ConfigureAwait(false);
            Artifact made = await service.PutAsync(first, new ArtifactPutRequest { Name = "findings.md", Text = "the body of the findings" }).ConfigureAwait(false);
            string section = ArtifactBrief.Section(new List<Artifact> { made });
            AssertContains(made.Id, section);
            AssertContains("findings.md", section);
            AssertContains("get_artifact", section);
            AssertFalse(section.Contains("the body", StringComparison.Ordinal), "by reference only");
        }

        private static Task PartAsync()
        {
            ArtifactContent text = new ArtifactContent { Artifact = new Artifact(), Data = Encoding.UTF8.GetBytes("ab\u00e9cd") };
            ArtifactText first = McpArtifactTools.Part(text, 0, 3);
            AssertEqual("ab", first.Text, "not inside the two-byte character");
            AssertEqual(2L, first.NextOffset!.Value);
            ArtifactText rest = McpArtifactTools.Part(text, 2, 100);
            AssertEqual("\u00e9cd", rest.Text);
            AssertNull(rest.NextOffset);
            ArtifactText binary = McpArtifactTools.Part(new ArtifactContent { Artifact = new Artifact(), Data = new byte[] { 0, 255, 1 } }, 0, 100);
            AssertNull(binary.Text);
            AssertEqual("AP8B", binary.ContentBase64);
            AssertEqual("", McpArtifactTools.Part(text, 99, 10).Text, "past the end");
            return Task.CompletedTask;
        }

        private static Task MultipartAsync()
        {
            byte[] file = new byte[] { 0, 13, 10, 45, 45, 255, 13, 10 };
            List<byte> body = new List<byte>();
            body.AddRange(Encoding.UTF8.GetBytes("--b1\r\nContent-Disposition: form-data; name=\"Name\"\r\n\r\nr.bin\r\n--b1\r\nContent-Disposition: form-data; name=\"file\"; filename=\"up.bin\"\r\nContent-Type: image/png\r\n\r\n"));
            body.AddRange(file);
            body.AddRange(Encoding.UTF8.GetBytes("\r\n--b1--\r\n"));
            List<MultipartFormPart> parts = MultipartFormReader.Read("multipart/form-data; boundary=\"b1\"", body.ToArray());
            AssertEqual(2, parts.Count);
            AssertEqual("r.bin", Encoding.UTF8.GetString(parts[0].Data));
            AssertEqual("up.bin", parts[1].FileName);
            AssertEqual("image/png", parts[1].ContentType);
            AssertTrue(file.SequenceEqual(parts[1].Data), "the file's own line ends and dashes stay");
            AssertThrows<ArgumentException>(() => MultipartFormReader.Read("multipart/form-data", body.ToArray()));
            AssertThrows<ArgumentException>(() => MultipartFormReader.Read("multipart/form-data; boundary=b1", body.Take(body.Count - 12).ToArray()));
            return Task.CompletedTask;
        }

        private static ArtifactPutRequest Text(int length)
        {
            return new ArtifactPutRequest { Name = "t.txt", Text = new string('x', length) };
        }

        private static AuthContext Person(string userId)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId };
        }

        private static async Task<AuthContext> RunOfAsync(TestDatabase db, string lineageId)
        {
            Mission mission = new Mission("Run") { TenantId = Constants.DefaultTenantId, LineageId = lineageId, WorkspaceKind = WorkspaceKindEnum.Scratch };
            await db.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, RunTokenId = "rtk_" + mission.Id, MissionId = mission.Id, LineageId = lineageId };
        }

        private static ArtifactService Service(TestDatabase db, ArmadaSettings settings)
        {
            return new ArtifactService(db.Driver, settings, Quiet());
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static async Task<T> ThrowsAsync<T>(Func<Task> act) where T : Exception
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (T expected)
            {
                return expected;
            }

            throw new AssertionException("expected " + typeof(T).Name);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async token => await body().ConfigureAwait(false), tags: new List<string> { tag });
        }
    }
}
