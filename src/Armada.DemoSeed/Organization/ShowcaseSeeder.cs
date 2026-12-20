namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Seeds what waits right now: a proposal of the VP of Product that a person answers, and branches in the merge queue. It
    /// runs after the rest of the history, so the ids of everything before it stay as they were.
    /// </summary>
    public sealed class ShowcaseSeeder
    {
        private const string _Harbor = "Demo workstation";

        private readonly DemoStory _Story;
        private readonly bool _FreezeReleased;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">The organization and its time.</param>
        /// <param name="freezeReleased">True when the guard's freeze is seeded as released.</param>
        /// <exception cref="ArgumentNullException">Thrown when story is null.</exception>
        public ShowcaseSeeder(DemoStory story, bool freezeReleased)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
            _FreezeReleased = freezeReleased;
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the history lacks a row this part builds on.</exception>
        public async Task SeedAsync()
        {
            await ProposalAsync().ConfigureAwait(false);
            await MergeQueueAsync().ConfigureAwait(false);
            if (_FreezeReleased) await ReleaseFreezeAsync().ConfigureAwait(false);
        }

        // The VP of Product may hire builders, testers and judges, but nobody who researches, so it asks. Approve and allow would
        // let it hire for research from now on; a non-admin owner may pass that on, because Hire is granted by the owner.
        private async Task ProposalAsync()
        {
            string conversation = _Story.Id("ath_");
            await new ConversationSeeder(_Story).AddAsync(conversation, DemoStory.Executive, "Questions about partial refunds", null, _Story.Ago(0, 3), new[]
            {
                "Customers asked about partial refunds before the help center explained them. How do we stop that?",
                "The page came a day after the change, and nobody here reads what customers ask. A Support Analyst could read the support questions every week and tell the Technical Writer what is missing.\n\nI may hire builders, testers and judges, but not for research, so I asked you. It is in **Needs You**.",
                "What would it do exactly?",
                "Read the week's support questions on Friday, group them, and give the Technical Writer the three that the help center does not answer. It reads only; it changes no repository."
            }).ConfigureAwait(false);

            string arguments = JsonSerializer.Serialize(new
            {
                name = "Support Analyst",
                title = "Support Analyst",
                description = "Reads what customers ask support each week and says what the help center does not answer yet.",
                duties = new[] { "Research" },
                instructions = "Every Friday, group the week's support questions. Give the Technical Writer the three that the help center does not answer, with an example of each. Change no repository."
            });
            await _Story.Rows.AddAsync("proposals", new Row
            {
                ["id"] = _Story.Id("aap_"), ["conversation_id"] = conversation, ["tool_name"] = "hire_employee", ["arguments_text"] = arguments, ["summary_text"] = "Hire Support Analyst (Research)",
                ["source"] = ProposalSourceEnum.Captain, ["status"] = ProposalStatusEnum.Pending, ["authority_reason"] = AuthorityReasonEnum.OutOfScope, ["missing_kind"] = AuthorityKindEnum.Hire,
                ["reason_text"] = "The page about partial refunds came a day late. Somebody who reads the support questions sees that first.", ["created_utc"] = _Story.Ago(0, 2, 40)
            }, _Story.By(DemoStory.Executive, DutyEnum.Converse, null)).ConfigureAwait(false);
            await _Story.Rows.AddAsync("agent_audit", new Row
            {
                ["id"] = _Story.Id("act_"), ["tool"] = "hire_employee", ["read_only"] = false, ["decision"] = AgentActDecisionEnum.NeedsApproval, ["result"] = AgentActResultEnum.NotPerformed, ["summary"] = "name=Support Analyst, duty=Research",
                ["duration_ms"] = 60, ["created_utc"] = _Story.Ago(0, 2, 40)
            }, _Story.By(DemoStory.Executive, DutyEnum.Converse, null)).ConfigureAwait(false);
        }

        // Two branches landed this morning; one is being tested now, one passed and waits to land, one waits its turn, and one
        // failed its tests. The open branches were made on the Demo workstation Harbor, which is offline, so the Admiral leaves
        // them where they are instead of testing them on its own host.
        private async Task MergeQueueAsync()
        {
            string harbor = await _Story.Rows.ReadAsync("SELECT id FROM harbors WHERE name = @name", new Row { ["name"] = _Harbor }).ConfigureAwait(false)
                ?? throw new InvalidOperationException("There is no Harbor called " + _Harbor + ".");
            for (int i = 0; i < 2; i++)
            {
                string landed = await _Story.Rows.ReadAsync("SELECT id FROM missions WHERE id LIKE 'msn_demo%' AND status = 'Complete' AND duty = 'Build' AND commit_hash IS NOT NULL ORDER BY completed_utc DESC LIMIT 1 OFFSET " + i, new Row()).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("The history has no finished change.");
                string vessel = await _Story.Rows.ReadAsync("SELECT vessel_id FROM missions WHERE id = @id", new Row { ["id"] = landed }).ConfigureAwait(false) ?? throw new InvalidOperationException("Mission " + landed + " has no vessel.");
                await EntryAsync(landed, vessel, "armada/" + landed.Substring(4), MergeStatusEnum.Landed, "sh check.sh", "2 checks passed", 0, 5 - i, 4.8 - i).ConfigureAwait(false);
            }

            string testing = await MissionAsync("Show the delivery date before payment", "storefront", "Senior Engineer", "claude-1", 1.6).ConfigureAwait(false);
            await DockAsync(testing, "storefront", harbor).ConfigureAwait(false);
            await EntryAsync(testing, _Story.Vessels["storefront"].Id, "armada/" + testing.Substring(4), MergeStatusEnum.Testing, "sh check.sh", null, null, 0.9, null).ConfigureAwait(false);

            string passed = await MissionAsync("Say on the receipt what a partial refund gave back", "checkout-api", "Engineer", "codex-1", 1.4).ConfigureAwait(false);
            await DockAsync(passed, "checkout-api", harbor).ConfigureAwait(false);
            await EntryAsync(passed, _Story.Vessels["checkout-api"].Id, "armada/" + passed.Substring(4), MergeStatusEnum.Passed, "npm test", "14 passing (2s)", 0, 1.2, 1.0).ConfigureAwait(false);

            // Each open branch is on its own repository: an unlanded mission holds a voyage slot, and a vessel runs one at a time.
            string queued = await MissionAsync("Make the wide dialog fit on a phone", "design-kit", "Engineer", "codex-1", 0.7).ConfigureAwait(false);
            await DockAsync(queued, "design-kit", harbor).ConfigureAwait(false);
            await EntryAsync(queued, _Story.Vessels["design-kit"].Id, "armada/" + queued.Substring(4), MergeStatusEnum.Queued, "dotnet test", null, null, 0.5, null).ConfigureAwait(false);

            // The landing that failed in the other fleet: its tests failed once merged with the newer main.
            string? failed = await _Story.Rows.ReadAsync("SELECT id FROM missions WHERE status = 'LandingFailed' ORDER BY created_utc DESC LIMIT 1", new Row()).ConfigureAwait(false);
            if (failed != null)
            {
                string vessel = await _Story.Rows.ReadAsync("SELECT vessel_id FROM missions WHERE id = @id", new Row { ["id"] = failed }).ConfigureAwait(false) ?? throw new InvalidOperationException("Mission " + failed + " has no vessel.");
                string branch = await _Story.Rows.ReadAsync("SELECT branch_name FROM missions WHERE id = @id", new Row { ["id"] = failed }).ConfigureAwait(false) ?? "armada/" + failed.Substring(4);
                await EntryAsync(failed, vessel, branch, MergeStatusEnum.Failed, "make test", "FAIL bindings/consumer_test.go: TestDecodeOrderPlaced\n  expected field 'currency', the schema on main renamed it to 'currency_code'\n1 failed, 37 passed", 1, 7.5, 7.3).ConfigureAwait(false);
            }
        }

        private async Task<string> MissionAsync(string title, string vessel, string who, string captain, double hoursAgo)
        {
            string id = _Story.Id("msn_");
            DateTime done = _Story.Ago(0, hoursAgo);
            DateTime begun = done.AddMinutes(-34);
            await _Story.Rows.AddAsync("missions", new Row
            {
                ["id"] = id, ["title"] = title, ["description"] = title + ".", ["status"] = MissionStatusEnum.WorkProduced, ["priority"] = 100, ["captain_id"] = _Story.Captains[captain].Id, ["vessel_id"] = _Story.Vessels[vessel].Id, ["branch_name"] = "armada/" + id.Substring(4),
                ["commit_hash"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id))).ToLowerInvariant().Substring(0, 40), ["agent_output"] = title + ". The check of the repository passes.\n[ARMADA:RESULT] COMPLETE",
                ["total_runtime_ms"] = 34 * 60000L, ["hop"] = 2, ["duty"] = "Build", ["created_utc"] = begun, ["started_utc"] = begun, ["completed_utc"] = done
            }, _Story.By(who, DutyEnum.Build, null)).ConfigureAwait(false);
            return id;
        }

        private async Task DockAsync(string mission, string vessel, string harbor)
        {
            string id = _Story.Id("dck_");
            await _Story.Rows.AddAsync("docks", new Row
            {
                ["id"] = id, ["user_id"] = _Story.People.OwnerId, ["vessel_id"] = _Story.Vessels[vessel].Id, ["branch_name"] = "armada/" + mission.Substring(4), ["active"] = false, ["state"] = DockStateEnum.Available, ["harbor_id"] = harbor,
                ["repository_path"] = "/Users/example/.armada-harbor/repos/" + vessel, ["worktree_path"] = "/Users/example/.armada-harbor/docks/" + vessel + "/" + mission.Substring(4), ["created_utc"] = _Story.Ago(0, 3)
            }).ConfigureAwait(false);
        }

        private async Task EntryAsync(string mission, string vessel, string branch, MergeStatusEnum status, string command, string? output, int? exitCode, double hoursAgo, double? completedHoursAgo)
        {
            DateTime created = _Story.Ago(0, hoursAgo);
            await _Story.Rows.AddAsync("merge_entries", new Row
            {
                ["id"] = _Story.Id("mrg_"), ["user_id"] = _Story.People.OwnerId, ["mission_id"] = mission, ["vessel_id"] = vessel, ["branch_name"] = branch, ["target_branch"] = "main", ["status"] = status, ["priority"] = 0, ["test_command"] = command,
                ["test_output"] = output, ["test_exit_code"] = exitCode, ["created_utc"] = created, ["test_started_utc"] = status == MergeStatusEnum.Queued ? null : status == MergeStatusEnum.Testing ? _Story.Now.AddMinutes(-2) : created.AddMinutes(3),
                ["completed_utc"] = completedHoursAgo.HasValue ? _Story.Ago(0, completedHoursAgo.Value) : null, ["last_update_utc"] = completedHoursAgo.HasValue ? _Story.Ago(0, completedHoursAgo.Value) : created
            }).ConfigureAwait(false);
        }

        // A person looked at the request that fed itself and let it go on, so nothing is frozen now. The freeze and the guard
        // that placed it stay in the history.
        private async Task ReleaseFreezeAsync()
        {
            await _Story.Rows.ExecuteAsync("UPDATE freezes SET released_utc = @at, released_by_user_id = @user, released_from = 'Dashboard', release_reason = @reason WHERE placed_by_kind = 'Guard' AND released_utc IS NULL",
                new Row { ["at"] = _Story.Ago(0, 1), ["user"] = _Story.People.OwnerId, ["reason"] = "Checked the work; it may go on." }).ConfigureAwait(false);
            await _Story.Rows.ExecuteAsync("UPDATE lineages SET state = 'Open', last_activity_utc = @at WHERE state = 'Frozen'", new Row { ["at"] = _Story.Ago(0, 1) }).ConfigureAwait(false);
        }
    }
}
