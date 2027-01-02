namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Why an unfinished mission stands still and what comes next: the rules, and the field of GET /api/v1/missions/{id}.
    /// </summary>
    public sealed class MissionStandingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Services.MissionStanding";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (MissionStatusEnum status in Enum.GetValues<MissionStatusEnum>())
            {
                cases.Add(Case("status_" + status.ToString().ToLowerInvariant(), status + ": a next step when it is unfinished, none when it is finished", TestTags.Positive, _ => StatusAsync(status)));
                cases.Add(Case("after_" + status.ToString().ToLowerInvariant(), "A resting stage whose next stage is " + status + " says so and never lands", TestTags.Positive, _ => AfterAsync(status)));
            }

            cases.Add(Case("recorded", "The reason is what Armada recorded, with the key and values of a blocker", TestTags.Positive, _ => RecordedAsync()));
            cases.Add(Case("blocked", "A blocked mission names its budget or the stage it depends on", TestTags.Positive, _ => BlockedAsync()));
            cases.Add(Case("several", "Several stages after one: none can run, or the one that needs a person is named", TestTags.Positive, _ => SeveralAsync()));
            cases.Add(Case("no_rights", "A caller who may not act gets the text without a command", TestTags.Negative, _ => NoRightsAsync()));
            cases.Add(Case("read", "The single read carries the answer for a resting stage; a list and a finished mission do not", TestTags.Positive, ReadAsync));
            cases.Add(Case("ignored", "A value sent on POST or PUT is ignored and not stored", TestTags.Negative, IgnoredAsync));
            cases.Add(Case("hidden", "A caller learns nothing of a dependent mission that the caller may not read", TestTags.Negative, HiddenAsync));
            cases.Add(Case("commands_exist", "Every command that is given is one of the CLI, with its options", TestTags.Positive, _ => CommandsExistAsync()));
            cases.Add(Case("blocker_read", "The single read repeats the blocker of a pending mission, for a member without an action", TestTags.Positive, BlockerReadAsync));
            cases.Add(Case("lists", "No list and no voyage read carries the field, and reading a mission stores nothing", TestTags.Negative, ListsAsync));
            cases.Add(Case("refused_commands", "A command is given to exactly the callers whose request the server accepts", TestTags.Negative, RefusedCommandsAsync));
            cases.Add(Case("finished", "Only Complete, Failed and Cancelled count as finished", TestTags.Positive, _ => FinishedAsync()));
            cases.Add(Case("sent_back", "A mission sent back as it was read keeps no old answer: the next read is computed again", TestTags.Negative, SentBackAsync));
            cases.Add(Case("hidden_among", "Stages the caller may not read are not counted among those the caller may read", TestTags.Negative, HiddenAmongAsync));
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Why a mission stands still", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Task StatusAsync(MissionStatusEnum status)
        {
            MissionStanding? standing = MissionStandingRules.Describe(Make("msn_a", status));
            if (MissionStateMachine.IsTerminal(status))
            {
                AssertNull(standing, status + " is finished");
                return Task.CompletedTask;
            }

            AssertNotNull(standing, status + " is unfinished");
            AssertNull(standing!.Reason, status + " guesses no reason");
            AssertNull(standing.ReasonKey);
            AssertWorded(standing);
            string expected = status switch
            {
                MissionStatusEnum.Pending => "Starts when a captain takes it|",
                MissionStatusEnum.Assigned => "The captain starts it|",
                MissionStatusEnum.InProgress => "The captain works on it|",
                MissionStatusEnum.Testing => "The captain works on it|",
                MissionStatusEnum.Verifying => "The checks of the stage finish|",
                MissionStatusEnum.WorkProduced => "Land the work, if it does not land by itself|armada mission retry-landing msn_a",
                MissionStatusEnum.LandingFailed => "Retry the landing|armada mission retry-landing msn_a",
                MissionStatusEnum.PullRequestOpen => "Merge the pull request|",
                MissionStatusEnum.Review => "Approve or deny the review|armada inbox",
                MissionStatusEnum.WaitingForApproval => "It goes on after the answer; Needs You lists what you can answer|armada inbox",
                MissionStatusEnum.AwaitingAnswer => "It goes on after the answer; Needs You lists what you can answer|armada inbox",
                MissionStatusEnum.AwaitingAmendment => "It goes on after the answer; Needs You lists what you can answer|armada inbox",
                MissionStatusEnum.Blocked => "See the mission|armada mission show msn_a",
                _ => throw new InvalidOperationException("A new status needs its next step: " + status)
            };
            AssertEqual(expected, standing.NextStep + "|" + standing.Command);
            return Task.CompletedTask;
        }

        private static Task AfterAsync(MissionStatusEnum status)
        {
            MissionStanding standing = Rest(After("msn_b", status));
            AssertWorded(standing);
            string expected = status switch
            {
                MissionStatusEnum.Cancelled => "The stage after it was cancelled.|Restart that stage, or cancel this one|armada mission restart msn_b",
                MissionStatusEnum.Failed => "The stage after it failed.|Restart that stage, or cancel this one|armada mission restart msn_b",
                MissionStatusEnum.Blocked => "The stage after it is blocked.|See what blocks that stage|armada mission show msn_b",
                MissionStatusEnum.Pending => "The stage after it has not started yet.|See why that stage waits|armada mission show msn_b",
                MissionStatusEnum.LandingFailed => "The stage after it could not land.|Retry the landing of that stage|armada mission retry-landing msn_b",
                MissionStatusEnum.Review => "The stage after it waits for a review.|Approve or deny the review of that stage|armada inbox",
                MissionStatusEnum.WaitingForApproval or MissionStatusEnum.AwaitingAnswer or MissionStatusEnum.AwaitingAmendment => "The stage after it waits for an answer.|It goes on after the answer; Needs You lists what you can answer|armada inbox",
                MissionStatusEnum.PullRequestOpen => "The pull request of the stage after it is open.|Merge the pull request|",
                MissionStatusEnum.WorkProduced => "The stage after it took the work over.|See what comes after that stage|armada mission show msn_b",
                MissionStatusEnum.Complete => "The stage after it took the work over.|It completes with its voyage|",
                _ => "The stage after it is at work.|That stage finishes|"
            };
            AssertEqual(expected, Line(standing));
            AssertFalse((standing.Command ?? "").Contains("retry-landing msn_a", StringComparison.Ordinal), "the resting stage itself is not landed");
            return Task.CompletedTask;
        }

        private static Task RecordedAsync()
        {
            Mission mission = Make("msn_a", MissionStatusEnum.Pending);
            mission.FailureReason = "an older failure";
            mission.AssignmentBlocker = new MissionAssignmentBlocker
            {
                Summary = "Waits for web", SummaryKey = "Waits for {{name}}", SummaryParams = new Dictionary<string, string> { ["name"] = "web" },
                Advice = new List<AssignmentBlockerAdvice> { new AssignmentBlockerAdvice { Text = " " }, new AssignmentBlockerAdvice { Text = "Add a captain." } }
            };
            MissionStanding standing = MissionStandingRules.Describe(mission)!;
            AssertEqual("Waits for web|Add a captain.|", Line(standing));
            AssertEqual("Waits for {{name}}", standing.ReasonKey);
            AssertEqual("web", standing.ReasonParams!["name"]);
            AssertNull(standing.NextStepKey, "the advice is English only");

            mission = Make("msn_a", MissionStatusEnum.LandingFailed);
            mission.FailureReason = "Conflict in {{file}}";
            mission.FailureKind = MissionFailureKindEnum.LandingConflict;
            standing = MissionStandingRules.Describe(mission)!;
            AssertEqual("Conflict in {{file}}", standing.Reason, "as recorded");
            AssertNull(standing.ReasonKey);
            mission.FailureReason = "  ";
            standing = MissionStandingRules.Describe(mission)!;
            AssertEqual("Failure kind: LandingConflict", standing.Reason);
            AssertWorded(standing);

            mission = Make("msn_a", MissionStatusEnum.WorkProduced);
            mission.LandingHeld = true;
            AssertEqual("The landing is held until someone allows it.", MissionStandingRules.Describe(mission)!.Reason);
            AssertEqual("The stage after it was cancelled.", MissionStandingRules.Describe(mission, View(After("msn_b", MissionStatusEnum.Cancelled)))!.Reason, "a stage with a stage after it does not land");
            mission.LandingReleasedUtc = DateTime.UtcNow;
            AssertNull(MissionStandingRules.Describe(mission)!.Reason);

            mission = Make("msn_a", MissionStatusEnum.PullRequestOpen);
            mission.PrUrl = "https://example.com/pull/{{url}}";
            standing = MissionStandingRules.Describe(mission)!;
            AssertEqual("Merge the pull request: https://example.com/pull/{{url}}", standing.NextStep);
            AssertWorded(standing);
            return Task.CompletedTask;
        }

        private static Task BlockedAsync()
        {
            Mission mission = Make("msn_a", MissionStatusEnum.Blocked);
            mission.DependsOnMissionId = "msn_first";
            AssertEqual("|Restart the stage it depends on, if that one failed|armada mission show msn_first", Line(MissionStandingRules.Describe(mission)!));
            mission.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            AssertEqual("Failure kind: MaxRuntimeExceeded|Restart it with a longer stage budget|armada mission restart msn_a --stage-budget <minutes>", Line(MissionStandingRules.Describe(mission)!));

            Mission after = After("msn_b", MissionStatusEnum.Blocked);
            after.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            AssertEqual("The stage after it is blocked.|Restart that stage with a longer stage budget|armada mission restart msn_b --stage-budget <minutes>", Line(Rest(after)));
            return Task.CompletedTask;
        }

        private static Task SeveralAsync()
        {
            MissionStanding standing = Rest(After("msn_c", MissionStatusEnum.Cancelled), After("msn_b", MissionStatusEnum.Blocked));
            AssertEqual("None of the 2 stages after it can run.|Restart one of those stages, or cancel this one|armada mission restart msn_c", Line(standing));
            AssertWorded(standing);
            AssertEqual("None of the 2 stages after it can run.|See what blocks those stages|armada mission show msn_b", Line(Rest(After("msn_c", MissionStatusEnum.Blocked), After("msn_b", MissionStatusEnum.Blocked))));
            AssertEqual("The stage after it is at work.", Rest(After("msn_b", MissionStatusEnum.Cancelled), After("msn_c", MissionStatusEnum.InProgress)).Reason, "one of them runs");
            AssertEqual("armada mission retry-landing msn_d", Rest(After("msn_b", MissionStatusEnum.Complete), After("msn_c", MissionStatusEnum.InProgress), After("msn_d", MissionStatusEnum.LandingFailed)).Command, "the one that needs a person");

            Mission stranger = After("msn_b", MissionStatusEnum.Cancelled);
            stranger.DependsOnMissionId = "msn_other";
            AssertEqual("Land the work, if it does not land by itself", Rest(stranger).NextStep, "a stage after another one does not count");
            AssertFalse(MissionStandingRules.NoneCanRun(new List<Mission>()), "without stages after it a mission does not rest");
            return Task.CompletedTask;
        }

        private static Task NoRightsAsync()
        {
            MissionStandingView reader = new MissionStandingView { CanRestart = false, CanRetryLanding = false, CanReview = false, CanReadDependency = false };
            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.WorkProduced, MissionStatusEnum.LandingFailed, MissionStatusEnum.Review, MissionStatusEnum.Blocked })
            {
                Mission mission = Make("msn_a", status);
                mission.DependsOnMissionId = "msn_first";
                MissionStanding standing = MissionStandingRules.Describe(mission, reader)!;
                AssertTrue(standing.NextStep.Length > 0, status + " keeps its text");
                AssertNull(standing.Command, status + " has no command");
            }

            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Cancelled, MissionStatusEnum.Failed, MissionStatusEnum.LandingFailed, MissionStatusEnum.Review })
            {
                MissionStandingView view = new MissionStandingView { Stages = new List<Mission> { After("msn_b", status) }, CanRestart = false, CanRetryLanding = false, CanReview = false };
                MissionStanding standing = MissionStandingRules.Describe(Make("msn_a", MissionStatusEnum.WorkProduced), view)!;
                AssertTrue(standing.NextStep.Length > 0, "after " + status + " the text stays");
                AssertNull(standing.Command, "after " + status + " there is no command");
            }

            return Task.CompletedTask;
        }

        private async Task ReadAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-read").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-member", false, owner.TenantId).ConfigureAwait(false);
            using HttpClient client = owner.CreateClient(fx.BaseUrl);
            using HttpClient reader = member.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing") { TenantId = owner.TenantId, UserId = member.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission stage = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false);
            Mission after = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.Cancelled, stage.Id, token).ConfigureAwait(false);

            AssertEqual("The stage after it was cancelled.|Restart that stage, or cancel this one|armada mission restart " + after.Id, Line((await GetAsync(client, stage.Id).ConfigureAwait(false)).Standing!));
            AssertEqual("The stage after it was cancelled.|Restart that stage, or cancel this one|", Line((await GetAsync(reader, stage.Id).ConfigureAwait(false)).Standing!), "only a tenant admin may restart");
            AssertNull((await GetAsync(client, after.Id).ConfigureAwait(false)).Standing, "a finished mission");
            using HttpResponseMessage raw = await client.GetAsync("/api/v1/missions/" + after.Id, token).ConfigureAwait(false);
            AssertFalse((await raw.Content.ReadAsStringAsync(token).ConfigureAwait(false)).Contains("\"Standing\"", StringComparison.Ordinal), "absent, not null");

            foreach (MissionStatusEnum status in new[] { MissionStatusEnum.Pending, MissionStatusEnum.Failed, MissionStatusEnum.Complete })
            {
                after.Status = status;
                await db.Missions.UpdateAsync(after, token).ConfigureAwait(false);
                string expected = status == MissionStatusEnum.Pending ? "The stage after it has not started yet." : status == MissionStatusEnum.Failed ? "The stage after it failed." : "The stage after it took the work over.";
                AssertEqual(expected, (await GetAsync(client, stage.Id).ConfigureAwait(false)).Standing!.Reason);
            }

            using HttpResponseMessage list = await client.GetAsync("/api/v1/missions?voyageId=" + voyage.Id, token).ConfigureAwait(false);
            EnumerationResult<Mission> listed = await JsonHelper.DeserializeAsync<EnumerationResult<Mission>>(list).ConfigureAwait(false);
            AssertEqual(2, listed.Objects.Count);
            AssertTrue(listed.Objects.All(m => m.Standing == null), "lists do not get it");
        }

        private async Task IgnoredAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            object forged = new { Reason = "forged", NextStep = "forged", Command = "forged" };
            using HttpResponseMessage created = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "standing sent", Standing = forged }), token).ConfigureAwait(false);
            string body = await created.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Created, created.StatusCode, body);
            AssertFalse(body.Contains("forged", StringComparison.Ordinal), body);
            string id = JsonHelper.Deserialize<Mission>(body).Id;
            try
            {
                using HttpResponseMessage updated = await fx.AuthClient.PutAsync("/api/v1/missions/" + id, JsonHelper.ToJsonContent(new { Title = "standing sent again", Standing = forged }), token).ConfigureAwait(false);
                body = await updated.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.OK, updated.StatusCode, body);
                AssertFalse(body.Contains("forged", StringComparison.Ordinal), body);
                using HttpResponseMessage read = await fx.AuthClient.GetAsync("/api/v1/missions/" + id, token).ConfigureAwait(false);
                body = await read.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                AssertFalse(body.Contains("forged", StringComparison.Ordinal), body);
                AssertContains("standing sent again", body);
                AssertNull((await fx.Server.Components.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!.Standing, "not stored");
            }
            finally
            {
                using HttpResponseMessage deleted = await fx.AuthClient.DeleteAsync("/api/v1/missions/" + id, token).ConfigureAwait(false);
            }
        }

        private async Task HiddenAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-admin").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-hidden", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-stranger").ConfigureAwait(false);
            using HttpClient reader = member.CreateClient(fx.BaseUrl);
            using HttpClient tenantAdmin = admin.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing hidden") { TenantId = admin.TenantId, UserId = admin.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission alone = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false);
            string without = JsonHelper.Serialize((await GetAsync(reader, alone.Id).ConfigureAwait(false)).Standing!);

            // Another user's stage, and another tenant's.
            Mission hidden = await StoreAsync(db, admin, voyage.Id, MissionStatusEnum.Cancelled, alone.Id, token).ConfigureAwait(false);
            Mission foreign = await StoreAsync(db, stranger, voyage.Id, MissionStatusEnum.LandingFailed, alone.Id, token).ConfigureAwait(false);
            AssertEqual(without, JsonHelper.Serialize((await GetAsync(reader, alone.Id).ConfigureAwait(false)).Standing!), "the same answer as without the dependent missions");
            MissionStanding seen = (await GetAsync(tenantAdmin, alone.Id).ConfigureAwait(false)).Standing!;
            AssertEqual("armada mission restart " + hidden.Id, seen.Command, "the tenant admin sees the one of the tenant and not the other");
            AssertEqual("armada mission retry-landing " + foreign.Id, (await GetAsync(fx.AuthClient, alone.Id).ConfigureAwait(false)).Standing!.Command, "the server admin sees both");

            // A stage that waits for a mission the caller may not read is not sent there.
            Mission blocked = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.Blocked, hidden.Id, token).ConfigureAwait(false);
            AssertNull((await GetAsync(reader, blocked.Id).ConfigureAwait(false)).Standing!.Command);
            AssertEqual("armada mission show " + hidden.Id, (await GetAsync(tenantAdmin, blocked.Id).ConfigureAwait(false)).Standing!.Command);

            using HttpResponseMessage refused = await reader.GetAsync("/api/v1/missions/" + hidden.Id, token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, refused.StatusCode, "the caller really may not read it");
        }

        private static Task CommandsExistAsync()
        {
            List<Mission> missions = Enum.GetValues<MissionStatusEnum>().Select(s => Make("msn_a", s)).ToList();
            Mission overBudget = Make("msn_a", MissionStatusEnum.Blocked);
            overBudget.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
            Mission waiting = Make("msn_a", MissionStatusEnum.Blocked);
            waiting.DependsOnMissionId = "msn_first";
            missions.Add(overBudget);
            missions.Add(waiting);
            List<string> given = missions.Select(m => MissionStandingRules.Describe(m)?.Command).Where(c => c != null).Select(c => c!).ToList();
            foreach (Mission mission in missions)
            {
                mission.Id = "msn_b";
                mission.DependsOnMissionId = "msn_a";
                string? command = Rest(mission).Command;
                if (command != null) given.Add(command);
            }

            List<ApiCliCommand> known = ApiSurfaceFiles.LoadBaseline().Cli;
            foreach (string command in given.Distinct(StringComparer.Ordinal))
            {
                string[] words = command.Split(' ');
                AssertEqual("armada", words[0], command);
                string name = String.Join(" ", words.Skip(1).TakeWhile(w => !w.StartsWith("msn_", StringComparison.Ordinal) && !w.StartsWith("--", StringComparison.Ordinal)));
                ApiCliCommand? found = known.SingleOrDefault(c => c.Command == name);
                AssertNotNull(found, "the CLI has no command for: " + command);
                foreach (string option in words.Where(w => w.StartsWith("--", StringComparison.Ordinal)))
                    AssertTrue(found!.Parameters.Any(p => p.Kind == "option" && "--" + p.Name == option), "unknown option in: " + command);
            }

            foreach (string verb in new[] { "mission show", "mission restart", "mission retry-landing", "inbox", "--stage-budget" })
                AssertTrue(given.Any(c => c.Contains(verb, StringComparison.Ordinal)), "the check saw " + verb);
            return Task.CompletedTask;
        }

        private async Task BlockerReadAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-blocker").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-blocked", false, owner.TenantId).ConfigureAwait(false);
            using HttpClient reader = member.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing blocker") { TenantId = owner.TenantId, UserId = member.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission pending = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.Pending, null, token).ConfigureAwait(false);
            try
            {
                foreach (HttpClient client in new[] { reader, fx.AuthClient })
                {
                    Mission read = await GetAsync(client, pending.Id).ConfigureAwait(false);
                    AssertNotNull(read.AssignmentBlocker, "the mission has no vessel, so it has a blocker");
                    AssertTrue(!String.IsNullOrWhiteSpace(read.AssignmentBlocker!.Summary), "the blocker says why");
                    AssertEqual(read.AssignmentBlocker.Summary, read.Standing!.Reason);
                    AssertEqual(read.AssignmentBlocker.SummaryKey, read.Standing.ReasonKey);
                    AssertEqual(read.AssignmentBlocker.Advice.Select(a => a.Text).FirstOrDefault(t => !String.IsNullOrWhiteSpace(t)) ?? "Starts when a captain takes it", read.Standing.NextStep);
                    AssertNull(read.Standing.Command);
                }
            }
            finally
            {
                // A pending mission would stay in the queue of the shared server.
                await db.Missions.DeleteAsync(pending.Id, token).ConfigureAwait(false);
            }
        }

        private async Task ListsAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-lists").ConfigureAwait(false);
            using HttpClient client = owner.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing lists") { TenantId = owner.TenantId, UserId = owner.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission stage = await StoreAsync(db, owner, voyage.Id, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false);
            await StoreAsync(db, owner, voyage.Id, MissionStatusEnum.Cancelled, stage.Id, token).ConfigureAwait(false);

            string before = JsonHelper.Serialize((await db.Missions.ReadAsync(stage.Id, token).ConfigureAwait(false))!);
            AssertContains("\"Standing\"", await BodyAsync(client, "GET", "/api/v1/missions/" + stage.Id, token).ConfigureAwait(false), "the check sees the field where it is sent");
            AssertEqual(before, JsonHelper.Serialize((await db.Missions.ReadAsync(stage.Id, token).ConfigureAwait(false))!), "a read stores nothing");

            foreach (string route in new[]
            {
                "GET /api/v1/missions?voyageId=" + voyage.Id, "POST /api/v1/missions/enumerate", "GET /api/v1/missions/summaries?voyageId=" + voyage.Id,
                "POST /api/v1/missions/summaries/enumerate", "GET /api/v1/voyages/" + voyage.Id
            })
            {
                string[] parts = route.Split(' ');
                string body = await BodyAsync(client, parts[0], parts[1], token).ConfigureAwait(false);
                AssertContains(parts[1].Contains("/voyages/", StringComparison.Ordinal) ? voyage.Id : stage.Id, body, route);
                AssertFalse(body.Contains("\"Standing\"", StringComparison.Ordinal), route);
            }
        }

        private async Task RefusedCommandsAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-may").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-may-not", false, owner.TenantId).ConfigureAwait(false);
            using HttpClient client = owner.CreateClient(fx.BaseUrl);
            using HttpClient reader = member.CreateClient(fx.BaseUrl);
            foreach (string row in new[] { "WorkProduced|retry-landing", "LandingFailed|retry-landing", "Review|review/approve", "Blocked|restart" })
            {
                string[] parts = row.Split('|');
                Mission mission = await db.Missions.CreateAsync(new Mission("standing " + row, "text")
                {
                    TenantId = owner.TenantId, UserId = member.UserId, Status = Enum.Parse<MissionStatusEnum>(parts[0]),
                    FailureKind = parts[0] == "Blocked" ? MissionFailureKindEnum.MaxRuntimeExceeded : null
                }, token).ConfigureAwait(false);
                MissionStanding may = (await GetAsync(client, mission.Id).ConfigureAwait(false)).Standing!;
                MissionStanding mayNot = (await GetAsync(reader, mission.Id).ConfigureAwait(false)).Standing!;
                AssertNotNull(may.Command, row);
                AssertNull(mayNot.Command, row);
                AssertEqual(may.NextStep, mayNot.NextStep, "the text stays: " + row);
                using HttpResponseMessage refused = await reader.PostAsync("/api/v1/missions/" + mission.Id + "/" + parts[1], JsonHelper.ToJsonContent(new { }), token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, "the caller really may not: " + row);
            }
        }

        private static async Task<string> BodyAsync(HttpClient client, string method, string path, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method == "POST") request.Content = JsonHelper.ToJsonContent(new { MaxResults = 100 });
            using HttpResponseMessage response = await client.SendAsync(request, token).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, body);
            return body;
        }

        private static Task FinishedAsync()
        {
            // Named here and not asked of the state machine, so a status that becomes terminal by mistake fails.
            List<MissionStatusEnum> finished = Enum.GetValues<MissionStatusEnum>().Where(s => MissionStandingRules.Describe(Make("msn_a", s)) == null).OrderBy(s => s.ToString(), StringComparer.Ordinal).ToList();
            AssertEqual("Cancelled,Complete,Failed", String.Join(",", finished));
            return Task.CompletedTask;
        }

        private async Task SentBackAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-back").ConfigureAwait(false);
            using HttpClient client = owner.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing back") { TenantId = owner.TenantId, UserId = owner.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission stage = await StoreAsync(db, owner, voyage.Id, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false);
            Mission after = await StoreAsync(db, owner, voyage.Id, MissionStatusEnum.Failed, stage.Id, token).ConfigureAwait(false);

            Mission read = await GetAsync(client, stage.Id).ConfigureAwait(false);
            AssertEqual("The stage after it failed.", read.Standing!.Reason);
            read.Title = "sent back";
            after.Status = MissionStatusEnum.InProgress;
            await db.Missions.UpdateAsync(after, token).ConfigureAwait(false);
            using HttpResponseMessage put = await client.PutAsync("/api/v1/missions/" + stage.Id, JsonHelper.ToJsonContent(read), token).ConfigureAwait(false);
            string answer = await put.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, put.StatusCode, answer);
            AssertFalse(answer.Contains("The stage after it", StringComparison.Ordinal), answer);

            read = await GetAsync(client, stage.Id).ConfigureAwait(false);
            AssertEqual("sent back", read.Title, "the change itself was taken");
            AssertEqual("The stage after it is at work.|That stage finishes|", Line(read.Standing!));
        }

        private async Task HiddenAmongAsync(CancellationToken token)
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            DatabaseDriver db = fx.Server.Components.Database;
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-among").ConfigureAwait(false);
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "standing-among-member", false, admin.TenantId).ConfigureAwait(false);
            using HttpClient tenantAdmin = admin.CreateClient(fx.BaseUrl);
            using HttpClient reader = member.CreateClient(fx.BaseUrl);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("standing among") { TenantId = admin.TenantId, UserId = admin.UserId, Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission stage = await StoreAsync(db, member, voyage.Id, MissionStatusEnum.WorkProduced, null, token).ConfigureAwait(false);
            await StoreAsync(db, member, voyage.Id, MissionStatusEnum.Cancelled, stage.Id, token).ConfigureAwait(false);
            await StoreAsync(db, member, voyage.Id, MissionStatusEnum.Failed, stage.Id, token).ConfigureAwait(false);
            await StoreAsync(db, admin, voyage.Id, MissionStatusEnum.Cancelled, stage.Id, token).ConfigureAwait(false);

            AssertEqual("None of the 2 stages after it can run.", (await GetAsync(reader, stage.Id).ConfigureAwait(false)).Standing!.Reason, "the number gives no hidden stage away");
            AssertEqual("None of the 3 stages after it can run.", (await GetAsync(tenantAdmin, stage.Id).ConfigureAwait(false)).Standing!.Reason);
        }

        private static async Task<Mission> StoreAsync(DatabaseDriver db, E2ETenantUser owner, string voyageId, MissionStatusEnum status, string? dependsOn, CancellationToken token)
        {
            return await db.Missions.CreateAsync(new Mission("Secret title of " + status, "text") { TenantId = owner.TenantId, UserId = owner.UserId, VoyageId = voyageId, Status = status, DependsOnMissionId = dependsOn }, token).ConfigureAwait(false);
        }

        private static async Task<Mission> GetAsync(HttpClient client, string id)
        {
            using HttpResponseMessage response = await client.GetAsync("/api/v1/missions/" + id).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<Mission>(response).ConfigureAwait(false);
        }

        private static Mission Make(string id, MissionStatusEnum status)
        {
            return new Mission("Work of " + id, "text") { Id = id, Status = status };
        }

        private static Mission After(string id, MissionStatusEnum status)
        {
            Mission mission = Make(id, status);
            mission.DependsOnMissionId = "msn_a";
            return mission;
        }

        private static MissionStandingView View(params Mission[] stages)
        {
            return new MissionStandingView { Stages = stages };
        }

        private static MissionStanding Rest(params Mission[] stages)
        {
            return MissionStandingRules.Describe(Make("msn_a", MissionStatusEnum.WorkProduced), View(stages))!;
        }

        private static string Line(MissionStanding standing)
        {
            return standing.Reason + "|" + standing.NextStep + "|" + standing.Command;
        }

        // A client can word the sentences from the key and the values.
        private static void AssertWorded(MissionStanding standing)
        {
            AssertTrue(standing.NextStep.Length > 0, "a next step");
            AssertEqual(standing.NextStep, ServerMessage.Fill(standing.NextStepKey!, standing.NextStepParams ?? new Dictionary<string, string>()));
            if (standing.ReasonKey != null) AssertEqual(standing.Reason, ServerMessage.Fill(standing.ReasonKey, standing.ReasonParams ?? new Dictionary<string, string>()));
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, body, new List<string> { tag });
        }

        #endregion
    }
}
