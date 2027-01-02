namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A dock that cannot be provisioned backs off like a failed launch, names its cause in the mission's blocker, and
    /// fails the mission once the same cause repeats MaxIdenticalProvisionFailures times, instead of flapping between
    /// Assigned and Pending forever (found in 1.6.0: a battery fixture vessel placed on a Harbor that could not clone it).
    /// The count is stored: it goes on after a restart, compares the cause without its paths and ids, and is left alone by
    /// what is a wait (a Harbor that is away, a branch that is held).
    /// </summary>
    public sealed class ProvisionFailureLimitSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ProvisionFailureLimit";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("first_failure_backs_off_and_names_the_cause", "A provisioning failure sends the mission back to Pending with a LaunchFailing blocker that names the dock failure", async () =>
            {
                using Harness h = await Harness.CreateAsync(8, 1).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false), "nothing was assigned");

                Mission stored = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, stored.Status, "one failure is retried");
                MissionAssignmentBlocker blocker = (await h.Service.GetAssignmentBlockerAsync(stored).ConfigureAwait(false))!;
                AssertEqual(MissionAssignmentBlockerReasonEnum.LaunchFailing, blocker.Reason, "not reported as a free captain");
                AssertContains("Dock provisioning failed", blocker.Summary ?? "", "the blocker names the cause");
                AssertNotNull(blocker.UntilUtc, "the blocker says when Armada tries again");
                AssertEqual(0, h.Launches, "no captain started");
            }));

            cases.Add(Case("limit_of_one_fails_on_first_failure", "With MaxIdenticalProvisionFailures 1 the first provisioning failure fails the mission with an Infra reason", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 1).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false));

                Mission stored = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, stored.Status, "a repeated cause is terminal");
                AssertEqual(MissionFailureKindEnum.Infra, stored.FailureKind, "classified as infrastructure, not the model");
                AssertContains("Dock provisioning failed", stored.FailureReason ?? "", "the reason is the provisioning error");
                AssertContains("1 time(s) in a row", stored.FailureReason ?? "", "the reason says it repeated");
                AssertNull(stored.CaptainId, "the captain is released");
                Captain captain = (await h.Db.Captains.ReadAsync(h.Captains[0].Id).ConfigureAwait(false))!;
                AssertEqual(0, captain.ActiveMissionCount, "the captain slot is free again");
            }));

            cases.Add(Case("same_cause_twice_fails_at_limit_two", "With MaxIdenticalProvisionFailures 2 the second identical failure, on an untried captain, fails the mission", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(h.Mission, h.Vessel).ConfigureAwait(false));
                Mission afterFirst = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, afterFirst.Status, "first failure is retried");

                // Another idle captain that has not failed may try at once despite the backoff; the cause is the same.
                AssertFalse(await h.Service.TryAssignAsync(afterFirst, h.Vessel).ConfigureAwait(false));
                Mission afterSecond = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Failed, afterSecond.Status, "the second identical failure is terminal");
                AssertContains("2 time(s) in a row", afterSecond.FailureReason ?? "");
            }));

            cases.Add(Case("zero_disables_the_limit", "MaxIdenticalProvisionFailures 0 keeps retrying", async () =>
            {
                using Harness h = await Harness.CreateAsync(0, 3).ConfigureAwait(false);
                for (int i = 0; i < 3; i++)
                {
                    Mission current = (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!;
                    AssertFalse(await h.Service.TryAssignAsync(current, h.Vessel).ConfigureAwait(false));
                }

                AssertEqual(MissionStatusEnum.Pending, (await h.Db.Missions.ReadAsync(h.Mission.Id).ConfigureAwait(false))!.Status);
            }));

            cases.Add(Case("setting_is_clamped", "MaxIdenticalProvisionFailures defaults to 8 and is clamped to [0, 100]", () =>
            {
                ArmadaSettings settings = new ArmadaSettings();
                AssertEqual(8, settings.MaxIdenticalProvisionFailures, "default");
                settings.MaxIdenticalProvisionFailures = -3;
                AssertEqual(0, settings.MaxIdenticalProvisionFailures, "lower bound");
                settings.MaxIdenticalProvisionFailures = 1000;
                AssertEqual(100, settings.MaxIdenticalProvisionFailures, "upper bound");
                return Task.CompletedTask;
            }));

            cases.Add(Case("count_survives_a_restart", "The count goes on in a new service over the same database, so restarts do not keep a mission from its limit", async () =>
            {
                using Harness h = await Harness.CreateAsync(3, 3).ConfigureAwait(false);
                for (int i = 1; i <= 3; i++)
                {
                    AssertEqual(i < 3 ? MissionStatusEnum.Pending : MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "after failure " + i);
                    await h.RestartAsync().ConfigureAwait(false);
                }

                AssertContains("3 time(s) in a row", (await h.ReadAsync().ConfigureAwait(false)).FailureReason ?? "");
            }));

            cases.Add(Case("limit_clears_the_stored_count", "A mission that failed at the limit and is queued again starts with a new count, also after a restart", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 4).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                Mission failed = await h.FailAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, failed.Status);
                await h.RestartAsync().ConfigureAwait(false);
                failed.Status = MissionStatusEnum.Pending;
                failed.FailureReason = null;
                failed.FailureKind = null;
                failed.CompletedUtc = null;
                await h.Db.Missions.UpdateAsync(failed).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "one failure of the new run");
            }));

            cases.Add(Case("paths_and_ids_do_not_matter", "Two messages that differ only in the path of the holder are the same failure, and the reason keeps the last real path", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                h.Git.Refusal = () => new InvalidOperationException("fatal: cannot lock ref, worktree /data/docks/app/msn_aaaaaaaa_bbbbbbbb_dck_cccccccc_dddddddd has it");
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                h.Git.Refusal = () => new InvalidOperationException("fatal: cannot lock ref, worktree /data/docks/app/msn_eeeeeeee_ffffffff_dck_gggggggg_hhhhhhhh has it");
                Mission second = await h.FailAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Failed, second.Status, "the same failure with another path");
                AssertContains("dck_gggggggg_hhhhhhhh", second.FailureReason ?? "", "the reason is not the normalized text");
            }));

            cases.Add(Case("another_cause_starts_again", "A failure with another cause starts a new count", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 4).ConfigureAwait(false);
                foreach (string cause in new[] { "no space left on device", "permission denied", "no space left on device" })
                {
                    h.Git.Refusal = () => new InvalidOperationException(cause);
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, cause);
                    await h.RestartAsync().ConfigureAwait(false);
                }

                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "twice in a row");
            }));

            cases.Add(Case("a_dock_clears_the_count", "A dock that was made clears the stored count, also when the launch after it fails and the Admiral restarts", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 4).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                h.Git.Refusal = null;
                h.LaunchError = new InvalidOperationException("the agent did not start");
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                AssertEqual(1, h.Launches, "the dock was made and the launch was tried");
                await h.RestartAsync().ConfigureAwait(false);
                AssertContains("the agent did not start", (await h.Service.GetAssignmentBlockerAsync(await h.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false))?.Summary ?? "", "the launch failure itself is kept");
                h.Git.Refusal = Harness.DiskFull;
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "the first failure since the dock");
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second");
            }));

            cases.Add(Case("row_of_an_older_version_loads", "A launch failure stored before the count was kept there still loads, and its failures do not count toward the limit", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                await h.Db.RecoveryState.UpsertAsync(new RecoveryStateEntry
                {
                    Kind = RecoveryStateKinds.LaunchFailure,
                    Key = h.Mission.Id,
                    PayloadJson = "{\"count\":5,\"reason\":\"Dock provisioning failed at WorktreeCreate: no space left on device.\",\"lastUtc\":\"2026-01-01T00:00:00Z\",\"nextAttemptUtc\":\"2026-01-01T00:05:00Z\",\"failedCaptainIds\":[]}",
                    ExpiresUtc = DateTime.UtcNow.AddDays(1),
                    LastUpdateUtc = DateTime.UtcNow
                }).ConfigureAwait(false);
                await h.RestartAsync().ConfigureAwait(false);
                AssertContains("failed 5 times", (await h.Service.GetAssignmentBlockerAsync(h.Mission).ConfigureAwait(false))?.Summary ?? "", "the old row is read");
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "the first counted failure");
                AssertContains("failed 6 times", (await h.Service.GetAssignmentBlockerAsync(await h.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false))?.Summary ?? "", "the backoff goes on from the old row");
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second");
            }));

            cases.Add(Case("harbor_away_neither_counts_nor_resets", "A Harbor that is not connected between two failures on it leaves the count as it was, and alone never fails the mission", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 6).ConfigureAwait(false);
                using BlackBoxRuntime box = BlackBoxTestKit.Runtime(h.Db, h.Settings);
                h.BlackBox = box.Capture;
                using (await h.ConnectHarborAsync().ConfigureAwait(false))
                    AssertContains("could not create a dock", await h.FailOnceAsync().ConfigureAwait(false), "the connected Harbor answers with a failure");
                for (int i = 0; i < 3; i++)
                {
                    AssertContains("not connected", await h.FailOnceAsync().ConfigureAwait(false), "the Harbor is away");
                    if (i == 1) await h.RestartAsync().ConfigureAwait(false);
                }

                long entries = (await h.Db.BlackBoxEntries.EnumerateByMissionAsync(h.Mission.Id, null, new EnumerationQuery { MaxResults = 50 }).ConfigureAwait(false)).TotalRecords;
                AssertEqual(2L, entries, "one black box entry for each cause, not one for each attempt");
                using (await h.ConnectHarborAsync().ConfigureAwait(false))
                {
                    Mission mission = await h.FailAsync().ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Failed, mission.Status, "the second failure on the Harbor reaches the limit of 2");
                    AssertContains("2 time(s) in a row", mission.FailureReason ?? "");
                }
            }));

            cases.Add(Case("harbor_lost_during_the_request", "A Harbor whose link drops while it makes the dock is away too: with a limit of 1 the mission is not failed", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 2).ConfigureAwait(false);
                using ManualResetEventSlim asked = new ManualResetEventSlim(false);
                using ManualResetEventSlim answer = new ManualResetEventSlim(false);
                using InProcessHarbor harbor = await h.ConnectHarborAsync(() =>
                {
                    asked.Set();
                    answer.Wait(TimeSpan.FromSeconds(30));
                }).ConfigureAwait(false);
                Task<Mission> attempt = Task.Run(() => h.FailAsync());
                AssertTrue(await Task.Run(() => asked.Wait(TimeSpan.FromSeconds(30))).ConfigureAwait(false), "the Harbor was asked for the dock");
                Task drop = Task.Run(() => harbor.DisconnectAsync());
                Mission mission = await attempt.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                answer.Set();
                await drop.ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, mission.Status);
                AssertContains("disconnected", (await h.Service.GetAssignmentBlockerAsync(mission).ConfigureAwait(false))?.Summary ?? "", "the link dropped during the request");
            }));

            cases.Add(Case("held_branch_never_fails", "A branch that is held is a wait on every attempt, whatever its holder, and never ends in this failure", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 2, "armada/held").ConfigureAwait(false);
                for (int i = 0; i < 4; i++)
                {
                    string holder = "/data/docks/app/holder-" + i;
                    h.Git.Refusal = () => Harness.Held(holder);
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "attempt " + (i + 1));
                    MissionAssignmentBlocker blocker = (await h.Service.GetAssignmentBlockerAsync(await h.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false))!;
                    AssertEqual(MissionAssignmentBlockerReasonEnum.BranchHeld, blocker.Reason);
                }

                AssertEqual(4, h.Git.Requests, "git refused the branch each time");
                AssertEqual(0, (await h.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.LaunchFailure).ConfigureAwait(false)).Count, "nothing is counted");
            }));

            cases.Add(Case("held_branch_keeps_the_count", "A wait for a held branch between two failures does not count and does not hide them from the limit, and the mission shows the wait and no backoff", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2, "armada/held").ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                h.Git.Refusal = () => Harness.Held("/data/docks/app/holder");
                for (int i = 0; i < 2; i++) AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                await h.RestartAsync().ConfigureAwait(false);
                MissionAssignmentBlocker? blocker = await h.Service.GetAssignmentBlockerAsync(await h.ReadAsync().ConfigureAwait(false)).ConfigureAwait(false);
                AssertTrue(blocker?.Reason != MissionAssignmentBlockerReasonEnum.LaunchFailing, "a kept count is no backoff");
                h.Git.Refusal = Harness.DiskFull;
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second failure reaches the limit of 2");
            }));

            foreach (bool restart in new[] { false, true })
            {
                cases.Add(Case("long_branch_wait_keeps_count_" + (restart ? "after_restart" : "without_restart"), "A two-day branch wait preserves the provisioning count " + (restart ? "across a restart" : "in the same service"), async () =>
                {
                    using Harness h = await Harness.CreateAsync(2, 2, "armada/held").ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                    h.Git.Refusal = () => Harness.Held("/data/docks/app/holder");
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                    MissionLaunchFailure kept = (await h.StoredAsync().ConfigureAwait(false))!;
                    AssertEqual(1, kept.IdenticalProvisionFailures, "the wait keeps the first failure");
                    AssertEqual(0, kept.Count, "the wait imposes no launch backoff");

                    // Age the actual production expiry by two days instead of waiting two wall-clock days.
                    // A count stored without a short expiry will remain live after this adjustment.
                    RecoveryStateEntry row = (await h.Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, h.Mission.Id).ConfigureAwait(false))!;
                    row.ExpiresUtc = row.ExpiresUtc.AddDays(-2);
                    row.LastUpdateUtc = row.LastUpdateUtc.AddDays(-2);
                    await h.Db.RecoveryState.UpsertAsync(row).ConfigureAwait(false);
                    if (restart) await h.RestartAsync().ConfigureAwait(false);

                    h.Git.Refusal = Harness.DiskFull;
                    Mission second = await h.FailAsync().ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Failed, second.Status, "the second identical failure still reaches the limit after the long wait");
                    AssertContains("2 time(s) in a row", second.FailureReason ?? "");
                }));
            }

            foreach (bool restart in new[] { false, true })
            {
                cases.Add(Case("year_long_branch_wait_" + (restart ? "starts_again_after_restart" : "keeps_count_without_restart"), "A still-pending mission whose count nothing saved for 366 days " + (restart ? "starts to count again after a restart, the accepted limit of 365 days" : "keeps the count in the same service"), async () =>
                {
                    using Harness h = await Harness.CreateAsync(2, 2, "armada/held").ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                    h.Git.Refusal = () => Harness.Held("/data/docks/app/holder");
                    AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                    MissionLaunchFailure kept = (await h.StoredAsync().ConfigureAwait(false))!;
                    AssertEqual(1, kept.IdenticalProvisionFailures, "the wait keeps the first failure");
                    AssertEqual(0, kept.Count, "the wait imposes no launch backoff");

                    // Age the production expiry, without declaring the still-pending mission abandoned.
                    RecoveryStateEntry row = (await h.Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, h.Mission.Id).ConfigureAwait(false))!;
                    row.ExpiresUtc = row.ExpiresUtc.AddDays(-366);
                    row.LastUpdateUtc = row.LastUpdateUtc.AddDays(-366);
                    await h.Db.RecoveryState.UpsertAsync(row).ConfigureAwait(false);
                    if (restart) await h.RestartAsync().ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Pending, (await h.ReadAsync().ConfigureAwait(false)).Status, "the mission is still waiting");
                    AssertEqual(0, h.Launches, "no successful provisioning or launch ended the count");

                    h.Git.Refusal = Harness.DiskFull;
                    Mission second = await h.FailAsync().ConfigureAwait(false);
                    if (restart)
                    {
                        // The stored count is kept for 365 days after its last save, so this failure is the first again.
                        AssertEqual(MissionStatusEnum.Pending, second.Status, "the failure before the wait is forgotten");
                        AssertEqual(1, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "the count starts again");
                        second = await h.FailAsync().ConfigureAwait(false);
                    }

                    AssertEqual(MissionStatusEnum.Failed, second.Status, "the second identical failure that is counted reaches the limit");
                    AssertContains("2 time(s) in a row", second.FailureReason ?? "");
                }));
            }

            cases.Add(Case("long_wait_keeps_count_without_old_backoff", "A restart two days after a failure keeps the provisioning count and forgets the failed launches and their backoff", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                MissionLaunchFailure stored = (await h.StoredAsync().ConfigureAwait(false))!;
                AssertEqual(1, stored.Count, "the failure imposes a backoff");
                await h.RestartAsync().ConfigureAwait(false);
                AssertEqual(MissionAssignmentBlockerReasonEnum.LaunchFailing, (await h.BlockerAsync().ConfigureAwait(false))?.Reason, "a restart at once keeps the backoff");

                // The same row, as it is two days later.
                RecoveryStateEntry row = (await h.Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, h.Mission.Id).ConfigureAwait(false))!;
                stored.LastUtc = stored.LastUtc.AddDays(-2);
                stored.NextAttemptUtc = stored.NextAttemptUtc.AddDays(-2);
                await new RecoveryStateStore(h.Db).SaveAsync(row.Kind, row.Key, stored, row.ExpiresUtc.AddDays(-2)).ConfigureAwait(false);
                await h.RestartAsync().ConfigureAwait(false);
                AssertTrue((await h.BlockerAsync().ConfigureAwait(false))?.Reason != MissionAssignmentBlockerReasonEnum.LaunchFailing, "the old backoff is forgotten");
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second failure reaches the limit of 2");
            }));

            cases.Add(Case("long_harbor_absence_keeps_the_count", "A Harbor that is away for a month, with a restart in it, neither ends nor raises the count of the failures on it", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 4).ConfigureAwait(false);
                using (await h.ConnectHarborAsync().ConfigureAwait(false))
                    AssertContains("could not create a dock", await h.FailOnceAsync().ConfigureAwait(false), "the connected Harbor answers with a failure");
                AssertContains("not connected", await h.FailOnceAsync().ConfigureAwait(false), "the Harbor is away");
                await h.RestartAfterAsync(30).ConfigureAwait(false);
                AssertContains("not connected", await h.FailOnceAsync().ConfigureAwait(false), "the Harbor is still away");
                AssertEqual(1, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "only the answer of the Harbor is counted");
                using (await h.ConnectHarborAsync().ConfigureAwait(false))
                    AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second failure on the Harbor reaches the limit of 2");
            }));

            cases.Add(Case("each_wait_renews_the_retention", "Two waits of 200 days with a held branch between them keep the count, because every save starts its retention again", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2, "armada/held").ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                await h.RestartAfterAsync(200).ConfigureAwait(false);
                h.Git.Refusal = () => Harness.Held("/data/docks/app/holder");
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status);
                await h.RestartAfterAsync(200).ConfigureAwait(false);
                h.Git.Refusal = Harness.DiskFull;
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second failure reaches the limit of 2");
            }));

            cases.Add(Case("abandoned_count_is_removed", "A count that nothing saved for more than a year is removed at the next start, so rows of missions that never run again do not pile up", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 2).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                await h.RestartAfterAsync(366).ConfigureAwait(false);
                AssertNull(await h.Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, h.Mission.Id).ConfigureAwait(false), "the row is gone");
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "the count starts again");
            }));

            cases.Add(Case("cleared_count_ends_the_long_retention", "Once a dock is made, the row only holds the failed launch and expires a day after its backoff again", async () =>
            {
                using Harness h = await Harness.CreateAsync(3, 3).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                h.Git.Refusal = null;
                h.LaunchError = new InvalidOperationException("the agent did not start");
                await h.FailAsync().ConfigureAwait(false);
                MissionLaunchFailure stored = (await h.StoredAsync().ConfigureAwait(false))!;
                AssertEqual(0, stored.IdenticalProvisionFailures, "the dock ended the count");
                AssertEqual(2, stored.Count, "both failed launches are kept");
                RecoveryStateEntry row = (await h.Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, h.Mission.Id).ConfigureAwait(false))!;
                AssertTrue(row.ExpiresUtc < DateTime.UtcNow.AddDays(2), "expires " + row.ExpiresUtc.ToString("O"));
            }));

            cases.Add(Case("setting_is_read_from_json", "MaxIdenticalProvisionFailures in a settings file: omitted keeps 8, explicit values win, values out of range are clamped, and null or text is refused", () =>
            {
                AssertEqual(8, JsonSerializer.Deserialize<ArmadaSettings>("{}")!.MaxIdenticalProvisionFailures, "omitted");
                AssertEqual(0, ReadLimit("0"), "an explicit 0 is not taken for the default");
                AssertEqual(3, ReadLimit("3"), "explicit");
                AssertEqual(0, ReadLimit("-1"), "below the range");
                AssertEqual(100, ReadLimit("101"), "above the range");
                foreach (string refused in new[] { "null", "\"\"", "\"  \"" }) AssertThrows<JsonException>(() => ReadLimit(refused), refused);
                return Task.CompletedTask;
            }));

            cases.Add(Case("default_limit_is_reached_across_restarts", "With the default limit, eight failures with a restart after each and another holder path in each message fail the mission at the eighth, not before", async () =>
            {
                using Harness h = await Harness.CreateAsync(new ArmadaSettings().MaxIdenticalProvisionFailures, 8).ConfigureAwait(false);
                string[] holders = new[] { "/data/docks/app/msn_aaaaaaaa_bbbbbbbb_dck_cccccccc_dddddddd", "/srv/b", "C:\\docks\\app\\c", "C:/docks/app/d", "/data/docks/app/e.1", "/data/docks/app/f-2", "/g/h/i/j/k", "/data/docks/app/l_m" };
                for (int i = 1; i <= 8; i++)
                {
                    string holder = holders[i - 1];
                    h.Git.Refusal = () => Harness.Held(holder);
                    AssertEqual(i < 8 ? MissionStatusEnum.Pending : MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "after failure " + i);
                    if (i < 8) AssertEqual(i, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "stored after failure " + i);
                    await h.RestartAsync().ConfigureAwait(false);
                }

                AssertContains("8 time(s) in a row", (await h.ReadAsync().ConfigureAwait(false)).FailureReason ?? "");
            }));

            cases.Add(Case("started_mission_leaves_no_count", "A mission that starts after a failure leaves no stored count, and a failure of another mission is not added to it", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 3).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                AssertEqual(1, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "counted before the start");
                Mission other = await h.Db.Missions.CreateAsync(new Mission("other mission") { VesselId = h.Vessel.Id }).ConfigureAwait(false);
                AssertFalse(await h.Service.TryAssignAsync(other, h.Vessel).ConfigureAwait(false), "the other mission fails once");
                AssertEqual(MissionStatusEnum.Pending, (await h.Db.Missions.ReadAsync(other.Id).ConfigureAwait(false))!.Status, "each mission has its own count");

                h.Git.Refusal = null;
                AssertTrue(await h.Service.TryAssignAsync(await h.ReadAsync().ConfigureAwait(false), h.Vessel).ConfigureAwait(false), "the mission starts");
                AssertEqual(1, h.Launches);
                AssertNull(await h.StoredAsync().ConfigureAwait(false), "nothing is left in the store");
            }));

            cases.Add(Case("unreadable_row_starts_again", "A stored launch failure that cannot be read does not stop the start of the Admiral, and the count starts at 1", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 3).ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                RecoveryStateEntry row = (await h.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.LaunchFailure).ConfigureAwait(false))[0];
                row.PayloadJson = "{\"identicalProvisionFailures\":\"many\"}";
                await h.Db.RecoveryState.UpsertAsync(row).ConfigureAwait(false);
                await h.RestartAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, (await h.FailAsync().ConfigureAwait(false)).Status, "the first failure since");
                AssertEqual(1, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "the bad row is replaced");
            }));

            cases.Add(Case("harbor_link_replaced_during_the_request", "A Harbor that links again while it makes the dock gave no answer: with a limit of 1 the mission is not failed", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 2).ConfigureAwait(false);
                using ManualResetEventSlim asked = new ManualResetEventSlim(false);
                using ManualResetEventSlim answer = new ManualResetEventSlim(false);
                using InProcessHarbor first = await h.ConnectHarborAsync(() =>
                {
                    asked.Set();
                    answer.Wait(TimeSpan.FromSeconds(30));
                }).ConfigureAwait(false);
                try
                {
                    Task<Mission> attempt = Task.Run(() => h.FailAsync());
                    AssertTrue(await Task.Run(() => asked.Wait(TimeSpan.FromSeconds(30))).ConfigureAwait(false), "the Harbor was asked for the dock");
                    using InProcessHarbor second = await h.ConnectHarborAsync().ConfigureAwait(false);
                    Mission mission = await attempt.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                    AssertEqual(MissionStatusEnum.Pending, mission.Status, "a replaced link is a wait");
                    AssertEqual(0, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "and is not counted");
                    AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the new link answers, so its failure counts");
                }
                finally
                {
                    answer.Set();
                }
            }));

            foreach (int limit in new[] { 1, 3 })
            {
                cases.Add(Case("shutdown_is_not_counted_limit_" + limit, "A shutdown while git makes the worktree is no provisioning failure: the mission waits, the stored count stays, and the next failure reaches the limit of " + limit, async () =>
                {
                    // Git that is stopped reports the cancellation, or the error of a process that was killed.
                    foreach (Exception stopped in new Exception[] { new OperationCanceledException(), new InvalidOperationException("git worktree add exited with code 143") })
                    {
                        using Harness h = await Harness.CreateAsync(limit, limit + 1).ConfigureAwait(false);
                        for (int i = 1; i < limit; i++) await h.FailAsync().ConfigureAwait(false);
                        using CancellationTokenSource shutdown = new CancellationTokenSource();
                        h.Git.Refusal = () =>
                        {
                            shutdown.Cancel();
                            return stopped;
                        };
                        await h.ShutDownDuringLaunchAsync(shutdown, () => Task.CompletedTask).ConfigureAwait(false);
                        AssertEqual(limit, h.Git.Requests, "git was making the worktree");
                        AssertEqual(limit - 1, (await h.StoredAsync().ConfigureAwait(false))?.IdenticalProvisionFailures ?? 0, "the stored count is unchanged after " + stopped.GetType().Name);
                        AssertEqual(limit - 1, (await h.StoredAsync().ConfigureAwait(false))?.Count ?? 0, "no backoff is added");

                        await h.RestartAsync().ConfigureAwait(false);
                        h.Git.Refusal = Harness.DiskFull;
                        Mission failed = await h.FailAsync().ConfigureAwait(false);
                        AssertEqual(MissionStatusEnum.Failed, failed.Status, "the next identical failure reaches the limit");
                        AssertContains("no space left on device", failed.FailureReason ?? "");
                        AssertContains(limit + " time(s) in a row", failed.FailureReason ?? "");
                    }
                }));
            }

            cases.Add(Case("shutdown_during_a_harbor_request", "A shutdown while a Harbor makes the dock is no provisioning failure either, with a limit of 1", async () =>
            {
                using Harness h = await Harness.CreateAsync(1, 2).ConfigureAwait(false);
                using ManualResetEventSlim asked = new ManualResetEventSlim(false);
                using ManualResetEventSlim answer = new ManualResetEventSlim(false);
                using CancellationTokenSource shutdown = new CancellationTokenSource();
                using InProcessHarbor harbor = await h.ConnectHarborAsync(() =>
                {
                    asked.Set();
                    answer.Wait(TimeSpan.FromSeconds(30));
                }).ConfigureAwait(false);
                try
                {
                    await h.ShutDownDuringLaunchAsync(shutdown, async () =>
                    {
                        AssertTrue(await Task.Run(() => asked.Wait(TimeSpan.FromSeconds(30))).ConfigureAwait(false), "the Harbor was asked for the dock");
                        shutdown.Cancel();
                    }).ConfigureAwait(false);
                    AssertNull(await h.StoredAsync().ConfigureAwait(false), "nothing is counted");
                }
                finally
                {
                    answer.Set();
                }
            }));

            cases.Add(Case("cancelled_attempt_leaves_no_trace", "An attempt whose caller cancels it is not counted either: the caller gets the cancellation, no black box entry is written, and the same service counts the next failure as the second", async () =>
            {
                using Harness h = await Harness.CreateAsync(3, 4).ConfigureAwait(false);
                using BlackBoxRuntime box = BlackBoxTestKit.Runtime(h.Db, h.Settings);
                h.BlackBox = box.Capture;
                await h.FailAsync().ConfigureAwait(false);
                AssertEqual(1L, await h.BlackBoxEntriesAsync().ConfigureAwait(false), "a counted failure is captured");

                await h.CancelDuringAttemptAsync(() => new InvalidOperationException("git worktree add exited with code 143")).ConfigureAwait(false);
                AssertEqual(1L, await h.BlackBoxEntriesAsync().ConfigureAwait(false), "the cancelled attempt is not captured");

                await h.FailAsync().ConfigureAwait(false);
                AssertEqual(2, (await h.StoredAsync().ConfigureAwait(false))!.IdenticalProvisionFailures, "the next failure is the second in a row");
                AssertEqual(1L, await h.BlackBoxEntriesAsync().ConfigureAwait(false), "and no new cause");
            }));

            cases.Add(Case("cancelled_attempt_on_a_held_branch", "A cancellation while git refuses a held branch gives the mission back with its count and its branch", async () =>
            {
                using Harness h = await Harness.CreateAsync(2, 3, "armada/held").ConfigureAwait(false);
                await h.FailAsync().ConfigureAwait(false);
                await h.CancelDuringAttemptAsync(() => Harness.Held("/data/docks/app/holder")).ConfigureAwait(false);
                AssertEqual("armada/held", (await h.ReadAsync().ConfigureAwait(false)).BranchName, "the branch is kept");
                await h.RestartAsync().ConfigureAwait(false);
                h.Git.Refusal = Harness.DiskFull;
                AssertEqual(MissionStatusEnum.Failed, (await h.FailAsync().ConfigureAwait(false)).Status, "the second failure reaches the limit of 2");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Dock Provisioning Failure Limit", cases: cases);
        }

        private static int ReadLimit(string json) => JsonSerializer.Deserialize<ArmadaSettings>("{\"MaxIdenticalProvisionFailures\":" + json + "}")!.MaxIdenticalProvisionFailures;

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: _ => body());
        }

        private sealed class Harness : IDisposable
        {
            internal TestDatabase Fixture { get; private set; } = null!;
            internal DatabaseDriver Db => Fixture.Driver;
            internal ArmadaSettings Settings { get; private set; } = null!;
            internal MissionService Service { get; private set; } = null!;
            internal Vessel Vessel { get; private set; } = null!;
            internal Mission Mission { get; private set; } = null!;
            internal List<Captain> Captains { get; } = new List<Captain>();
            internal int Launches { get; private set; }
            internal Exception? LaunchError { get; set; }
            internal ScriptedGit Git { get; } = new ScriptedGit { Refusal = DiskFull };
            internal IBlackBoxCapture? BlackBox
            {
                get => _BlackBox;
                set { _BlackBox = value; Service.BlackBox = value; }
            }

            private const string _HarborId = "hbr_provision_limit";
            private readonly LoggingModule _Log = LocalLogging.Create();
            private HarborConnectionManager _Manager = null!;
            private IBlackBoxCapture? _BlackBox;
            private bool _OnHarbor;

            internal static Exception DiskFull() => new InvalidOperationException("no space left on device");

            internal static Exception Held(string path) => new InvalidOperationException("fatal: 'armada/held' is already used by worktree at '" + path + "'");

            internal static async Task<Harness> CreateAsync(int limit, int captainCount, string? branch = null)
            {
                Harness h = new Harness();
                h.Fixture = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                h.Settings = new ArmadaSettings
                {
                    DataDirectory = TestTemp.NewDirectory("provision_limit_data"),
                    DocksDirectory = TestTemp.NewDirectory("provision_limit_docks"),
                    ReposDirectory = TestTemp.NewDirectory("provision_limit_repos"),
                    MaxIdenticalProvisionFailures = limit
                };
                h._Manager = new HarborConnectionManager(new HarborService(h.Db, h._Log), h._Log, null);
                h.Service = h.NewService();
                // No repository is there, so a Harbor that is asked for a dock of this vessel answers with a failure.
                h.Vessel = await h.Db.Vessels.CreateAsync(new Vessel("provision-limit", Path.Combine(h.Settings.DataDirectory, "no-such-repository"))).ConfigureAwait(false);
                for (int i = 0; i < captainCount; i++)
                    h.Captains.Add(await h.Db.Captains.CreateAsync(new Captain("provision-limit-" + i)).ConfigureAwait(false));
                h.Mission = await h.Db.Missions.CreateAsync(new Mission("provision limit") { VesselId = h.Vessel.Id, BranchName = branch }).ConfigureAwait(false);
                h.Mission = await h.ReadAsync().ConfigureAwait(false);
                return h;
            }

            internal async Task<Mission> ReadAsync() => (await Db.Missions.ReadAsync(Mission.Id).ConfigureAwait(false))!;

            internal async Task<MissionAssignmentBlocker?> BlockerAsync() => await Service.GetAssignmentBlockerAsync(await ReadAsync().ConfigureAwait(false)).ConfigureAwait(false);

            // What is stored for the mission, read past the service. Null when there is no row.
            internal async Task<MissionLaunchFailure?> StoredAsync()
            {
                Dictionary<string, MissionLaunchFailure> rows = await new RecoveryStateStore(Db, _Log).LoadAsync<MissionLaunchFailure>(RecoveryStateKinds.LaunchFailure).ConfigureAwait(false);
                return rows.TryGetValue(Mission.Id, out MissionLaunchFailure? row) ? row : null;
            }

            // One attempt that does not start the mission. An idle captain that has not failed it may try at once, so each attempt needs one.
            internal async Task<Mission> FailAsync()
            {
                int before = Git.Requests;
                AssertFalse(await Service.TryAssignAsync(await ReadAsync().ConfigureAwait(false), Vessel).ConfigureAwait(false), "nothing started");
                if (!_OnHarbor) AssertEqual(before + 1, Git.Requests, "the attempt asked for a dock");
                return await ReadAsync().ConfigureAwait(false);
            }

            // One attempt that leaves the mission waiting: what its blocker says.
            internal async Task<string> FailOnceAsync()
            {
                Mission mission = await FailAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, mission.Status);
                return (await Service.GetAssignmentBlockerAsync(mission).ConfigureAwait(false))?.Summary ?? "";
            }

            // A launch in the background, as the server starts it, that a shutdown stops: the mission waits and its captain is free.
            internal async Task ShutDownDuringLaunchAsync(CancellationTokenSource shutdown, Func<Task> stop)
            {
                Service.ShutdownToken = shutdown.Token;
                AssertTrue(await Service.TryAssignAsync(await ReadAsync().ConfigureAwait(false), Vessel, true).ConfigureAwait(false), "admitted");
                await stop().ConfigureAwait(false);
                AssertTrue(await Service.WaitForBackgroundLaunchesAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false), "the launch ended");
                AssertTrue(shutdown.IsCancellationRequested, "by the shutdown");
                Mission mission = await ReadAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, mission.Status, mission.FailureReason ?? "the mission waits");
                AssertNull(mission.CaptainId, "no captain is named");
                foreach (Captain captain in Captains)
                    AssertEqual(CaptainStateEnum.Idle, (await Db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.State, "the captain is free");
            }

            // An attempt in the foreground whose caller cancels it while git makes the worktree. Count and backoff stay as stored.
            internal async Task CancelDuringAttemptAsync(Func<Exception> refusal)
            {
                MissionLaunchFailure before = (await StoredAsync().ConfigureAwait(false))!;
                int requests = Git.Requests;
                Func<Exception>? previous = Git.Refusal;
                using CancellationTokenSource caller = new CancellationTokenSource();
                Git.Refusal = () =>
                {
                    caller.Cancel();
                    return refusal();
                };
                Mission mission = await ReadAsync().ConfigureAwait(false);
                await AssertThrowsAsync<OperationCanceledException>(() => Service.TryAssignAsync(mission, Vessel, caller.Token)).ConfigureAwait(false);
                Git.Refusal = previous;
                AssertEqual(requests + 1, Git.Requests, "git was making the worktree");

                mission = await ReadAsync().ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, mission.Status, mission.FailureReason ?? "the mission waits");
                AssertNull(mission.CaptainId, "no captain is named");
                foreach (Captain captain in Captains)
                    AssertEqual(CaptainStateEnum.Idle, (await Db.Captains.ReadAsync(captain.Id).ConfigureAwait(false))!.State, "the captain is free");
                MissionLaunchFailure after = (await StoredAsync().ConfigureAwait(false))!;
                AssertEqual(before.IdenticalProvisionFailures, after.IdenticalProvisionFailures, "the stored count is unchanged");
                AssertEqual(before.Count, after.Count, "no backoff is added");
            }

            internal async Task<long> BlackBoxEntriesAsync()
                => (await Db.BlackBoxEntries.EnumerateByMissionAsync(Mission.Id, null, new EnumerationQuery { MaxResults = 50 }).ConfigureAwait(false)).TotalRecords;

            // What an Admiral restart leaves: the database, and nothing of the service's memory.
            internal async Task RestartAsync()
            {
                Service = NewService();
                await Service.LoadRecoveryStateAsync().ConfigureAwait(false);
            }

            // A restart some days later: the stored row with its own times and expiry moved back by those days.
            internal async Task RestartAfterAsync(int days)
            {
                MissionLaunchFailure stored = (await StoredAsync().ConfigureAwait(false))!;
                RecoveryStateEntry row = (await Db.RecoveryState.ReadAsync(RecoveryStateKinds.LaunchFailure, Mission.Id).ConfigureAwait(false))!;
                stored.LastUtc = stored.LastUtc.AddDays(-days);
                stored.NextAttemptUtc = stored.NextAttemptUtc.AddDays(-days);
                await new RecoveryStateStore(Db, _Log).SaveAsync(row.Kind, row.Key, stored, row.ExpiresUtc.AddDays(-days)).ConfigureAwait(false);
                await RestartAsync().ConfigureAwait(false);
            }

            internal Task<InProcessHarbor> ConnectHarborAsync(Action? onRequest = null)
            {
                _OnHarbor = true;
                HarborDockSettings docks = new HarborDockSettings
                {
                    DocksDirectory = Path.Combine(Settings.DataDirectory, "harbor-docks"),
                    ReposDirectory = Path.Combine(Settings.DataDirectory, "harbor-repos")
                };
                HarborDockManager host = new HarborDockManager(() =>
                {
                    onRequest?.Invoke();
                    return docks;
                }, _Log);
                return InProcessHarbor.ConnectAsync(_Manager, _HarborId, null, null, new AgentRuntimeFactory(_Log), new List<string> { "ClaudeCode", "git" }, _Log, docks: host);
            }

            private MissionService NewService()
            {
                DockHostResolver hosts = new DockHostResolver(Git, _Log, _Manager);
                DockService docks = new DockService(_Log, Db, Settings, Git) { Hosts = hosts };
                CaptainService captains = new CaptainService(_Log, Db, Settings, Git, docks) { DockHosts = hosts };
                captains.OnLaunchAgent = (_, _, _) =>
                {
                    Launches++;
                    return LaunchError == null ? Task.FromResult(8001) : throw LaunchError;
                };
                MissionService service = new MissionService(_Log, Db, Settings, docks, captains, git: Git) { DockHosts = hosts, BlackBox = _BlackBox };
                service.ResolveDockPlacementAsync = (_, _, _) => Task.FromResult(_OnHarbor ? DockPlacement.OnHarbor(_HarborId, "test") : DockPlacement.OnAdmiral("test"));
                service.Context.BranchHolds.RefusalRecheck = TimeSpan.Zero;
                return service;
            }

            public void Dispose()
            {
                Fixture?.Dispose();
                if (Settings != null)
                {
                    TestTemp.TryDelete(Settings.DataDirectory);
                    TestTemp.TryDelete(Settings.DocksDirectory);
                    TestTemp.TryDelete(Settings.ReposDirectory);
                }
            }
        }

        /// <summary>Git that refuses a worktree with the error a case chooses, and counts how often it was asked.</summary>
        private sealed class ScriptedGit : StubGitService, IGitService
        {
            internal Func<Exception>? Refusal { get; set; }
            internal int Requests { get; private set; }

            public new Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default)
            {
                Requests++;
                return Refusal != null ? Task.FromException(Refusal()) : base.CreateWorktreeAsync(repoPath, worktreePath, branchName, baseBranch, token);
            }
        }
    }
}
