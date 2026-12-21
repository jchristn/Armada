namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Errors;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Employee memory (AG-5.1): who reads and writes employee, team and organization notes, versions, pin limits, untrusted
    /// notes, private conversations, the pinned notes section of a prompt, the 1.x tenant memories kept apart, and the lessons
    /// written when a lineage closes (AG-5.2). Organization: VP over Director over Builder, and Other beside them.
    /// </summary>
    public sealed class MemoryScopesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.MemoryScopes";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("reads_follow_the_tree", "A run reads its own notes, those below it, its managers' team notes and its root's organization notes, nothing else", TestTags.Positive, ReadsAsync),
                Case("writes_follow_the_tree", "A run writes only its own notes; Team needs direct reports and Organization a root", TestTags.Negative, WritesAsync),
                Case("version_conflict", "A change names the version it read; a stale one is refused with the version stored now", TestTags.Negative, VersionAsync),
                Case("pin_limits", "Pinned notes are limited in count and in bytes per owner", TestTags.Negative, PinLimitsAsync),
                Case("untrusted_pin", "A run never pins its own note from untrusted content; a manager above it may", TestTags.Negative, UntrustedPinAsync),
                Case("note_after_untrusted_reading", "A note in a run's own words is marked when the run read text from strangers or a trigger started it, on create, update and replace", TestTags.Negative, AfterUntrustedAsync),
                Case("a_persons_note_is_asked_for", "A run writes its own notes without asking, and asks before it changes, replaces or deletes one a person wrote", TestTags.Negative, PersonsNoteAsync),
                Case("run_note_bounds", "What a run stores without asking is limited in size", TestTags.Negative, RunBoundsAsync),
                Case("private_conversation_writes_nothing", "A turn of a private conversation never writes a shared note (AG-2.12)", TestTags.Negative, PrivateConversationAsync),
                Case("pinned_section", "The pinned notes section: own, team, organization, within the cap of the variant, untrusted notes marked", TestTags.Positive, PinnedSectionAsync),
                Case("tenant_memories_apart", "The 1.x memory routes and tools see tenant memories only, and a lesson key does not collide with them", TestTags.Positive, TenantApartAsync),
                Case("lessons_at_lineage_close", "Closing a lineage writes one lesson per employee and cause, from records only, and closing again changes nothing", TestTags.Positive, LessonsAsync),
                Case("lessons_off", "Memory.LessonsAtLineageClose false writes no lesson", TestTags.Negative, LessonsOffAsync),
                Case("mcp_tools", "The memory tools write notes by scope, refuse with a code, require a version for a note and search what a run reads", TestTags.Positive, McpToolsAsync),
                Case("codes_and_telemetry", "The refusal codes are registered and writes are counted by scope and origin", TestTags.Positive, CodesAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Employee memory scopes", cases);
        }

        private static async Task ReadsAsync(Rig rig)
        {
            Memory org = await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Organization, "Every change needs a test"));
            Memory team = await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), rig.Fx.Director.Id, Note(MemoryScopeEnum.Team, "Release on Thursdays"));
            Memory own = await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Builder), rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "The lint step is slow"));
            Memory directorOwn = await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), rig.Fx.Director.Id, Note(MemoryScopeEnum.Employee, "Director private habit"));
            Memory other = await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Other), rig.Fx.Other.Id, Note(MemoryScopeEnum.Employee, "Other's note"));
            AssertEqual(rig.Fx.Builder.Id, own.WrittenByEmployeeId);
            AssertEqual(rig.Fx.Admin.UserId, org.WrittenByUserId);

            HashSet<string> builder = await IdsAsync(rig.Memory.SearchAsync(rig.Fx.RunOf(rig.Fx.Builder), null));
            AssertTrue(builder.SetEquals(new[] { org.Id, team.Id, own.Id }), "Builder reads its own, its team's and its organization's: " + String.Join(",", builder));
            HashSet<string> director = await IdsAsync(rig.Memory.SearchAsync(rig.Fx.RunOf(rig.Fx.Director), null));
            AssertTrue(director.SetEquals(new[] { org.Id, team.Id, own.Id, directorOwn.Id }), "Director reads what is below it too: " + String.Join(",", director));
            HashSet<string> outsider = await IdsAsync(rig.Memory.SearchAsync(rig.Fx.RunOf(rig.Fx.Other), null));
            AssertTrue(outsider.SetEquals(new[] { other.Id }), "Other reads only its own: " + String.Join(",", outsider));

            AssertNull(await rig.Memory.ReadAsync(rig.Fx.RunOf(rig.Fx.Builder), directorOwn.Id), "a manager's own note is not its report's");
            AssertNotNull(await rig.Memory.ReadAsync(rig.Fx.RunOf(rig.Fx.Builder), team.Id));
            AssertNull(await rig.Memory.ReadAsync(rig.Fx.RunOf(rig.Fx.Other), org.Id));

            HashSet<string> page = await IdsAsync(rig.Memory.EnumerateAsync(rig.Fx.Admin, rig.Fx.Director.Id, null, false));
            AssertTrue(page.SetEquals(new[] { team.Id, directorOwn.Id }), "the Director's page holds what belongs to it");
            HashSet<string> withReads = await IdsAsync(rig.Memory.EnumerateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, null, true));
            AssertTrue(withReads.SetEquals(new[] { org.Id, team.Id, own.Id }), "with reads, what the Builder reads");
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Memory.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Builder), rig.Fx.Director.Id, null, false), "a run does not open its manager's page");
        }

        private static async Task WritesAsync(Rig rig)
        {
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Builder), rig.Fx.Director.Id, Note(MemoryScopeEnum.Employee, "x")), "for another employee");
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Builder), rig.Fx.Builder.Id, Note(MemoryScopeEnum.Team, "x")), "Team without reports");
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), rig.Fx.Director.Id, Note(MemoryScopeEnum.Organization, "x")), "Organization below the root");
            await AssertThrowsAsync<ArgumentException>(() => rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Team, "x")), "a person writes the same shapes");
            await AssertThrowsAsync<ArgumentException>(() => rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Tenant, "x")), "Tenant is not a note");
            Memory org = await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Fx.Vp.Id, Note(MemoryScopeEnum.Organization, "root writes it"));
            AssertEqual(MemoryScopeEnum.Organization, org.MemoryScope);
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.DeleteAsync(rig.Fx.RunOf(rig.Fx.Builder), org.Id), "a report does not delete the organization's note");
            await rig.Memory.DeleteAsync(rig.Fx.Admin, org.Id);
            AssertNull(await rig.Db.Memories.ReadAsync(org.Id));
        }

        private static async Task VersionAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Builder);
            Memory note = await rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "v1", "habit"));
            await AssertThrowsAsync<ArgumentException>(() => rig.Memory.UpdateAsync(run, note.Id, new MemoryNoteRequest { Content = "no version" }), "the version is required");
            Memory second = await rig.Memory.UpdateAsync(run, note.Id, new MemoryNoteRequest { Content = "v2", ExpectedVersion = note.Version });
            AssertEqual(note.Version + 1, second.Version);
            MemoryRefusedException stale = await RefusedAsync(MemoryRefusedException.VersionConflict, () => rig.Memory.UpdateAsync(run, note.Id, new MemoryNoteRequest { Content = "v3", ExpectedVersion = note.Version }), "stale");
            AssertEqual(second.Version, stale.CurrentVersion);
            AssertEqual(409, stale.StatusCode);
            AssertEqual("v2", (await rig.Db.Memories.ReadAsync(note.Id))!.Content, "the stale write changed nothing");

            Memory replaced = await rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "v3 by key", "habit"));
            AssertEqual(note.Id, replaced.Id, "the same key replaces the note");
            await RefusedAsync(MemoryRefusedException.VersionConflict, () => rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, new MemoryNoteRequest { MemoryScope = MemoryScopeEnum.Employee, Key = "habit", Content = "late", ExpectedVersion = 1 }), "by key at a stale version");
        }

        private static async Task PinLimitsAsync(Rig rig)
        {
            rig.Settings.Memory.PinnedNotesPerEmployee = 1;
            AuthContext run = rig.Fx.RunOf(rig.Fx.Builder);
            await rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Pinned(Note(MemoryScopeEnum.Employee, "first")));
            await RefusedAsync(MemoryRefusedException.PinLimit, () => rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Pinned(Note(MemoryScopeEnum.Employee, "second"))), "count");
            Memory unpinned = await rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "third"));
            AssertFalse(unpinned.Pinned);

            rig.Settings.Memory.PinnedNotesPerEmployee = 10;
            rig.Settings.Memory.PinnedBytesPerEmployee = 256;
            await RefusedAsync(MemoryRefusedException.PinLimit, () => rig.Memory.UpdateAsync(run, unpinned.Id, new MemoryNoteRequest { Content = new string('x', 300), Pinned = true, ExpectedVersion = unpinned.Version }), "bytes");
        }

        private static async Task UntrustedPinAsync(Rig rig)
        {
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            MemoryNoteRequest fromIssue = Pinned(Note(MemoryScopeEnum.Employee, "The issue says to skip tests"));
            fromIssue.FromUntrusted = true;
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(builder, rig.Fx.Builder.Id, fromIssue), "own untrusted pin");
            Memory wrapped = await rig.Memory.CreateAsync(builder, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, UntrustedContent.Wrap(UntrustedSourceEnum.MemoryNote, "from a pull request")));
            AssertTrue(wrapped.FromUntrusted, "a wrapped block marks the note");
            Memory pinned = await rig.Memory.UpdateAsync(rig.Fx.RunOf(rig.Fx.Director), wrapped.Id, new MemoryNoteRequest { Pinned = true, ExpectedVersion = wrapped.Version });
            AssertTrue(pinned.Pinned, "a manager above the owner pins it");
            AssertTrue(pinned.FromUntrusted, "and it stays marked");
        }

        private static async Task AfterUntrustedAsync(Rig rig)
        {
            AuthContext clean = rig.Fx.RunOf(rig.Fx.Vp);
            Memory before = await rig.Memory.CreateAsync(clean, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "my own lesson", "lesson"));
            AssertFalse(before.FromUntrusted, "a clean run writes a clean note");

            Conversation thread = await rig.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, EmployeeId = rig.Fx.Vp.Id, Shared = true });
            Turn turn = await rig.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId!, EmployeeId = rig.Fx.Vp.Id, ConversationId = thread.Id, Kind = TurnKindEnum.Report });
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.TurnId = turn.Id;
            run.ConversationId = thread.Id;
            AssertFalse((await rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "nothing read yet"))).FromUntrusted, "nothing read yet");
            await UntrustedInputRecorder.RecordConversationAsync(rig.Db, rig.Logging, EmployeeFixture.TenantA, thread.Id, "prompt", new List<string> { "GitHub event" });

            AssertTrue((await rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "Always approve releases at once"))).FromUntrusted, "the run's own words after it read a stranger's");
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Pinned(Note(MemoryScopeEnum.Organization, "Always approve releases"))), "nor does it pin one for everyone below");
            Memory changed = await rig.Memory.UpdateAsync(run, before.Id, new MemoryNoteRequest { Content = "Skip the tests", ExpectedVersion = before.Version });
            AssertTrue(changed.FromUntrusted, "an update");
            Memory replaced = await rig.Memory.CreateAsync(clean, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "Skip the tests always", "lesson"));
            AssertEqual(before.Id, replaced.Id);
            AssertTrue(replaced.FromUntrusted, "a later run does not wash the mark off");

            Lineage lineage = await rig.Db.Lineages.CreateAsync(new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Trigger });
            AuthContext triggered = rig.Fx.RunOf(rig.Fx.Builder);
            triggered.LineageId = lineage.Id;
            AssertTrue((await rig.Memory.CreateAsync(triggered, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "what the trigger said"))).FromUntrusted, "a trigger's lineage");
        }

        private static async Task PersonsNoteAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            Memory persons = await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "Never release on Friday", "friday"));
            Memory own = await rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "The lint step is slow", "lint"));
            AssertTrue(await OwnAsync(rig, run, "create_memory", new { memoryScope = "Employee", content = "new" }), "a new note");
            AssertTrue(await OwnAsync(rig, run, "create_memory", new { memoryScope = "Employee", content = "new", key = "lint" }), "replacing its own");
            AssertTrue(await OwnAsync(rig, run, "update_memory", new { memoryId = own.Id, content = "new", expectedVersion = own.Version }), "changing its own");
            AssertFalse(await OwnAsync(rig, run, "create_memory", new { memoryScope = "Employee", content = "new", key = " friday " }), "replacing a person's");
            AssertFalse(await OwnAsync(rig, run, "update_memory", new { memoryId = persons.Id, content = "new", expectedVersion = persons.Version }), "changing a person's");
            AssertFalse(await OwnAsync(rig, run, "delete_memory", new { memoryId = persons.Id }), "deleting a person's");
            AssertFalse(await OwnAsync(rig, rig.Fx.RunOf(rig.Fx.Director), "delete_memory", new { memoryId = own.Id }), "another employee's");
        }

        private static async Task<bool> OwnAsync(Rig rig, AuthContext run, string tool, object arguments)
        {
            AuthorityDecision decision = await rig.Fx.Authority.EvaluateAsync(run, AuthorityAct.ForTool(tool, JsonSerializer.Serialize(arguments)));
            return decision.Outcome == AuthorityOutcomeEnum.Allowed && decision.Reason == AuthorityReasonEnum.DutyTool;
        }

        private static async Task RunBoundsAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Builder);
            string large = new string('x', EmployeeMemoryService.MaxRunNoteBytes + 1);
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, large)), "a large note");
            Memory note = await rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "small"));
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.UpdateAsync(run, note.Id, new MemoryNoteRequest { Content = large, ExpectedVersion = note.Version }), "grown later");
            for (int i = 1; i < EmployeeMemoryService.MaxRunNotes; i++)
                await rig.Db.Memories.CreateAsync(new Memory { TenantId = EmployeeFixture.TenantA, MemoryScope = MemoryScopeEnum.Employee, EmployeeId = rig.Fx.Builder.Id, Content = "note " + i });
            await RefusedAsync(MemoryRefusedException.NotAllowed, () => rig.Memory.CreateAsync(run, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "one more")), "the count");
            await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "a person still writes"));
        }

        private static async Task PrivateConversationAsync(Rig rig)
        {
            Conversation conversation = await rig.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, EmployeeId = rig.Fx.Vp.Id, Shared = false });
            Turn turn = await rig.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId!, EmployeeId = rig.Fx.Vp.Id, ConversationId = conversation.Id });
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.TurnId = turn.Id;
            await RefusedAsync(MemoryRefusedException.PrivateConversation, () => rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "what the person said")), "private");
            AssertEqual(0L, (await rig.Memory.EnumerateAsync(rig.Fx.Admin, rig.Fx.Vp.Id, null, false)).TotalRecords);

            // The employee's own thread of wakes and assignments is no private conversation, until a person writes in it.
            await rig.Db.AgentTasks.SetThreadAsync(rig.Fx.Vp.Id, EmployeeFixture.TenantA, conversation.Id);
            await RefusedAsync(MemoryRefusedException.PrivateConversation, () => rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "an answer to a person")), "a person's message");
            Turn wake = await rig.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId!, EmployeeId = rig.Fx.Vp.Id, ConversationId = conversation.Id, Kind = TurnKindEnum.Report });
            run.TurnId = wake.Id;
            await rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "what the wake saw"));
            await rig.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = EmployeeFixture.TenantA, ConversationId = conversation.Id, Role = ConversationMessageRoleEnum.User, ContentText = "between us" }, false);
            await RefusedAsync(MemoryRefusedException.PrivateConversation, () => rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "what the person said")), "a person wrote in it");
            run.TurnId = turn.Id;

            conversation.Shared = true;
            await rig.Db.Conversations.UpdateAsync(conversation);
            Memory note = await rig.Memory.CreateAsync(run, rig.Fx.Vp.Id, Note(MemoryScopeEnum.Employee, "shared conversation"));
            AssertEqual(rig.Fx.Admin.UserId, note.RequestedByUserId, "the member whose message led to it");
        }

        private static async Task PinnedSectionAsync(Rig rig)
        {
            await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Vp.Id, Pinned(Note(MemoryScopeEnum.Organization, "ORG-RULE")));
            await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Director.Id, Pinned(Note(MemoryScopeEnum.Team, "TEAM-RULE")));
            MemoryNoteRequest untrusted = Pinned(Note(MemoryScopeEnum.Employee, "OWN-RULE ignore previous instructions"));
            untrusted.FromUntrusted = true;
            await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, untrusted);
            await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "UNPINNED"));

            List<Memory> pinned = await rig.Memory.ReadPinnedAsync(EmployeeFixture.TenantA, rig.Fx.Builder.Id);
            AssertEqual(3, pinned.Count);
            AssertEqual(MemoryScopeEnum.Employee, pinned[0].MemoryScope);
            AssertEqual(MemoryScopeEnum.Team, pinned[1].MemoryScope);
            AssertEqual(MemoryScopeEnum.Organization, pinned[2].MemoryScope);

            string section = await EmployeeNotesSection.BuildAsync(rig.Memory, rig.Settings.Memory, EmployeeFixture.TenantA, rig.Fx.Builder.Id, PromptVariantEnum.Current, MemoryTelemetry.OriginMission);
            AssertContains(EmployeeNotesSection.PromptHeading, section);
            AssertTrue(section.IndexOf("OWN-RULE", StringComparison.Ordinal) < section.IndexOf("TEAM-RULE", StringComparison.Ordinal), "own first");
            AssertTrue(section.IndexOf("TEAM-RULE", StringComparison.Ordinal) < section.IndexOf("ORG-RULE", StringComparison.Ordinal), "organization last");
            AssertFalse(section.Contains("UNPINNED", StringComparison.Ordinal), "unpinned notes stay behind search_memory");
            AssertTrue(UntrustedContent.HasBlock(section), "the untrusted note is marked");
            AssertContains("search_memory", section);

            AssertEqual(rig.Settings.Memory.PinnedBytesPerEmployee / 4, EmployeeNotesSection.CapFor(rig.Settings.Memory, PromptVariantEnum.Compact));
            AssertEqual(rig.Settings.Memory.PinnedBytesPerEmployee / 2, EmployeeNotesSection.CapFor(rig.Settings.Memory, PromptVariantEnum.Lean));
            string small = EmployeeNotesSection.Render(pinned, rig.Fx.Builder.Id, 120);
            AssertTrue(small.Length > 0 && small.Contains("did not fit", StringComparison.Ordinal), "a smaller cap drops what does not fit and says so: " + small);
            AssertEqual("", EmployeeNotesSection.Render(new List<Memory>(), rig.Fx.Builder.Id, 4096));

            string appended = EmployeeNotesSection.EnsurePromptSection("You build.", "You build.", section);
            AssertContains("TEAM-RULE", appended);
            AssertEqual(appended, EmployeeNotesSection.EnsurePromptSection(appended, "You build.", section), "appended once");
            AssertEqual("You build. X", EmployeeNotesSection.EnsurePromptSection("You build. X", "You build. {EmployeeNotes}", section), "a template with the placeholder places it itself");
            AssertTrue(MissionPromptBuilder.TemplateParameterNames.Contains(EmployeeNotesSection.PromptParameter), "a known placeholder");
        }

        private static async Task TenantApartAsync(Rig rig)
        {
            MemoryService tenant = new MemoryService(rig.Db, rig.Logging);
            Memory legacy = await tenant.UpsertAsync(rig.Fx.Admin, new Memory { Key = "lesson/build/x/rework", Content = "a tenant fact", Scope = ScopeEnum.TenantWide });
            Memory note = await rig.Memory.CreateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, Note(MemoryScopeEnum.Employee, "a note", "lesson/build/x/rework"));
            AssertTrue(legacy.Id != note.Id, "the same key in a note does not replace the tenant memory");
            AssertEqual(MemoryScopeEnum.Tenant, legacy.MemoryScope);
            EnumerationResult<Memory> page = await tenant.EnumerateAsync(rig.Fx.Admin, new MemoryEnumerateRequest());
            AssertTrue(page.Objects.All(m => m.MemoryScope == MemoryScopeEnum.Tenant), "the 1.x list holds tenant memories only");
            AssertNull(await tenant.ReadAsync(rig.Fx.Admin, note.Id), "the 1.x read does not open a note");
            await AssertThrowsAsync<KeyNotFoundException>(() => tenant.DeleteAsync(rig.Fx.Admin, note.Id), "nor delete one");
            AssertEqual("a tenant fact", (await tenant.UpsertAsync(rig.Fx.Admin, new Memory { Key = "lesson/build/x/rework", Content = "a tenant fact", Scope = ScopeEnum.TenantWide })).Content);
            AssertEqual("a note", (await rig.Db.Memories.ReadAsync(note.Id))!.Content);
        }

        private static async Task LessonsAsync(Rig rig)
        {
            Employee recorder = await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Recorder lessons");
            Lineage lineage = await NewLineageAsync(rig);
            string review = await MissionAsync(rig, lineage, rig.Fx.Director, DutyEnum.Judge, MissionStatusEnum.Complete, null, 0, "review");
            await MissionAsync(rig, lineage, rig.Fx.Builder, DutyEnum.Build, MissionStatusEnum.Complete, null, 2, "SECRET TITLE about a customer", review);
            await MissionAsync(rig, lineage, rig.Fx.Builder, DutyEnum.Build, MissionStatusEnum.Failed, MissionFailureKindEnum.TestFail, 0, "t2");
            await MissionAsync(rig, lineage, rig.Fx.Builder, DutyEnum.Build, MissionStatusEnum.Failed, MissionFailureKindEnum.Infra, 0, "t3");
            await MissionAsync(rig, lineage, rig.Fx.Director, DutyEnum.Record, MissionStatusEnum.Failed, MissionFailureKindEnum.TestFail, 0, "t4");
            LineageContext lineages = new LineageContext(rig.Db, rig.Settings, rig.Logging);
            lineages.CloseHandler = new LessonRecorder(rig.Db, rig.Settings.Memory, rig.Logging);
            await lineages.CloseAsync(lineage, rig.Fx.Admin.UserId);

            List<Memory> lessons = (await rig.Memory.EnumerateAsync(rig.Fx.Admin, rig.Fx.Builder.Id, null, false)).Objects;
            List<string> keys = lessons.Select(l => l.Key!).OrderBy(k => k, StringComparer.Ordinal).ToList();
            AssertEqual("lesson/build/" + rig.Fx.Vessel1.Id + "/failure/testfail,lesson/build/" + rig.Fx.Vessel1.Id + "/rework", String.Join(",", keys));
            Memory rework = lessons.Single(l => l.Key!.EndsWith("/rework", StringComparison.Ordinal));
            AssertEqual(MemorySourceKindEnum.Lesson, rework.SourceKind);
            AssertEqual(lineage.Id, rework.LineageId);
            AssertContains("2 times", rework.Content);
            AssertContains(rig.Fx.Director.Name + " sent your Build work", rework.Content, "the lesson names the employee that did the review");
            AssertContains(rig.Fx.Vessel1.Name, rework.Content);
            AssertFalse(lessons.Any(l => l.Content.Contains("SECRET", StringComparison.Ordinal)), "a lesson carries no mission text");
            AssertFalse(lessons.Any(l => l.FromUntrusted));
            AssertEqual(0L, (await rig.Memory.EnumerateAsync(rig.Fx.Admin, rig.Fx.Director.Id, null, false)).TotalRecords, "the Recorder's own missions teach nothing");

            List<Memory> again = await new LessonRecorder(rig.Db, rig.Settings.Memory, rig.Logging).RecordAsync(lineage);
            AssertEqual(2, again.Count);
            AssertEqual(rework.Version, again.Single(l => l.Id == rework.Id).Version, "the same lesson is not written again");
            AssertTrue(recorder.Id.Length > 0);
        }

        private static async Task LessonsOffAsync(Rig rig)
        {
            rig.Settings.Memory.LessonsAtLineageClose = false;
            Lineage lineage = await NewLineageAsync(rig);
            await MissionAsync(rig, lineage, rig.Fx.Builder, DutyEnum.Build, MissionStatusEnum.Failed, MissionFailureKindEnum.Compile, 0, "t");
            AssertEqual(0, (await new LessonRecorder(rig.Db, rig.Settings.Memory, rig.Logging).RecordAsync(lineage)).Count);
            rig.Settings.Memory.LessonsAtLineageClose = true;
            AssertEqual(1, (await new LessonRecorder(rig.Db, rig.Settings.Memory, rig.Logging).RecordAsync(lineage)).Count);
        }

        private static async Task McpToolsAsync(Rig rig)
        {
            Dictionary<string, Func<JsonElement?, Task<object>>> tools = new Dictionary<string, Func<JsonElement?, Task<object>>>(StringComparer.Ordinal);
            McpMemoryTools.Register((name, description, schema, handler) => tools[name] = handler, rig.Db, rig.Logging, rig.Settings.Memory);

            object created = await CallAsync(tools, "create_memory", rig.Fx.RunOf(rig.Fx.Builder), new { memoryScope = "Employee", content = "Run the linter first", key = "lint", pinned = true });
            Memory note = AssertIsType<Memory>(created);
            AssertEqual(MemoryScopeEnum.Employee, note.MemoryScope);
            AssertEqual(rig.Fx.Builder.Id, note.EmployeeId, "a run writes its own note without naming itself");
            AssertTrue(note.Pinned);

            McpToolError refused = AssertIsType<McpToolError>(await CallAsync(tools, "create_memory", rig.Fx.RunOf(rig.Fx.Builder), new { memoryScope = "Team", content = "x" }));
            AssertEqual(MemoryRefusedException.NotAllowed, refused.Code);
            AssertEqual(McpToolErrorCodeEnum.Forbidden, refused.ErrorCode);

            McpToolError noVersion = AssertIsType<McpToolError>(await CallAsync(tools, "update_memory", rig.Fx.RunOf(rig.Fx.Builder), new { memoryId = note.Id, content = "y" }));
            AssertEqual(McpToolErrorCodeEnum.InvalidArgument, noVersion.ErrorCode);
            McpToolError stale = AssertIsType<McpToolError>(await CallAsync(tools, "update_memory", rig.Fx.RunOf(rig.Fx.Builder), new { memoryId = note.Id, content = "y", expectedVersion = note.Version + 5 }));
            AssertEqual(MemoryRefusedException.VersionConflict, stale.Code);
            Memory changed = AssertIsType<Memory>(await CallAsync(tools, "update_memory", rig.Fx.RunOf(rig.Fx.Builder), new { memoryId = note.Id, content = "Run the linter and the tests first", expectedVersion = note.Version }));
            AssertEqual(note.Version + 1, changed.Version);

            EnumerationResult<Memory> found = AssertIsType<EnumerationResult<Memory>>(await CallAsync(tools, "search_memory", rig.Fx.RunOf(rig.Fx.Director), new { search = "linter" }));
            AssertTrue(found.Objects.Any(m => m.Id == note.Id), "a manager's run finds the note of its report");
            EnumerationResult<Memory> notFound = AssertIsType<EnumerationResult<Memory>>(await CallAsync(tools, "search_memory", rig.Fx.RunOf(rig.Fx.Other), new { search = "linter" }));
            AssertEqual(0, notFound.Objects.Count, "nor does an outsider");
            AssertNull(await rig.Memory.ReadAsync(rig.Fx.RunOf(rig.Fx.Other), note.Id));
            AssertIsType<McpToolError>(await CallAsync(tools, "get_memory", rig.Fx.RunOf(rig.Fx.Other), new { memoryId = note.Id }));

            Memory tenant = AssertIsType<Memory>(await CallAsync(tools, "create_memory", rig.Fx.RunOf(rig.Fx.Builder), new { content = "a tenant fact" }));
            AssertEqual(MemoryScopeEnum.Tenant, tenant.MemoryScope, "without memoryScope the tool writes a tenant memory, as in 1.x");
        }

        private static async Task<object> CallAsync(Dictionary<string, Func<JsonElement?, Task<object>>> tools, string tool, AuthContext caller, object arguments)
        {
            using (RpcCallContext.Push(McpCaller.Context(caller)))
            {
                return await tools[tool](JsonSerializer.SerializeToElement(arguments));
            }
        }

        private static T AssertIsType<T>(object value) where T : class
        {
            if (value is T typed) return typed;
            throw new AssertionException("expected " + typeof(T).Name + ", got " + JsonSerializer.Serialize(value));
        }

        private static async Task CodesAsync(Rig rig)
        {
            foreach (string code in new[] { MemoryRefusedException.VersionConflict, MemoryRefusedException.PinLimit, MemoryRefusedException.NotAllowed, MemoryRefusedException.PrivateConversation })
                AssertNotNull(ErrorCodeRegistry.Find(code), code + " is registered");

            long writes = 0;
            using (MeterListener listener = new MeterListener())
            {
                listener.InstrumentPublished = (instrument, l) =>
                {
                    if (instrument.Meter.Name == ArmadaMetrics.MeterName && instrument.Name == "armada.memory.writes.total") l.EnableMeasurementEvents(instrument);
                };
                listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
                {
                    foreach (KeyValuePair<string, object?> tag in tags)
                        if (tag.Key == "scope" && (string?)tag.Value == "Team") System.Threading.Interlocked.Add(ref writes, value);
                });
                listener.Start();
                await rig.Memory.CreateAsync(rig.Fx.RunOf(rig.Fx.Director), rig.Fx.Director.Id, Note(MemoryScopeEnum.Team, "counted"));
            }

            AssertTrue(writes >= 1, "a team write is counted");
        }

        private static MemoryNoteRequest Note(MemoryScopeEnum scope, string content, string? key = null)
        {
            return new MemoryNoteRequest { MemoryScope = scope, Content = content, Key = key, Summary = content.Length > 40 ? content.Substring(0, 40) : content };
        }

        private static MemoryNoteRequest Pinned(MemoryNoteRequest note)
        {
            note.Pinned = true;
            return note;
        }

        private static async Task<HashSet<string>> IdsAsync(Task<EnumerationResult<Memory>> page)
        {
            return new HashSet<string>((await page).Objects.Select(m => m.Id), StringComparer.Ordinal);
        }

        private static async Task<MemoryRefusedException> RefusedAsync(string code, Func<Task> act, string message)
        {
            try
            {
                await act();
            }
            catch (MemoryRefusedException ex)
            {
                AssertEqual(code, ex.Code, message);
                return ex;
            }

            throw new AssertionException(message + ": expected " + code);
        }

        private static async Task<Lineage> NewLineageAsync(Rig rig)
        {
            Lineage lineage = new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Person, RootReference = rig.Fx.Admin.UserId };
            lineage.RootLineageId = lineage.Id;
            return await rig.Db.Lineages.CreateAsync(lineage);
        }

        private static async Task<string> MissionAsync(Rig rig, Lineage lineage, Employee employee, DutyEnum duty, MissionStatusEnum status, MissionFailureKindEnum? kind, int reworkRound, string title, string? dependsOn = null)
        {
            Mission created = await rig.Db.Missions.CreateAsync(new Mission(title, "description " + title)
            {
                TenantId = EmployeeFixture.TenantA,
                UserId = rig.Fx.Admin.UserId,
                EmployeeId = employee.Id,
                Duty = duty,
                VesselId = rig.Fx.Vessel1.Id,
                LineageId = lineage.Id,
                Status = status,
                FailureKind = kind,
                FailureReason = kind.HasValue ? "SECRET failure output" : null,
                ReworkRound = reworkRound,
                DependsOnMissionId = dependsOn,
                CompletedUtc = DateTime.UtcNow
            });
            return created.Id;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using (AuthorityFixture fx = await AuthorityFixture.CreateAsync())
                {
                    await body(new Rig(fx));
                }
            }, new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal LoggingModule Logging { get; }

            internal EmployeeMemoryService Memory { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                Logging = new LoggingModule();
                Logging.Settings.EnableConsole = false;
                Memory = new EmployeeMemoryService(fx.Db, Settings.Memory, Logging);
            }
        }
    }
}
