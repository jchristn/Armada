namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Seeds six weeks of finished work: missions with their reviews, what they cost, what they waited for, and what people decided.
    /// Insights, the track record of every employee and the history of every repository come from these rows.
    /// </summary>
    public sealed class WorkHistorySeeder
    {
        private static readonly string[] _Gates = { "CaptainSlot", "CaptainSlot", "EndpointSlot", "Dependency", "GlobalSlot" };
        private static readonly string[] _Decisions = { "Proposal", "MissionReview", "Escalation", "ReleaseApproval", "CliPermission", "Finding" };

        private readonly DemoStory _Story;
        private readonly Random _Random = new Random(12);

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">Story.</param>
        public WorkHistorySeeder(DemoStory story)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            int number = 0;
            for (int day = DemoStory.Days - 2; day > 0; day--)
            {
                // The managers below the executive answer the questions of their own people.
                if (day % 3 == 0) await AnswerAsync(day % 2 == 0 ? "Engineering Director" : "QA Lead", DutyEnum.Manage, day).ConfigureAwait(false);
                if (day % 4 == 0) await AnswerAsync("Triage Lead", DutyEnum.Triage, day).ConfigureAwait(false);
                // People ask for less at the weekend, and the organization got more work as it proved itself.
                DayOfWeek weekday = _Story.Ago(day).DayOfWeek;
                int work = weekday is DayOfWeek.Saturday or DayOfWeek.Sunday ? _Random.Next(0, 2) : _Random.Next(1, day > 21 ? 4 : 6);
                for (int i = 0; i < work; i++) await ChangeAsync(number++, day, i).ConfigureAwait(false);
                int decisions = weekday is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0 : _Random.Next(day > 14 ? 2 : 1, day > 14 ? 6 : 4);
                for (int i = 0; i < decisions; i++)
                    await _Story.Rows.AddAsync("attention_events", new Row
                    {
                        ["id"] = _Story.Id("ate_"), ["act_class"] = "Resolved", ["act"] = "Approved", ["item_kind"] = _Decisions[_Random.Next(_Decisions.Length)], ["item_id"] = "history-" + day + "-" + i, ["waited_ms"] = _Random.Next(3, 400) * 60000L,
                        ["open_ms"] = _Random.Next(8, 240) * 1000L, ["client"] = _Random.Next(3) == 0 ? "Mobile" : "Dashboard", ["counts_as_attention"] = true, ["created_utc"] = _Story.Ago(day, _Random.Next(0, 9), _Random.Next(60))
                    }, _Story.By(DemoStory.Executive, DutyEnum.Manage, null)).ConfigureAwait(false);
            }
        }

        private async Task AnswerAsync(string who, DutyEnum duty, int day)
        {
            DateTime at = _Story.Ago(day, 2);
            await _Story.Rows.AddAsync("turns", new Row
            {
                ["id"] = _Story.Id("trn_"), ["kind"] = TurnKindEnum.Consult, ["state"] = TurnStateEnum.Finished, ["hop"] = 2, ["captain_id"] = _Story.Captains["claude-2"].Id, ["created_utc"] = at.AddSeconds(-14), ["started_utc"] = at.AddSeconds(-12), ["ended_utc"] = at
            }, _Story.By(who, duty, null)).ConfigureAwait(false);
        }

        private async Task ChangeAsync(int number, int day, int index)
        {
            DemoTask task = DemoTasks.All[number % DemoTasks.All.Count];
            // The local model began badly on work that was too large for it. Its instructions changed two weeks ago.
            string who = task.Vessel == "help-center" ? "Docs Writer" : (number % 5) switch { 0 or 3 => "Senior Engineer", 1 or 4 => "Engineer", _ => "Local Engineer" };
            double quality = who switch { "Senior Engineer" => 0.92, "Engineer" => 0.84, "Docs Writer" => 0.95, _ => day > 14 ? 0.42 : 0.82 };
            string captain = who switch { "Senior Engineer" => number % 2 == 0 ? "claude-1" : "claude-2", "Engineer" => "codex-1", "Local Engineer" => "local-1", _ => "claude-2" };
            string repeat = number >= DemoTasks.All.Count ? number >= 2 * DemoTasks.All.Count ? " on phones" : " in the second shop" : "";
            string title = task.Title + repeat;
            DateTime done = _Story.Ago(day, index * 1.7, _Random.Next(50));
            long worked = _Random.Next(6, 46) * 60000L;
            bool failed = _Random.NextDouble() < 0.05;
            bool sentBack = !failed && _Random.NextDouble() > quality;
            WorkTriggerKindEnum trigger = number % 4 == 0 ? WorkTriggerKindEnum.StandingOrder : number % 4 == 1 ? WorkTriggerKindEnum.Event : WorkTriggerKindEnum.Person;
            string lineage = _Story.Id("lin_");
            string mission = _Story.Id("msn_");
            string vessel = _Story.Vessels[task.Vessel].Id;
            DateTime begun = done.AddMilliseconds(-worked - (sentBack ? 3600000 : 900000));
            Row by = _Story.By(who, DutyEnum.Build, lineage, trigger);
            // A third of the history came through the built-in executive, so that the logins are shared by more than one.
            string executive = number % 3 == 2 ? _Story.IdOf(EmployeeSeedService.ExecutiveName) : _Story.IdOf(DemoStory.Executive);
            by["executive_id"] = executive;

            await _Story.Rows.AddAsync("lineages", new Row
            {
                ["id"] = lineage, ["root_kind"] = trigger == WorkTriggerKindEnum.Person ? LineageRootKindEnum.Person : trigger == WorkTriggerKindEnum.Event ? LineageRootKindEnum.Trigger : LineageRootKindEnum.Schedule, ["root_employee_id"] = executive,
                ["root_lineage_id"] = lineage, ["state"] = LineageStateEnum.Closed, ["turn_count"] = 2, ["mission_count"] = failed ? 1 : 2, ["highest_hop"] = 3, ["greatest_depth"] = 2, ["created_utc"] = begun.AddMinutes(-20), ["last_activity_utc"] = done, ["closed_utc"] = done.AddMinutes(12)
            }).ConfigureAwait(false);
            await MissionAsync(mission, title, "Build", by, captain, vessel, failed ? MissionStatusEnum.Failed : MissionStatusEnum.Complete, begun, done, worked, sentBack ? 1 : 0, lineage, null,
                failed ? "The build ended with an error the captain could not solve.\n[ARMADA:RESULT] BLOCKED" : title + ". The check of the repository passes.\n[ARMADA:RESULT] COMPLETE").ConfigureAwait(false);

            await OutcomeAsync(mission, by, captain, vessel, done.AddMilliseconds(sentBack ? -3000000 : 0), worked, failed ? StageDispositionEnum.Failed : StageDispositionEnum.Completed, null, null, 0).ConfigureAwait(false);
            if (sentBack) await OutcomeAsync(mission, by, captain, vessel, done, worked / 2, StageDispositionEnum.Completed, null, null, 1).ConfigureAwait(false);
            if (!failed)
            {
                string review = _Story.Id("msn_");
                Row judge = _Story.By("Quality Judge", DutyEnum.Judge, lineage, trigger);
                judge["executive_id"] = executive;
                await MissionAsync(review, "Review: " + title, "Judge", judge, "judge-1", vessel, MissionStatusEnum.Complete, done, done.AddMinutes(8), 480000, 0, lineage, mission, "Read the diff and ran the check. It does what was asked.\n[ARMADA:VERDICT] PASS").ConfigureAwait(false);
                if (sentBack) await OutcomeAsync(review, judge, "judge-1", vessel, done.AddMinutes(-45), 420000, StageDispositionEnum.Completed, "NeedsRevision", mission, 0).ConfigureAwait(false);
                await OutcomeAsync(review, judge, "judge-1", vessel, done.AddMinutes(8), 480000, StageDispositionEnum.Completed, "Pass", mission, sentBack ? 1 : 0).ConfigureAwait(false);
                await UsageAsync(review, judge, "judge-1", vessel, done.AddMinutes(8), _Random.Next(40, 160) * 1000).ConfigureAwait(false);
                if (sentBack) await FindingAsync(task, number, mission, review, who, vessel, lineage, done).ConfigureAwait(false);
            }

            await UsageAsync(mission, by, captain, vessel, done, _Random.Next(90, 700) * 1000).ConfigureAwait(false);
            if (_Random.Next(5) < 2)
            {
                DateTime since = begun.AddMinutes(-_Random.Next(2, 30));
                await _Story.Rows.AddAsync("mission_wait_intervals", new Row { ["id"] = _Story.Id("mwi_"), ["mission_id"] = mission, ["vessel_id"] = vessel, ["gate"] = _Gates[_Random.Next(_Gates.Length)], ["started_utc"] = since, ["ended_utc"] = begun }).ConfigureAwait(false);
            }

            await _Story.Rows.AddAsync("plan_slices", new Row
            {
                ["plan_id"] = "pln_" + mission.Substring(4), ["slice_number"] = 1, ["title"] = title, ["tier"] = who == "Local Engineer" ? CaptainTierEnum.Economy : CaptainTierEnum.Standard, ["estimate_files"] = who == "Local Engineer" && sentBack ? 6 : 2,
                ["fit_result"] = who == "Local Engineer" && sentBack ? "TooLarge" : "Fits", ["chosen_by"] = "Planner", ["mission_id"] = mission, ["created_utc"] = begun
            }, by).ConfigureAwait(false);
            if (number % 11 == 4)
                await _Story.Rows.AddAsync("escalations", new Row
                {
                    ["id"] = _Story.Id("esc_"), ["state"] = "Answered", ["question"] = task.Doubt + " Is that in scope?", ["severity"] = "Normal", ["blocking"] = true, ["level"] = number % 2 == 0 ? "Manager" : "Person", ["held_since_utc"] = begun, ["mission_id"] = mission,
                    ["question_key"] = "history-" + number, ["answer_text"] = "Yes, it belongs to this change.", ["answered_utc"] = begun.AddMinutes(_Random.Next(4, 160)), ["created_utc"] = begun
                }, by).ConfigureAwait(false);
        }

        private async Task MissionAsync(string id, string title, string duty, Row by, string captain, string vessel, MissionStatusEnum status, DateTime begun, DateTime done, long worked, int rounds, string lineage, string? reviewed, string output)
        {
            await _Story.Rows.AddAsync("missions", new Row
            {
                ["id"] = id, ["title"] = title, ["description"] = title + ".", ["status"] = status, ["priority"] = 100, ["captain_id"] = _Story.Captains[captain].Id, ["vessel_id"] = vessel, ["branch_name"] = "armada/" + id.Substring(4), ["depends_on_mission_id"] = reviewed,
                ["commit_hash"] = status == MissionStatusEnum.Failed || reviewed != null ? null : Hash(id), ["agent_output"] = output,
                // A person saw it and stopped it, so it asks for nothing any more.
                ["failure_kind"] = status == MissionStatusEnum.Failed ? MissionFailureKindEnum.OperatorAction : null, ["failure_reason"] = status == MissionStatusEnum.Failed ? "Stopped by a person after the build failed." : null, ["rework_round"] = rounds, ["total_runtime_ms"] = worked, ["hop"] = reviewed == null ? 2 : 3, ["duty"] = duty,
                ["created_utc"] = begun, ["started_utc"] = begun, ["completed_utc"] = done
            }, by).ConfigureAwait(false);
        }

        private async Task OutcomeAsync(string mission, Row by, string captain, string vessel, DateTime ended, long took, StageDispositionEnum disposition, string? verdict, string? reviewed, int round)
        {
            Captain worker = _Story.Captains[captain];
            await _Story.Rows.AddAsync("stage_outcomes", new Row
            {
                ["id"] = _Story.Id("sto_"), ["mission_id"] = mission, ["vessel_id"] = vessel, ["captain_id"] = worker.Id, ["captain_name"] = captain, ["captain_tier"] = worker.Tier, ["runtime"] = worker.Runtime, ["model"] = worker.Model ?? "default", ["attempt"] = round + 1,
                ["rework_round"] = round, ["disposition"] = disposition, ["judge_verdict"] = verdict, ["reviewed_mission_id"] = reviewed, ["suspected_cause"] = "None", ["cause_source"] = "None", ["is_evaluation"] = false, ["login_id"] = worker.LoginId,
                ["started_utc"] = ended.AddMilliseconds(-took), ["ended_utc"] = ended, ["duration_ms"] = took, ["created_utc"] = ended
            }, by).ConfigureAwait(false);
        }

        private async Task UsageAsync(string mission, Row by, string captain, string vessel, DateTime at, int tokens)
        {
            Captain worker = _Story.Captains[captain];
            await _Story.Rows.AddAsync("token_usage", new Row
            {
                ["id"] = _Story.Id("tku_"), ["model"] = worker.Model ?? "default", ["runtime"] = worker.Runtime, ["source"] = "mission", ["source_id"] = mission, ["vessel_id"] = vessel, ["captain_id"] = worker.Id, ["login_id"] = worker.LoginId, ["input_tokens"] = tokens * 9 / 10,
                ["output_tokens"] = tokens / 10, ["cached_tokens"] = tokens / 2, ["total_tokens"] = tokens, ["reported_cost"] = captain == "local-1" ? null : Math.Round(tokens / 300000.0, 2), ["cost_currency"] = captain == "local-1" ? null : "USD", ["created_utc"] = at
            }, by).ConfigureAwait(false);
            // Deciding and following up costs tokens too.
            await _Story.Rows.AddAsync("token_usage", new Row
            {
                ["id"] = _Story.Id("tku_"), ["model"] = _Story.Captains["claude-1"].Model ?? "default", ["runtime"] = AgentRuntimeEnum.ClaudeCode, ["source"] = "office", ["source_id"] = mission, ["captain_id"] = _Story.Captains["claude-1"].Id, ["input_tokens"] = tokens / 12,
                ["output_tokens"] = tokens / 110, ["total_tokens"] = (tokens / 12) + (tokens / 110), ["reported_cost"] = Math.Round(tokens / 3600000.0, 3), ["cost_currency"] = "USD", ["created_utc"] = at.AddMinutes(-3)
            }, _Story.By(DemoStory.Executive, DutyEnum.Manage, (string?)by["lineage_id"])).ConfigureAwait(false);
        }

        private async Task FindingAsync(DemoTask task, int number, string mission, string review, string who, string vessel, string lineage, DateTime done)
        {
            string id = _Story.Id("fnd_");
            bool deferred = number % 7 == 3;
            await _Story.Rows.AddAsync("findings", new Row
            {
                ["id"] = id, ["state"] = FindingStateEnum.Closed, ["subject_kind"] = FindingSubjectKindEnum.Change, ["severity"] = number % 3 == 0 ? "NonBlocking" : "Blocking", ["scenario"] = task.Doubt, ["required_fix"] = "Cover this case.", ["author_employee_id"] = _Story.IdOf("Quality Judge"),
                ["author_employee_name"] = "Quality Judge", ["author_mission_id"] = review, ["addressee_employee_id"] = _Story.IdOf(who), ["addressee_employee_name"] = who, ["subject_mission_id"] = mission, ["vessel_id"] = vessel, ["lineage_id"] = lineage,
                ["disposition"] = deferred ? "Deferred" : "Fixed", ["disposition_reason"] = deferred ? "It needs a decision about the product first." : "Covered, with a test.", ["disposed_utc"] = done.AddMinutes(-10), ["commit_hash"] = deferred ? null : Hash(mission),
                ["verification"] = "Verified", ["verification_evidence"] = "Tried it again.", ["verified_utc"] = done.AddMinutes(8), ["upheld"] = true, ["source_key"] = "history-" + number, ["created_utc"] = done.AddMinutes(-45), ["last_update_utc"] = done.AddMinutes(8), ["closed_utc"] = done.AddMinutes(8)
            }).ConfigureAwait(false);
            int sequence = 0;
            foreach (string act in new[] { "Filed", "Disposed", "Verified" })
                await _Story.Rows.AddAsync("finding_events", new Row
                {
                    ["id"] = _Story.Id("fne_"), ["finding_id"] = id, ["sequence"] = ++sequence, ["act"] = act, ["state"] = act == "Filed" ? "Open" : act == "Disposed" ? "Answered" : "Closed", ["disposition"] = act == "Disposed" ? deferred ? "Deferred" : "Fixed" : null,
                    ["text"] = act == "Filed" ? null : act == "Disposed" ? "Covered, with a test." : "Tried it again.", ["actor_employee_id"] = _Story.IdOf(act == "Disposed" ? who : "Quality Judge"), ["created_utc"] = done.AddMinutes((sequence * 26) - 71)
                }).ConfigureAwait(false);
        }

        private static string Hash(string id)
        {
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(id))).ToLowerInvariant().Substring(0, 40);
        }
    }
}
