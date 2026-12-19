namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The desk (AG-5.4) and reports and briefs (AG-5.10): a desk built from records, kept and rebuilt when stale, its health
    /// and its readers; reports that never change, read by their audience; a brief only a root files, opened with counted figures.
    /// </summary>
    public sealed class DeskAndReportsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.DeskAndReports";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("desk_from_records", "A manager's desk names its team, what waits in their inboxes, escalations, reports from below and the last wakes", TestTags.Positive, DeskAsync),
                Case("desk_kept_until_stale", "A stored desk is read until it is marked stale or older than five minutes, then rebuilt", TestTags.Positive, StaleAsync),
                Case("desk_is_bounded", "Every list of a desk holds at most 25 entries and names the lists that held more", TestTags.Positive, BoundedAsync),
                Case("desk_readers", "A run reads its own desk and those below it, not above; a person reads one in an organization they may talk to", TestTags.Negative, ReadersAsync),
                Case("org_chart_health", "The org chart shows the health of each employee from its latest report and what was measured, as its desk does", TestTags.Positive, ChartHealthAsync),
                Case("report_fields_checked", "A report needs a title, keeps to its limits, and its metrics are the employee's own", TestTags.Negative, ReportFieldsAsync),
                Case("report_audience", "A Manager report is read by the manager, a Chain report by every manager above, and neither by a peer", TestTags.Positive, AudienceAsync),
                Case("report_read_across", "ReadAcross reads the reports of the teams it names, and one for an owner only when both organizations have that owner", TestTags.Positive, AcrossAsync),
                Case("report_read_across_asker", "In a person's turn ReadAcross adds only what that person may read, and nothing for an owner in a shared conversation", TestTags.Negative, AcrossAskerAsync),
                Case("owner_report_stays_with_the_owner", "A run that read an owner's report through ReadAcross files reports for the owner only and writes no note; another run of the employee does both", TestTags.Negative, OwnerReportStaysAsync),
                Case("brief_by_root_only", "Only a root executive files a brief; it is for the owner, in the owner's language, opened with counted figures", TestTags.Positive, BriefAsync),
                Case("unhealthy_is_announced", "An Unhealthy report raises report.unhealthy and a brief raises brief.filed", TestTags.Positive, AnnouncedAsync),
                Case("person_lists", "A tenant admin lists every report; a person who may not talk to the executive lists none; a run lists what it may read", TestTags.Negative, ListsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Desks, reports and briefs", cases);
        }

        private static async Task DeskAsync(Rig rig)
        {
            await rig.Inbox.FileAsync(rig.Fx.Builder, new EmployeeInboxItem { Kind = InboxItemKindEnum.Assignment, Body = "Fix it" });
            await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Body = "I am stuck on the schema" });
            await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "Build is red", Health = ReportHealthEnum.Unhealthy }, null, null);
            rig.Desks.Wakes = new OneWake();
            Desk desk = await rig.Desks.RebuildAsync(rig.Fx.Director);
            AssertEqual(rig.Fx.Director.Id, desk.EmployeeId);
            DeskMember member = desk.Team.Single();
            AssertEqual(rig.Fx.Builder.Id, member.EmployeeId);
            AssertEqual(1L, member.Incoming, "one item waits for the builder");
            AssertEqual(1, desk.Escalations.Count);
            AssertContains("schema", desk.Escalations[0].Text);
            AssertContains("Build is red", desk.Reports.Single().Text);
            AssertEqual("wak_1", desk.Wakes.Single().Id);
            AssertEqual(ReportHealthEnum.AtRisk, desk.Health, "an escalation waits and a report from below is Unhealthy");
            AssertTrue(desk.HealthReasons.Count >= 2, String.Join("; ", desk.HealthReasons));
            string text = DeskText.Render(desk, "## Your organization");
            foreach (string heading in new[] { "## Your organization", "Your team:", "Builder" })
                AssertContains(heading, text);
            AssertTrue(await rig.Desks.KeepsDeskAsync(rig.Fx.Director), "a manager keeps a desk");
            AssertFalse(await rig.Desks.KeepsDeskAsync(rig.Fx.Builder), "an individual contributor does not");
        }

        private static async Task ChartHealthAsync(Rig rig)
        {
            await rig.Inbox.FileAsync(rig.Fx.Vp, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Body = "Nobody answers" });
            await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "Build is red", Health = ReportHealthEnum.Unhealthy }, null, null);
            await rig.Reports.FileAsync(rig.Fx.Other, new ReportFiling { Title = "All well", Health = ReportHealthEnum.Healthy }, null, null);
            OrganizationTreeService trees = new OrganizationTreeService(rig.Fx.Db);
            OrganizationHealth health = new OrganizationHealth(rig.Fx.Db);
            OrganizationTreeNode vp = (await trees.ReadSubtreeAsync(EmployeeFixture.TenantA, rig.Fx.Vp.Id))!;
            OrganizationTreeNode other = (await trees.ReadSubtreeAsync(EmployeeFixture.TenantA, rig.Fx.Other.Id))!;
            await health.StampAsync(new List<OrganizationTreeNode> { vp, other }, rig.Start);
            OrganizationTreeNode director = vp.Reports.Single();
            AssertEqual(ReportHealthEnum.Unhealthy, director.Reports.Single().Health, "its own report");
            AssertContains("Unhealthy", director.Reports.Single().HealthReasons.Single());
            AssertEqual(ReportHealthEnum.AtRisk, director.Health, "a report from below");
            AssertEqual(ReportHealthEnum.AtRisk, vp.Health);
            AssertEqual(2, vp.HealthReasons.Count, "an escalation and an employee below: " + String.Join("; ", vp.HealthReasons));
            AssertEqual(ReportHealthEnum.Healthy, other.Health);
            AssertEqual((await rig.Desks.RebuildAsync(rig.Fx.Director)).Health, director.Health, "the desk says the same");

            await health.StampAsync(new List<OrganizationTreeNode> { vp }, rig.Start + OrganizationHealth.ReportFreshness + TimeSpan.FromDays(1));
            AssertEqual(ReportHealthEnum.Healthy, director.Health, "an old report no longer counts");
            AssertEqual(0, director.HealthReasons.Count);
            AssertEqual(ReportHealthEnum.AtRisk, vp.Health, "the escalation still waits");
        }

        private static async Task StaleAsync(Rig rig)
        {
            Desk first = await rig.Desks.ReadAsync(rig.Fx.Director);
            await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Second builder", rig.Fx.Director);
            Desk kept = await rig.Desks.ReadAsync(rig.Fx.Director);
            AssertEqual(first.BuiltUtc, kept.BuiltUtc, "the stored desk is read");
            AssertEqual(1, kept.Team.Count);
            await rig.Desks.MarkStaleAsync(EmployeeFixture.TenantA);
            Desk rebuilt = await rig.Desks.ReadAsync(rig.Fx.Director);
            AssertEqual(2, rebuilt.Team.Count, "rebuilt after it went stale");
            await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Third builder", rig.Fx.Director);
            rig.Clock.Advance(DeskService.MaxAge + TimeSpan.FromSeconds(1));
            AssertEqual(3, (await rig.Desks.ReadAsync(rig.Fx.Director)).Team.Count, "rebuilt when it is too old");
            await rig.Desks.MarkStaleAsync(null);
            AssertEqual(3, (await rig.Desks.ReadAsync(rig.Fx.Director)).Team.Count, "every tenant");
        }

        private static async Task BoundedAsync(Rig rig)
        {
            for (int i = 0; i < Desk.MaxEntries + 2; i++)
                await rig.Inbox.FileAsync(rig.Fx.Director, new EmployeeInboxItem { Kind = InboxItemKindEnum.Escalation, Body = "escalation " + i });
            Desk desk = await rig.Desks.RebuildAsync(rig.Fx.Director);
            AssertEqual(Desk.MaxEntries, desk.Escalations.Count);
            AssertTrue(desk.Truncated.Count == 1, "one list was cut: " + String.Join(", ", desk.Truncated));
            AssertContains("more", DeskText.Render(desk, "## Your organization"));
        }

        private static async Task ReadersAsync(Rig rig)
        {
            DeskAccess access = new DeskAccess(rig.Fx.Db);
            AssertTrue(await access.CanReadAsync(rig.Fx.RunOf(rig.Fx.Director), rig.Fx.Director), "its own");
            AssertTrue(await access.CanReadAsync(rig.Fx.RunOf(rig.Fx.Vp), rig.Fx.Director), "a manager above");
            AssertFalse(await access.CanReadAsync(rig.Fx.RunOf(rig.Fx.Builder), rig.Fx.Director), "not one above");
            AssertFalse(await access.CanReadAsync(rig.Fx.RunOf(rig.Fx.Other), rig.Fx.Director), "not another tree");
            AssertTrue(await access.CanReadAsync(rig.Fx.Admin, rig.Fx.Director), "a tenant admin");
            AuthContext stranger = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            AssertFalse(await access.CanReadAsync(stranger, rig.Fx.Director), "a person who may not talk to the executive");
            AssertNull(await access.FindAsync(stranger, "Director"), "by name, not for a stranger");
            AssertEqual(rig.Fx.Director.Id, (await access.FindAsync(rig.Fx.Admin, "Director"))!.Id, "by name");
        }

        private static async Task ReportFieldsAsync(Rig rig)
        {
            await AssertThrowsAsync<ArgumentException>(() => rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = " " }, null, null), "no title");
            await AssertThrowsAsync<ArgumentException>(() => rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = new string('t', Report.MaxTitleLength + 1) }, null, null), "long title");
            await AssertThrowsAsync<ArgumentException>(() => rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "t", Metrics = new List<ReportMetric> { new ReportMetric { Name = "x", Value = Double.NaN } } }, null, null), "a value that is not a number");
            await AssertThrowsAsync<ArgumentException>(() => rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "t", Issues = Enumerable.Range(0, Report.MaxEntries + 1).Select(i => "issue " + i).ToList() }, null, null), "too many issues");
            Report report = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling
            {
                Title = "Weekly status",
                Kind = ReportKindEnum.Status,
                Health = ReportHealthEnum.Healthy,
                Metrics = new List<ReportMetric> { new ReportMetric { Name = "tests", Label = "Tests passing", Value = 98, Unit = "%", Counted = true } },
                Issues = new List<string> { "One flaky test" }
            }, "trn_1", "lin_1");
            AssertStartsWith("rpt_", report.Id);
            AssertFalse(report.Metrics.Single().Counted, "an employee's figure is its own");
            Report stored = (await rig.Fx.Db.Reports.ReadAsync(report.Id))!;
            AssertEqual("Weekly status", stored.Title);
            AssertEqual("trn_1", stored.TurnId);
            AssertEqual(ReportAudienceEnum.Manager, stored.Audience);
            AssertEqual("One flaky test", stored.Issues.Single());
            AssertEqual(98.0, stored.Metrics.Single().Value);
        }

        private static async Task AudienceAsync(Rig rig)
        {
            Employee peer = await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Peer", rig.Fx.Director);
            Report manager = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "for my manager" }, null, null);
            Report chain = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "for the chain", Audience = ReportAudienceEnum.Chain }, null, null);
            AssertTrue(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Builder, manager), "its own");
            AssertTrue(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Director, manager), "its manager");
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Vp, manager), "not above the manager");
            AssertTrue(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Vp, chain), "the chain");
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(peer, chain), "not a peer");
            AssertTrue(await rig.Reports.CanReadAsync(rig.Fx.RunOf(rig.Fx.Director), manager), "a run reads as its employee");
            AssertFalse(await rig.Reports.CanReadAsync(rig.Fx.RunOf(peer), manager), "and a peer's run does not");
            Report root = await rig.Reports.FileAsync(rig.Fx.Vp, new ReportFiling { Title = "from the top" }, null, null);
            AssertEqual(ReportAudienceEnum.Owner, root.Audience, "a root reports to its owner");
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Director, root), "not below");
        }

        private static async Task AcrossAsync(Rig rig)
        {
            rig.Reports.Authority = rig.Fx.Authority;
            Employee vp = await rig.OfficeAsync();
            Employee reader = rig.Fx.Other;
            reader.OwnerUserId = "usr_somebody_else";
            await rig.Fx.Db.Employees.UpdateAsync(reader, null, null);
            Report inside = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "inside" }, null, null);
            Report owner = await rig.Reports.FileAsync(vp, new ReportFiling { Title = "for the owner" }, null, null);
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(reader, inside), "not without the authority");
            AuthorityItem item = await rig.Fx.GrantAsync(reader, AuthorityKindEnum.ReadAcross, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, rig.Fx.Director.Id));
            AssertTrue(await rig.Reports.CanEmployeeReadAsync(reader, inside), "the team it names");
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(reader, owner), "nothing above that team");
            AssertEqual("inside", String.Join(",", (await rig.Reports.EnumerateForEmployeeAsync(reader, new ReportEnumerateRequest())).Objects.Select(r => r.Title)));
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await rig.Fx.Grants.RevokeAsync(rig.Fx.Grantor, reader.Id, item.Id)).Status);
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(reader, inside), "not after it was revoked");

            await rig.Fx.GrantAsync(reader, AuthorityKindEnum.ReadAcross, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(reader, owner), "another person's report");
            AssertEqual("inside", String.Join(",", (await rig.Reports.EnumerateForEmployeeAsync(reader, new ReportEnumerateRequest())).Objects.Select(r => r.Title)));
            Employee owned = (await rig.Fx.Db.Employees.ReadAsync(reader.Id))!;
            owned.OwnerUserId = vp.OwnerUserId;
            await rig.Fx.Db.Employees.UpdateAsync(owned, null, null);
            AssertTrue(await rig.Reports.CanEmployeeReadAsync(owned, owner), "the same owner");
            AssertEqual(2, (await rig.Reports.EnumerateForEmployeeAsync(owned, new ReportEnumerateRequest())).Objects.Count);
        }

        private static async Task AcrossAskerAsync(Rig rig)
        {
            rig.Reports.Authority = rig.Fx.Authority;
            Employee vp = await rig.OfficeAsync();
            Employee reader = (await rig.Fx.Db.Employees.ReadAsync(rig.Fx.Other.Id))!;
            reader.OwnerUserId = vp.OwnerUserId;
            await rig.Fx.Db.Employees.UpdateAsync(reader, null, null);
            await rig.Fx.GrantAsync(reader, AuthorityKindEnum.ReadAcross, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            Report owner = await rig.Reports.FileAsync(vp, new ReportFiling { Title = "for the owner" }, null, null);
            Report inside = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "inside" }, null, null);
            Report own = await rig.Reports.FileAsync(reader, new ReportFiling { Title = "its own" }, null, null);

            AuthContext wake = await TurnOfAsync(rig, reader, rig.Fx.Admin.UserId!, TurnKindEnum.Report, false);
            AssertTrue(await rig.Reports.CanReadAsync(wake, owner), "in its own work");
            AuthContext byOwner = await TurnOfAsync(rig, reader, rig.Fx.Admin.UserId!, TurnKindEnum.Message, false);
            AssertTrue(await rig.Reports.CanReadAsync(byOwner, owner), "the owner asks");
            AssertEqual(3, (await rig.Reports.EnumerateAsync(byOwner, new ReportEnumerateRequest())).Objects.Count);

            AuthContext shared = await TurnOfAsync(rig, reader, rig.Fx.Admin.UserId!, TurnKindEnum.Message, true);
            AssertFalse(await rig.Reports.CanReadAsync(shared, owner), "others read along");
            AssertTrue(await rig.Reports.CanReadAsync(shared, inside), "a report that is not for the owner");

            AuthContext member = await TurnOfAsync(rig, reader, rig.Fx.Employees.OtherA.UserId!, TurnKindEnum.Message, false);
            AssertFalse(await rig.Reports.CanReadAsync(member, owner), "a member asks for the owner's report");
            AssertFalse(await rig.Reports.CanReadAsync(member, inside), "and for one of an organization it may not talk to");
            AssertTrue(await rig.Reports.CanReadAsync(member, own), "its own report needs no authority");
            AssertEqual("its own", String.Join(",", (await rig.Reports.EnumerateAsync(member, new ReportEnumerateRequest())).Objects.Select(r => r.Title)));
        }

        private static async Task OwnerReportStaysAsync(Rig rig)
        {
            rig.Reports.Authority = rig.Fx.Authority;
            Employee vp = await rig.OfficeAsync();
            Report owner = await rig.Reports.FileAsync(vp, new ReportFiling { Title = "for the owner" }, null, null);
            Report inside = await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "inside" }, null, null);
            Employee reader = rig.Fx.Director;
            await rig.Fx.GrantAsync(reader, AuthorityKindEnum.ReadAcross, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            EmployeeMemoryService notes = new EmployeeMemoryService(rig.Fx.Db, new MemorySettings(), rig.Logging);

            // Shared conversations: a private one refuses these notes by itself, which would prove nothing here.
            AuthContext other = await TurnOfAsync(rig, reader, rig.Fx.Admin.UserId!, TurnKindEnum.Report, true);
            AssertTrue(await rig.Reports.CanReadAsync(other, inside), "a report that is not for an owner");
            AssertEqual(ReportAudienceEnum.Manager, (await rig.Reports.FileAsync(reader, new ReportFiling { Title = "usual" }, other.TurnId, null)).Audience, "changes nothing");
            Memory note = await notes.CreateAsync(other, reader.Id, new MemoryNoteRequest { Content = "The build is slow on Mondays.", MemoryScope = MemoryScopeEnum.Team });

            foreach (bool list in new[] { false, true })
            {
                AuthContext wake = await TurnOfAsync(rig, reader, rig.Fx.Admin.UserId!, TurnKindEnum.Report, true);
                if (list) AssertTrue((await rig.Reports.EnumerateAsync(wake, new ReportEnumerateRequest())).Objects.Any(r => r.Id == owner.Id), "listed");
                else AssertTrue(await rig.Reports.CanReadAsync(wake, owner), "read");
                foreach (ReportAudienceEnum? asked in new ReportAudienceEnum?[] { null, ReportAudienceEnum.Manager, ReportAudienceEnum.Chain })
                    AssertEqual(ReportAudienceEnum.Owner, (await rig.Reports.FileAsync(reader, new ReportFiling { Title = "what I saw", Audience = asked }, wake.TurnId, null)).Audience, "asked for " + asked);
                foreach (MemoryScopeEnum scope in new[] { MemoryScopeEnum.Employee, MemoryScopeEnum.Team })
                    await AssertThrowsAsync<MemoryRefusedException>(() => notes.CreateAsync(wake, reader.Id, new MemoryNoteRequest { Content = "What I saw.", MemoryScope = scope }), "no " + scope + " note");
                await AssertThrowsAsync<MemoryRefusedException>(() => notes.UpdateAsync(wake, note.Id, new MemoryNoteRequest { Content = "What I saw.", ExpectedVersion = note.Version }), "nor a change of one");
            }
        }

        private static async Task<AuthContext> TurnOfAsync(Rig rig, Employee employee, string userId, TurnKindEnum kind, bool shared)
        {
            Conversation conversation = await rig.Fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = userId, EmployeeId = employee.Id, Shared = shared });
            Turn turn = await rig.Fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = userId, EmployeeId = employee.Id, ConversationId = conversation.Id, Kind = kind });
            AuthContext run = rig.Fx.RunOf(employee);
            run.TurnId = turn.Id;
            run.ConversationId = conversation.Id;
            return run;
        }

        private static async Task BriefAsync(Rig rig)
        {
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Reports.FileAsync(rig.Fx.Director, new ReportFiling { Title = "brief", Kind = ReportKindEnum.Brief }, null, null), "not a root");
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Reports.FileAsync(rig.Fx.Vp, new ReportFiling { Title = "brief", Kind = ReportKindEnum.Brief }, null, null), "a root without an office");
            Employee vp = await rig.OfficeAsync();
            UserMaster owner = (await rig.Fx.Db.Users.ReadByIdAsync(rig.Fx.Admin.UserId!))!;
            owner.Locale = "de";
            await rig.Fx.Db.Users.UpdateAsync(owner);
            Report brief = await rig.Reports.FileAsync(vp, new ReportFiling { Title = "Your week", Kind = ReportKindEnum.Brief, Audience = ReportAudienceEnum.Manager, Metrics = new List<ReportMetric> { new ReportMetric { Name = "mine", Value = 1 } } }, null, null);
            AssertEqual(ReportAudienceEnum.Owner, brief.Audience);
            AssertEqual("de", brief.Locale);
            AssertEqual(rig.Start - ReportService.FirstBriefWindow, brief.PeriodStartUtc, "the first brief looks a day back");
            List<string> counted = brief.Metrics.Where(m => m.Counted).Select(m => m.Name).ToList();
            foreach (string name in new[] { "acts_without_asking", "waiting_decision", "waiting_problem", "waiting_notice" })
                AssertTrue(counted.Contains(name), "counted " + name + ": " + String.Join(", ", counted));
            AssertTrue(brief.Metrics.Where(m => m.Counted).All(m => !String.IsNullOrEmpty(m.Source)), "each counted figure says where it came from");
            AssertFalse(brief.Metrics.Single(m => m.Name == "mine").Counted);
            rig.Clock.Advance(TimeSpan.FromHours(3));
            Report next = await rig.Reports.FileAsync(vp, new ReportFiling { Title = "Later", Kind = ReportKindEnum.Brief }, null, null);
            AssertEqual(brief.CreatedUtc, next.PeriodStartUtc, "the next brief starts where the last one ended");
            AssertTrue(await rig.Reports.CanReadAsync(rig.Fx.Admin, brief), "the owner");
            AssertFalse(await rig.Reports.CanEmployeeReadAsync(rig.Fx.Director, brief), "no employee below");
        }

        private static async Task AnnouncedAsync(Rig rig)
        {
            List<Report> filed = new List<Report>();
            rig.Reports.OnFiled = filed.Add;
            await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "ok", Health = ReportHealthEnum.Healthy }, null, null);
            await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "on fire", Health = ReportHealthEnum.Unhealthy }, null, null);
            Employee vp = await rig.OfficeAsync();
            await rig.Reports.FileAsync(vp, new ReportFiling { Title = "brief", Kind = ReportKindEnum.Brief }, null, null);
            AssertEqual(3, filed.Count, "every report is announced to the server");
            List<string> raised = rig.Events.Raised.Select(o => o.EventName).ToList();
            AssertEqual(2, raised.Count, String.Join(", ", raised));
            AssertEqual(NotificationEventCatalog.ReportUnhealthy, raised[0]);
            AssertEqual(NotificationEventCatalog.BriefFiled, raised[1]);
        }

        private static async Task ListsAsync(Rig rig)
        {
            await rig.Reports.FileAsync(rig.Fx.Builder, new ReportFiling { Title = "builder", Kind = ReportKindEnum.Incident }, null, null);
            await rig.Reports.FileAsync(rig.Fx.Director, new ReportFiling { Title = "director" }, null, null);
            await rig.Reports.FileAsync(rig.Fx.Other, new ReportFiling { Title = "other" }, null, null);
            EnumerationResult<Report> all = await rig.Reports.EnumerateAsync(rig.Fx.Admin, new ReportEnumerateRequest { MaxResults = 10 });
            AssertEqual(3, all.Objects.Count, "a tenant admin");
            AssertEqual(rig.Fx.Director.Name, all.Objects.Single(r => r.Title == "director").EmployeeName, "a list names who filed each report");
            AssertEqual("builder", (await rig.Reports.EnumerateAsync(rig.Fx.Admin, new ReportEnumerateRequest { Kind = ReportKindEnum.Incident })).Objects.Single().Title);
            AssertTrue(all.Objects.All(r => !String.IsNullOrEmpty(r.EmployeeName) && r.EmployeeName != r.EmployeeId), "each names who filed it");
            EnumerationResult<Report> below = await rig.Reports.EnumerateAsync(rig.Fx.Admin, new ReportEnumerateRequest { BelowEmployeeId = rig.Fx.Vp.Id });
            AssertEqual(2, below.Objects.Count, "below the VP");
            AuthContext stranger = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            AssertEqual(0, (await rig.Reports.EnumerateAsync(stranger, new ReportEnumerateRequest())).Objects.Count, "a stranger");
            EnumerationResult<Report> run = await rig.Reports.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Director), new ReportEnumerateRequest());
            AssertEqual("builder, director", String.Join(", ", run.Objects.Select(r => r.Title).OrderBy(t => t, StringComparer.Ordinal)), "a run: its own and its report's");
            AssertEqual(1, (await rig.Reports.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Builder), new ReportEnumerateRequest())).Objects.Count, "a run below sees its own only");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new Rig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal SettableTimeProvider Clock { get; } = new SettableTimeProvider();

            internal DateTime Start { get; }

            internal LoggingModule Logging { get; } = new LoggingModule();

            internal RecordingNotificationEvents Events { get; } = new RecordingNotificationEvents();

            internal EmployeeInboxService Inbox { get; }

            internal ReportService Reports { get; }

            internal DeskService Desks { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                Start = Clock.GetUtcNow().UtcDateTime;
                LoggingModule logging = Logging;
                logging.Settings.EnableConsole = false;
                Inbox = new EmployeeInboxService(fx.Db, logging, Clock) { Turns = new RecordingManagementTurns(fx.Db) };
                Reports = new ReportService(fx.Db, logging, Clock) { Notifications = Events };
                Desks = new DeskService(fx.Db, logging, Clock);
            }

            internal async Task<Employee> OfficeAsync()
            {
                Employee vp = (await Fx.Db.Employees.ReadAsync(Fx.Vp.Id))!;
                vp.HasOffice = true;
                vp.OwnerUserId = Fx.Admin.UserId;
                await Fx.Db.Employees.UpdateAsync(vp, null, null);
                return vp;
            }
        }

        private sealed class OneWake : IDeskWakeReader
        {
            public Task<List<DeskWakeOutcome>> ReadLastAsync(string tenantId, string employeeId, int limit, CancellationToken token = default)
            {
                return Task.FromResult(new List<DeskWakeOutcome> { new DeskWakeOutcome { WakeId = "wak_1", Outcome = "Healthy", Summary = "All quiet", EndedUtc = new DateTime(2026, 10, 7, 11, 0, 0, DateTimeKind.Utc) } });
            }
        }
    }
}
