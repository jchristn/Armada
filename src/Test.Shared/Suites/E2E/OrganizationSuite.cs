namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The exit of Phase 3 on the scripted captain (AG-3.33): a VP of Product hires an Engineering Director and a QA Lead, the
    /// director hires three engineers on three captains, the VP retunes one on a person's word and one on evidence with a trial,
    /// the tree moves to a second Admiral, and every guard stops a violation.
    /// </summary>
    public sealed class OrganizationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Organization";
        private const int TimeoutMs = 120000;
        private const int EvidenceMissions = 3;
        private const int MaxTrialMissions = 60;
        private const string Vp = "VP of Product";
        private const string Director = "Engineering Director";
        private const string Qa = "QA Lead";
        private const string NewRules = "Write the test first, then the fix.";
        private const string TrialRules = "Read the whole issue before you start.";

        private static readonly string[] _Engineers = { "Engineer One", "Engineer Two", "Engineer Three" };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Phase 3 exit on the scripted captain (AG-3.33)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "phase_three_exit", "A VP and its director hire a team, retune it on a person's word and on evidence, move it to a second Admiral, and every guard holds", ExitAsync,
                    tags: new[] { TestTags.Positive, TestTags.EndToEnd })
            });
        }

        private static async Task ExitAsync(CancellationToken token)
        {
            using ScriptedAdmiral admiral = await ScriptedAdmiral.StartAsync("phase-three-one", s => s.Guards.RetuneEvidence.Limit = EvidenceMissions).ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(admiral.Person, "product", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            List<string> names = new List<string> { "office", "lead", "qa", "builder-1", "builder-2", "builder-3" };
            Dictionary<string, Captain> captains = new Dictionary<string, Captain>(StringComparer.Ordinal);
            foreach (string name in names) captains[name] = await admiral.AddCaptainAsync(name).ConfigureAwait(false);

            // What each question is answered with. A question is played once; any other turn, such as a note, only acknowledges.
            ConcurrentDictionary<string, ScriptedCaptainScript> answers = new ConcurrentDictionary<string, ScriptedCaptainScript>(StringComparer.Ordinal);
            foreach (string name in names)
                admiral.Organization.Play(name, run => run.IsMission ? Work(run) : Answer(answers, run));

            Employee vp = (await admiral.Person.Executives.CreateAsync(new ExecutiveCreateRequest
            {
                Name = Vp, Template = "VpOfProduct", StartingPoint = ExecutiveStartingPointEnum.Dispatch,
                Reach = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Fleet, setup.Fleet.Id) },
                Authority = new List<AuthorityGrantRequest>
                {
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.Hire, Delegable = true, HeadcountLimit = 20, Scopes = One(AuthorityScopeKindEnum.Duty) },
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChooseCaptain, Delegable = true, Scopes = One(AuthorityScopeKindEnum.Captain) },
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retune }
                }
            }).ConfigureAwait(false))!;
            Conversation conversation = (await admiral.Person.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = vp.Id, CaptainId = captains["office"].Id, Title = "Build the team" }).ConfigureAwait(false))!;

            await HireTheTeamAsync(admiral, answers, conversation, vp, captains, token).ConfigureAwait(false);
            await RetuneOnAPersonsWordAsync(admiral, answers, conversation, vp).ConfigureAwait(false);
            await RetuneOnEvidenceAsync(admiral, answers, conversation, vp, setup, captains["builder-2"], token).ConfigureAwait(false);
            await MoveToASecondAdmiralAsync(admiral, vp, setup.Fleet.Name, names).ConfigureAwait(false);
            await GuardsHoldAsync(admiral, answers, conversation, vp).ConfigureAwait(false);
            AssertTrue(admiral.Organization.Errors.IsEmpty, "scripts ran without errors: " + String.Join("; ", admiral.Organization.Errors));
        }

        // 1. The VP hires its two reports, and gives the director the work of hiring the engineers.
        private static async Task HireTheTeamAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, Employee vp, Dictionary<string, Captain> captains, CancellationToken token)
        {
            const string order = "Hire three engineers, each on a captain of its own.";
            ScriptedCaptainScript engineers = new ScriptedCaptainScript();
            for (int i = 0; i < _Engineers.Length; i++)
                engineers.Call("hire_employee", new { name = _Engineers[i], title = "Engineer", duties = new[] { "Build" }, defaultCaptainId = captains["builder-" + (i + 1)].Id, instructions = "Build what the issue asks for.", reason = "The team starts." });
            answers[order] = engineers.Then(AllAnswered).Say("Three engineers hired.");
            answers["Build me an engineering team."] = new ScriptedCaptainScript()
                .Call("hire_employee", new
                {
                    name = Director, title = Director, duties = new[] { "Manage" }, defaultCaptainId = captains["lead"].Id, reason = "Someone runs the engineers.",
                    authority = new object[]
                    {
                        new { kind = "Hire", scopes = new[] { new { kind = "Duty", value = "*" } }, headcountLimit = 10 },
                        new { kind = "ChooseCaptain", scopes = new[] { new { kind = "Captain", value = "*" } } }
                    }
                })
                .Call("hire_employee", new { name = Qa, title = Qa, duties = new[] { "Judge", "Test" }, defaultCaptainId = captains["qa"].Id, reason = "Someone checks the work." })
                .Call("assign_work", new { employee = Director, kind = "Question", title = "Hire the engineers", instructions = order })
                .Then(AllAnswered).Say("Your director is hiring.");
            await admiral.AskAsync(conversation.Id, "Build me an engineering team.", "Your director is hiring.").ConfigureAwait(false);

            DatabaseDriver db = admiral.Server.Server!.Components.Database;
            bool hired = await LiveServerSetup.WaitUntilAsync(async () => await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, _Engineers[2], token).ConfigureAwait(false) != null, TimeoutMs).ConfigureAwait(false);
            AssertTrue(hired, "the director hired the engineers: " + Calls(admiral));

            Employee director = await EmployeeAsync(admiral, Director).ConfigureAwait(false);
            Employee qa = await EmployeeAsync(admiral, Qa).ConfigureAwait(false);
            foreach (Employee report in new[] { director, qa })
            {
                AssertEqual(vp.Id, report.ParentEmployeeId, report.Name + " is under the VP");
                AssertEqual(vp.Id, report.CreatedByEmployeeId, report.Name + " was hired by the VP");
                EmployeeRevision first = await RevisionAsync(db, report).ConfigureAwait(false);
                AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, first.Origin, "a person asked for " + report.Name);
            }

            HashSet<string> used = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in _Engineers)
            {
                Employee engineer = await EmployeeAsync(admiral, name).ConfigureAwait(false);
                AssertEqual(director.Id, engineer.ParentEmployeeId, name + " is under the director");
                AssertEqual(director.Id, engineer.CreatedByEmployeeId, name + " was hired by the director");
                used.Add(engineer.DefaultCaptainId!);
            }

            AssertEqual(3, used.Count, "three engineers on three captains");
        }

        // 2. The VP shows the change, the person accepts it, and the revision links the message.
        private static async Task RetuneOnAPersonsWordAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, Employee vp)
        {
            Employee engineer = await EmployeeAsync(admiral, _Engineers[0]).ConfigureAwait(false);
            string before = engineer.CurrentRevisionId!;
            answers["Engineer One ships without tests."] = new ScriptedCaptainScript()
                .Call("preview_retune", new { employeeId = engineer.Id, instructions = NewRules }).Then(AllAnswered).Say("This is the change I would make.");
            await admiral.AskAsync(conversation.Id, "Engineer One ships without tests.", "This is the change I would make.").ConfigureAwait(false);
            AssertEqual(before, (await EmployeeAsync(admiral, _Engineers[0]).ConfigureAwait(false)).CurrentRevisionId, "showing a change changes nothing");

            string accepted = "";
            answers["Yes, make that change."] = new ScriptedCaptainScript()
                .Call("whoami")
                .CallWith("enumerate", run => new { entityType = "conversation_messages", conversationId = JsonHelper.Deserialize<EmployeeSelf>(run.LastCall.Text).ConversationId, maxResults = 25 })
                .CallWith("retune_employee", run =>
                {
                    accepted = JsonHelper.Deserialize<ConversationMessagePage>(run.LastCall.Text).Messages.Last(m => m.Role == ConversationMessageRoleEnum.User).Id;
                    return new { employeeId = engineer.Id, instructions = NewRules, confirmationMessageId = accepted, reason = "The person asked for it." };
                })
                .Then(AllAnswered).Say("Retuned Engineer One.");
            await admiral.AskAsync(conversation.Id, "Yes, make that change.", "Retuned Engineer One.").ConfigureAwait(false);

            Employee after = await EmployeeAsync(admiral, _Engineers[0]).ConfigureAwait(false);
            EmployeeRevision revision = await RevisionAsync(admiral.Server.Server!.Components.Database, after).ConfigureAwait(false);
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, revision.Origin);
            AssertEqual(vp.Id, revision.AuthorEmployeeId, "the VP wrote it");
            AssertTrue(revision.Evidence.Contains(accepted), "it links the message that accepted it");
            AssertContains(NewRules, revision.Definition.PromptTemplateContent ?? "");
        }

        // 3. On its own the VP needs finished work to cite. With it, a trial takes a share of the work, and one run proves nothing.
        private static async Task RetuneOnEvidenceAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, Employee vp, VesselSetup setup, Captain captain, CancellationToken token)
        {
            Employee engineer = await EmployeeAsync(admiral, _Engineers[1]).ConfigureAwait(false);
            string current = engineer.CurrentRevisionId!;
            Mission first = await RunMissionAsync(admiral, setup, engineer).ConfigureAwait(false);
            AssertEqual(captain.Id, first.CaptainId, "the engineer works on its own captain");
            object change = new { employeeId = engineer.Id, instructions = TrialRules, evidence = new[] { first.Id }, reason = "It missed half of the issue.", trial = new { sharePercent = 20, windowMissions = 1 } };

            answers["How is Engineer Two doing?"] = new ScriptedCaptainScript().Call("retune_employee", change).Say("Too early to say.");
            await admiral.AskAsync(conversation.Id, "How is Engineer Two doing?", "Too early to say.").ConfigureAwait(false);
            string tooEarly = LastText(admiral, "retune_employee");
            AssertContains("GuardTripped", tooEarly, "the retune guard: too little finished work");

            for (int i = 1; i < EvidenceMissions; i++) await RunMissionAsync(admiral, setup, engineer).ConfigureAwait(false);
            answers["And Engineer Two now?"] = new ScriptedCaptainScript().Call("retune_employee", change).Then(AllAnswered).Say("I am trying a change on it.");
            await admiral.AskAsync(conversation.Id, "And Engineer Two now?", "I am trying a change on it.").ConfigureAwait(false);
            RetuneTrial trial = JsonHelper.Deserialize<RetuneResult>(LastText(admiral, "retune_employee")).Trial!;
            AssertEqual(RetuneTrialStateEnum.Running, trial.State);
            EmployeeRevision draft = (await admiral.Server.Server!.Components.Database.EmployeeRevisions.ReadAsync(Constants.DefaultTenantId, trial.RevisionId, token).ConfigureAwait(false))!;
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, draft.Origin);
            AssertEqual(vp.Id, draft.AuthorEmployeeId);
            AssertTrue(draft.Evidence.Contains(first.Id), "the draft cites the mission");
            AssertEqual(current, (await EmployeeAsync(admiral, _Engineers[1]).ConfigureAwait(false)).CurrentRevisionId, "nothing changes while it is tried");

            bool tried = false;
            int under = 0;
            for (int i = 0; i < MaxTrialMissions && !tried; i++)
            {
                Mission mission = await RunMissionAsync(admiral, setup, engineer).ConfigureAwait(false);
                tried = mission.RevisionId == trial.RevisionId;
                if (!tried) under++;
                if (!tried) AssertEqual(current, mission.RevisionId, "the rest keep the revision in use");
            }

            AssertTrue(tried, "a share of the missions took the draft; " + under + " kept the revision in use");
            await admiral.Server.Server!.Components.Trials.EvaluateAsync().ConfigureAwait(false);
            RetuneTrial ended = (await admiral.Person.Retune.GetTrialAsync(trial.Id).ConfigureAwait(false))!;
            AssertEqual(RetuneTrialStateEnum.Finished, ended.State, ended.Summary);
            AssertEqual(RetuneTrialOutcomeEnum.Inconclusive, ended.Outcome, ended.Summary);
            AssertEqual(current, (await EmployeeAsync(admiral, _Engineers[1]).ConfigureAwait(false)).CurrentRevisionId, "an agent's change that proved nothing is rolled back");
        }

        // 4. The tree is written to a file and applied to another Admiral, which then writes the same file.
        private static async Task MoveToASecondAdmiralAsync(ScriptedAdmiral first, Employee vp, string fleetName, List<string> captainNames)
        {
            ManifestExport export = (await first.Person.Manifest.ExportAsync(vp.Id, "Product").ConfigureAwait(false))!;
            AssertEqual(6, export.EmployeeCount);
            AssertContains("{ kind: Fleet, value: " + fleetName + " }", export.Text, "a fleet is written by name");
            using ScriptedAdmiral second = await ScriptedAdmiral.StartAsync("phase-three-two").ConfigureAwait(false);
            AssertFalse(String.Equals(first.DataDirectory, second.DataDirectory, StringComparison.Ordinal) || String.Equals(first.Server.BaseUrl, second.Server.BaseUrl, StringComparison.Ordinal), "another Admiral with its own data directory");
            foreach (string name in captainNames) await second.AddCaptainAsync(name).ConfigureAwait(false);
            await second.Person.Fleets.CreateAsync(new Fleet { Name = fleetName }).ConfigureAwait(false);
            ManifestApplyRequest request = new ManifestApplyRequest { Manifest = export.Text, Reason = "Move the team", GrantAuthority = true };
            ManifestPlan plan = (await second.Person.Manifest.PreviewAsync(request).ConfigureAwait(false))!;
            AssertTrue(plan.Valid, String.Join(" | ", plan.Errors.Select(e => e.Line + ": " + e.Message)));
            ManifestApply apply = (await second.Person.Manifest.ApplyAsync(request).ConfigureAwait(false))!;
            AssertEqual(ManifestApplyStatusEnum.Applied, apply.Status, String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.EmployeeName + " " + s.Outcome + " " + s.Message)));

            Employee movedVp = await EmployeeAsync(second, Vp).ConfigureAwait(false);
            AssertTrue(movedVp.HasOffice, "the VP is an executive there too");
            Employee one = await EmployeeAsync(second, _Engineers[0]).ConfigureAwait(false);
            AssertEqual((await EmployeeAsync(second, Director).ConfigureAwait(false)).Id, one.ParentEmployeeId, "under the director");
            AssertContains(NewRules, (await RevisionAsync(second.Server.Server!.Components.Database, one).ConfigureAwait(false)).Definition.PromptTemplateContent ?? "", "with the retuned instructions");
            ManifestExport again = (await second.Person.Manifest.ExportAsync(movedVp.Id, "Product").ConfigureAwait(false))!;
            AssertTrue(String.Equals(export.Text, WithoutReasons(again.Text), StringComparison.Ordinal), "the second Admiral writes the same organization:\n" + again.Text);
        }

        // An authority granted from a manifest says so in its reason, which is all that differs.
        private static string WithoutReasons(string text)
        {
            return String.Join("\n", text.Split('\n').Where(l => l.Trim() != "reason: Asked for by an organization manifest."));
        }

        // 5. Each guard in turn, at a limit the team already reached.
        private static async Task GuardsHoldAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, Employee vp)
        {
            Employee director = await EmployeeAsync(admiral, Director).ConfigureAwait(false);
            Employee engineer = await EmployeeAsync(admiral, _Engineers[0]).ConfigureAwait(false);
            GuardSettings guards = admiral.Server.Settings.Guards;

            guards.TreeDepth.Limit = 2;
            await RefusedHireAsync(admiral, answers, conversation, "Too Deep", engineer.Id, GuardEnum.TreeDepth).ConfigureAwait(false);
            guards.TreeDepth.Limit = 5;
            guards.Span.Limit = 3;
            await RefusedHireAsync(admiral, answers, conversation, "Too Wide", director.Id, GuardEnum.Span).ConfigureAwait(false);
            guards.Span.Limit = 12;
            guards.Headcount.Limit = 6;
            await RequestedHireAsync(admiral, answers, conversation, vp, "Too Many", GuardEnum.Headcount).ConfigureAwait(false);
            guards.Headcount.Limit = 50;
            guards.HireRate.Limit = 2;
            await RequestedHireAsync(admiral, answers, conversation, vp, "Too Fast", GuardEnum.HireRate).ConfigureAwait(false);
            guards.HireRate.Limit = 10;
        }

        private static async Task RefusedHireAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, string name, string managerId, GuardEnum guard)
        {
            string text = await HireAsync(admiral, answers, conversation, name, managerId).ConfigureAwait(false);
            AssertContains("GuardTripped", text, name);
            await AssertTrippedAsync(admiral, name, guard).ConfigureAwait(false);
        }

        // The headcount and the hire rate ask a person: nobody is hired, and the request names the guard.
        private static async Task RequestedHireAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, Employee vp, string name, GuardEnum guard)
        {
            HireResult result = JsonHelper.Deserialize<HireResult>(await HireAsync(admiral, answers, conversation, name, vp.Id).ConfigureAwait(false));
            AssertEqual(HireOutcomeEnum.Requested, result.Outcome, result.Message);
            AssertEqual(guard, result.Guard, result.Message);
            await AssertTrippedAsync(admiral, name, guard).ConfigureAwait(false);
        }

        private static async Task<string> HireAsync(ScriptedAdmiral admiral, ConcurrentDictionary<string, ScriptedCaptainScript> answers, Conversation conversation, string name, string managerId)
        {
            string question = "Hire " + name + ".";
            string answer = "I tried to hire " + name + ".";
            answers[question] = new ScriptedCaptainScript().Call("hire_employee", new { name, duties = new[] { "Build" }, parentEmployeeId = managerId }).Say(answer);
            await admiral.AskAsync(conversation.Id, question, answer).ConfigureAwait(false);
            return LastText(admiral, "hire_employee");
        }

        private static async Task AssertTrippedAsync(ScriptedAdmiral admiral, string name, GuardEnum guard)
        {
            DatabaseDriver db = admiral.Server.Server!.Components.Database;
            Employee vp = await EmployeeAsync(admiral, Vp).ConfigureAwait(false);
            AssertTrue(await db.GuardEvents.ExistsSinceAsync(guard, vp.Id, DateTime.UtcNow.AddMinutes(-10)).ConfigureAwait(false), guard + " is recorded");
            AssertNull(await db.Employees.ReadByNameAsync(Constants.DefaultTenantId, name).ConfigureAwait(false), name + " was not hired");
        }

        private static ScriptedCaptainScript Work(ScriptedCaptainRun run)
        {
            return new ScriptedCaptainScript().CommitFile("work/" + run.CaptainName + "-" + run.LaunchNumber + ".txt", "Done.\n").SubmitResult("Built it.");
        }

        private static ScriptedCaptainScript Answer(ConcurrentDictionary<string, ScriptedCaptainScript> answers, ScriptedCaptainRun run)
        {
            foreach (string question in answers.Keys.OrderByDescending(k => run.Prompt.LastIndexOf(k, StringComparison.Ordinal)))
                if (run.Prompt.Contains(question, StringComparison.Ordinal) && answers.TryRemove(question, out ScriptedCaptainScript? script)) return script;
            return new ScriptedCaptainScript().Say("Noted.");
        }

        // A script whose calls must all be allowed says so at once, with the text of the one that was not.
        private static Task AllAnswered(ScriptedCaptainRun run)
        {
            ScriptedCaptainCall? refused = run.Calls.FirstOrDefault(c => c.IsError || c.Text.Contains("Proposed as", StringComparison.Ordinal));
            if (refused != null) throw new InvalidOperationException(refused.Tool + " was refused: " + refused.Text);
            return Task.CompletedTask;
        }

        private static string LastText(ScriptedAdmiral admiral, string tool)
        {
            return admiral.Organization.RunsOf("office").SelectMany(r => r.Calls).Last(c => c.Tool == tool).Text;
        }

        private static string Calls(ScriptedAdmiral admiral)
        {
            return String.Join(" || ", admiral.Organization.Runs.Select(r => r.CaptainName + ": " + String.Join("; ", r.Calls.Select(c => c.Tool + " " + c.Text)))) + " errors " + String.Join("; ", admiral.Organization.Errors);
        }

        private static List<AuthorityScope> One(AuthorityScopeKindEnum kind)
        {
            return new List<AuthorityScope> { new AuthorityScope(kind, AuthorityScope.Any) };
        }

        private static async Task<Employee> EmployeeAsync(ScriptedAdmiral admiral, string name)
        {
            Employee? employee = await admiral.Person.Employees.GetByNameAsync(name).ConfigureAwait(false);
            AssertNotNull(employee, name + " exists");
            return employee!;
        }

        private static async Task<EmployeeRevision> RevisionAsync(DatabaseDriver db, Employee employee)
        {
            return (await db.EmployeeRevisions.ReadAsync(Constants.DefaultTenantId, employee.CurrentRevisionId!).ConfigureAwait(false))!;
        }

        private static async Task<Mission> RunMissionAsync(ScriptedAdmiral admiral, VesselSetup setup, Employee engineer)
        {
            DispatchRequest request = new DispatchRequest { VesselId = setup.Vessel.Id, Title = "Fix an issue", Description = "Fix it and say what changed.", Employee = engineer.Id };
            Mission mission = (await admiral.Person.Missions.DispatchAsync(request).ConfigureAwait(false))!.Mission!;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await admiral.Person.Missions.GetAsync(mission.Id).ConfigureAwait(false))!;
                return mission.Status == MissionStatusEnum.Complete || mission.Status == MissionStatusEnum.LandingFailed || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.Cancelled;
            }, TimeoutMs).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Complete, mission.Status, mission.FailureReason + " " + mission.AssignmentBlocker?.Summary);
            return mission;
        }
    }
}
