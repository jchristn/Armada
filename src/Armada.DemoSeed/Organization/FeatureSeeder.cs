namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Seeds one feature from the request to the last review, with everything that people and agents said about it: "Partial refunds".
    /// It is the lineage to look at for who asked whom, findings, a dispute, questions and messages.
    /// </summary>
    public sealed class FeatureSeeder
    {
        private readonly DemoStory _Story;
        private readonly string _Lineage;
        private readonly string _Voyage;
        private readonly string _Conversation;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">Story.</param>
        public FeatureSeeder(DemoStory story)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
            _Lineage = story.Id("lin_");
            _Voyage = story.Id("vyg_");
            _Conversation = story.Id("ath_");
        }

        /// <summary>
        /// Seed.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            await LineageAsync(_Lineage, LineageStateEnum.Open, _Story.Ago(3), 14, 7).ConfigureAwait(false);
            await ConversationAsync().ConfigureAwait(false);
            string vessel = _Story.Vessels["checkout-api"].Id;
            await _Story.Rows.AddAsync("voyages", new Row
            {
                ["id"] = _Voyage, ["title"] = "Partial refunds", ["description"] = "Support can give back a part of an order.", ["status"] = VoyageStatusEnum.Complete, ["lineage_id"] = _Lineage, ["hop"] = 1, ["source_conversation_id"] = _Conversation,
                ["requested_by_employee_id"] = _Story.IdOf(DemoStory.Executive), ["user_id"] = _Story.People.OwnerId, ["created_utc"] = _Story.Ago(2.9), ["completed_utc"] = _Story.Ago(1.2)
            }).ConfigureAwait(false);

            string specify = await MissionAsync("Specify partial refunds", "Product Lead", DutyEnum.Specify, "claude-1", vessel, 2.85, 18, null, "REQ-1: support chooses an amount. REQ-2: never more than what is left. REQ-3: the ledger names the reason.").ConfigureAwait(false);
            string plan = await MissionAsync("Plan partial refunds", "Software Architect", DutyEnum.Plan, "claude-1", vessel, 2.75, 22, specify, Plan()).ConfigureAwait(false);
            string build = await MissionAsync("Refund a part of an order", "Senior Engineer", DutyEnum.Build, "claude-2", vessel, 2.5, 41, plan, "The endpoint takes an amount and refuses more than what is left.").ConfigureAwait(false);
            string ledger = await MissionAsync("Write the refund to the ledger", "Engineer", DutyEnum.Build, "codex-1", vessel, 2.4, 27, plan, "Every refund has its own row.").ConfigureAwait(false);
            await MissionAsync("Test partial refunds", "QA Engineer", DutyEnum.Test, "claude-2", vessel, 1.9, 19, build, "Seven cases: part, all, too much, zero, twice at once, old orders, no reason.").ConfigureAwait(false);
            string judge = await MissionAsync("Review partial refunds", "Quality Judge", DutyEnum.Judge, "judge-1", vessel, 1.5, 16, build, "[ARMADA:VERDICT] PASS").ConfigureAwait(false);
            await MissionAsync("Explain partial refunds to customers", "Technical Writer", DutyEnum.Build, "claude-2", _Story.Vessels["help-center"].Id, 1.4, 12, build, "Changed docs/returns.md.").ConfigureAwait(false);
            await SlicesAsync(plan, build, ledger).ConfigureAwait(false);
            await TasksAsync(specify, plan, build).ConfigureAwait(false);
            await FindingsAsync(judge, build, ledger, vessel).ConfigureAwait(false);
            await QuestionsAsync(build, ledger).ConfigureAwait(false);
            await MessagesAsync().ConfigureAwait(false);
            string frozen = await FrozenAsync().ConfigureAwait(false);
            // A lineage counts the missions it caused, so its count and its list of missions say the same.
            await _Story.Rows.ExecuteAsync("UPDATE lineages SET mission_count = (SELECT COUNT(*) FROM missions m WHERE m.lineage_id = lineages.id) WHERE id = @a OR id = @b", new Row { ["a"] = _Lineage, ["b"] = frozen }).ConfigureAwait(false);
        }

        private async Task LineageAsync(string id, LineageStateEnum state, DateTime begun, int turns, int missions)
        {
            await _Story.Rows.AddAsync("lineages", new Row
            {
                ["id"] = id, ["root_kind"] = LineageRootKindEnum.Person, ["root_employee_id"] = _Story.IdOf(DemoStory.Executive), ["root_lineage_id"] = id, ["origin_hop"] = 0, ["origin_depth"] = 0, ["state"] = state, ["turn_count"] = turns, ["mission_count"] = missions,
                ["highest_hop"] = 5, ["greatest_depth"] = 2, ["created_utc"] = begun, ["last_activity_utc"] = _Story.Ago(0, 3)
            }).ConfigureAwait(false);
            await _Story.Rows.AddAsync("lineage_people", new Row { ["lineage_id"] = id, ["user_id"] = _Story.People.OwnerId, ["added_utc"] = begun }).ConfigureAwait(false);
        }

        private async Task ConversationAsync()
        {
            await new ConversationSeeder(_Story).AddAsync(_Conversation, DemoStory.Executive, "Partial refunds", _Lineage, _Story.Ago(3), new[]
            {
                "Support writes that they can only refund a whole order. Please let them give back a part of it.",
                "I had a look at `checkout-api`: a refund is always the full amount, and the ledger has one row per order.\n\nI propose three pieces of work:\n\n1. An endpoint that takes an amount and never gives back more than what is left.\n2. One ledger row for each refund, with its reason.\n3. A paragraph on the help page about returns.\n\nFinance reads the ledger export, so its columns stay as they are. Shall I start?",
                "Yes. Finance has its audit in March, so nothing may break there.",
                "Started. The Product Lead writes the specification first, then the Software Architect plans it. I told both about the audit and come back when there is something to decide.",
                "How is it going?",
                "All of it is built and reviewed. **Two things need you:**\n\n- The Quality Judge and the Engineer do not agree on whether the export must show the reason of a refund.\n- Nobody decided yet if a refund is possible after 90 days.\n\nBoth are in Needs You, each with the arguments."
            }).ConfigureAwait(false);
        }

        private async Task<string> MissionAsync(string title, string who, DutyEnum duty, string captain, string vessel, double days, int minutes, string? after, string output)
        {
            string id = _Story.Id("msn_");
            DateTime begun = _Story.Ago(days);
            Row by = _Story.By(who, duty, _Lineage);
            await _Story.Rows.AddAsync("missions", new Row
            {
                ["id"] = id, ["voyage_id"] = _Voyage, ["title"] = title, ["description"] = title + " in the checkout. Finance reads the ledger export: do not change its columns.", ["status"] = MissionStatusEnum.Complete, ["priority"] = 100, ["captain_id"] = _Story.Captains[captain].Id,
                ["vessel_id"] = vessel, ["branch_name"] = "armada/partial-refunds/" + id.Substring(4), ["depends_on_mission_id"] = after, ["agent_output"] = output + "\n[ARMADA:RESULT] COMPLETE", ["total_runtime_ms"] = minutes * 60000L, ["hop"] = 2, ["lineage_depth"] = 2,
                ["requested_by_employee_id"] = _Story.IdOf(DemoStory.Executive), ["created_utc"] = begun.AddMinutes(-2), ["started_utc"] = begun, ["completed_utc"] = begun.AddMinutes(minutes), ["fan_out_completed_utc"] = duty == DutyEnum.Plan ? begun.AddMinutes(minutes) : null
            }, by).ConfigureAwait(false);
            Captain worker = _Story.Captains[captain];
            await _Story.Rows.AddAsync("stage_outcomes", new Row
            {
                ["id"] = _Story.Id("sto_"), ["mission_id"] = id, ["voyage_id"] = _Voyage, ["vessel_id"] = vessel, ["captain_id"] = worker.Id, ["captain_name"] = captain, ["captain_tier"] = worker.Tier, ["runtime"] = worker.Runtime, ["model"] = worker.Model ?? "default", ["attempt"] = 1,
                ["rework_round"] = 0, ["disposition"] = StageDispositionEnum.Completed, ["judge_verdict"] = duty == DutyEnum.Judge ? "Pass" : null, ["reviewed_mission_id"] = duty == DutyEnum.Judge ? after : null, ["suspected_cause"] = "None", ["cause_source"] = "None", ["is_evaluation"] = false,
                ["started_utc"] = begun, ["ended_utc"] = begun.AddMinutes(minutes), ["duration_ms"] = minutes * 60000L, ["created_utc"] = begun.AddMinutes(minutes)
            }, by).ConfigureAwait(false);
            await _Story.Rows.AddAsync("token_usage", new Row
            {
                ["id"] = _Story.Id("tku_"), ["model"] = worker.Model ?? "default", ["runtime"] = worker.Runtime, ["source"] = "mission", ["source_id"] = id, ["vessel_id"] = vessel, ["captain_id"] = worker.Id, ["input_tokens"] = minutes * 14000, ["output_tokens"] = minutes * 900,
                ["total_tokens"] = minutes * 14900, ["reported_cost"] = Math.Round(minutes * 0.05, 2), ["cost_currency"] = "USD", ["created_utc"] = begun.AddMinutes(minutes)
            }, by).ConfigureAwait(false);
            return id;
        }

        private static string Plan()
        {
            object Slice(string title, string file, string who, int files, bool last = false) => new
            {
                title, description = "Outcome: " + title + ".", kind = last ? "integration" : "implementation", employee = who, duty = "Build", estimate = new { files, steps = files * 4, contextTokens = 14000 }, verifier = "Quality Judge", ownedPaths = new[] { file }, readsPaths = Array.Empty<string>(),
                waitForOtherMissions = last, decisionIndexes = new[] { 1 }, validationCommands = new[] { "sh check.sh" },
                acceptanceCriteria = new[] { new { id = "AC-" + files, requirementIds = new[] { "REQ-1", "REQ-2", "REQ-3" }, decisionIndexes = new[] { 1 }, scenario = title, expected = "It works for a part and for the whole amount", verification = file, negativeCases = new[] { "More than what is left is refused" } } }
            };
            string plan = "Two pieces of work that do not touch the same files, and one that puts them together.\n```armada-plan\n" + JsonSerializer.Serialize(new
            {
                contractVersion = 5, requirements = new[] { "REQ-1", "REQ-2", "REQ-3" }, decisions = new[] { "The columns of the ledger export stay as they are." },
                missions = new[] { Slice("Refund a part of an order", "api/refunds.ts", "Senior Engineer", 2), Slice("Write the refund to the ledger", "jobs/ledger-export.ts", "Engineer", 1), Slice("Refund an order and read it in the export", "tests/refunds.txt", "Engineer", 3, true) }
            }) + "\n```";
            ArchitectPlanParseResult parsed = ArchitectPlanParser.Parse(plan, 3);
            return parsed.Status == ArchitectPlanParseStatusEnum.Parsed ? plan : throw new InvalidOperationException("The plan of the history is not a plan: " + parsed.Error + " " + String.Join(" | ", parsed.Errors));
        }

        private async Task SlicesAsync(string plan, string build, string ledger)
        {
            int number = 0;
            foreach (KeyValuePair<string, string> slice in new Dictionary<string, string> { [build] = "Senior Engineer", [ledger] = "Engineer" })
                await _Story.Rows.AddAsync("plan_slices", new Row
                {
                    ["plan_id"] = plan, ["slice_number"] = ++number, ["title"] = number == 1 ? "Refund a part of an order" : "Write the refund to the ledger", ["tier"] = CaptainTierEnum.Standard, ["estimate_files"] = number == 1 ? 2 : 1, ["estimate_steps"] = 8, ["fit_result"] = "Fits",
                    ["chosen_by"] = "Planner", ["verifier"] = "Quality Judge", ["reason"] = number == 1 ? "It touches money, so the Senior Engineer does it." : "Small and well described.", ["mission_id"] = slice.Key, ["created_utc"] = _Story.Ago(2.6)
                }, _Story.By(slice.Value, DutyEnum.Build, _Lineage)).ConfigureAwait(false);
        }

        private async Task TasksAsync(string specify, string plan, string build)
        {
            string vp = _Story.IdOf(DemoStory.Executive);
            async Task Task(string? from, string to, AgentTaskKindEnum kind, string title, int hop, string? mission, string result, double days)
            {
                await _Story.Rows.AddAsync("agent_tasks", new Row
                {
                    ["id"] = _Story.Id("tsk_"), ["kind"] = kind, ["state"] = AgentTaskStateEnum.Completed, ["caller_kind"] = from == null ? AgentTaskCallerKindEnum.Person : AgentTaskCallerKindEnum.Employee, ["caller_employee_id"] = from, ["caller_user_id"] = from == null ? _Story.People.OwnerId : null,
                    ["title"] = title, ["hop"] = hop, ["depth"] = hop > 0 ? 1 : 0, ["mission_id"] = mission, ["result_text"] = result, ["created_utc"] = _Story.Ago(days), ["completed_utc"] = _Story.Ago(days - 0.1)
                }, _Story.By(to, DutyEnum.Manage, _Lineage)).ConfigureAwait(false);
            }

            await Task(null, DemoStory.Executive, AgentTaskKindEnum.Question, "Let support give back a part of an order", 0, null, "It is built and reviewed.", 3).ConfigureAwait(false);
            await Task(vp, "Product Lead", AgentTaskKindEnum.Mission, "Specify partial refunds", 1, specify, "Three requirements.", 2.9).ConfigureAwait(false);
            await Task(vp, "Software Architect", AgentTaskKindEnum.Mission, "Plan partial refunds", 1, plan, "Two pieces of work.", 2.8).ConfigureAwait(false);
            await Task(vp, "Engineering Director", AgentTaskKindEnum.Question, "See that partial refunds do not disturb the audit of finance", 1, null, "The export keeps its columns. I checked both changes.", 2.7).ConfigureAwait(false);
            await Task(_Story.IdOf("Engineering Director"), "Senior Engineer", AgentTaskKindEnum.Mission, "Refund a part of an order", 2, build, "Done, with a test for two refunds at once.", 2.5).ConfigureAwait(false);
        }

        private async Task FindingsAsync(string judge, string build, string ledger, string vessel)
        {
            await FindingAsync(judge, build, "Senior Engineer", vessel, "A refund of more than the paid amount is accepted.\nPOST /refunds with 120 on a payment of 100 answers 201.", "Refuse amounts above what is left.", "curl -s -X POST localhost/refunds -d '{\"amount\":120}'\nHTTP/1.1 201 Created",
                "api/refunds.ts", 2, "Fixed", "Checked against what is left of the payment.", true).ConfigureAwait(false);
            await FindingAsync(judge, build, "Senior Engineer", vessel, "Two refunds at the same moment can pay out twice.", "Take the amount and the check in one step.", null, "api/refunds.ts", 2, "Fixed", "The check and the write are one transaction now.", true).ConfigureAwait(false);
            string open = await FindingAsync(judge, ledger, "Engineer", vessel, "The ledger export does not say why money was given back, so finance cannot tell a goodwill refund from a correction.", "Add the reason to the export.", "jobs/ledger-export.ts:1\nexport const columns = ['id', 'amount', 'date'];",
                "jobs/ledger-export.ts", 1, "Rejected", "The request says that the columns of the export must not change.", false).ConfigureAwait(false);
            await _Story.Rows.AddAsync("disputes", new Row
            {
                ["id"] = open, ["state"] = DisputeStateEnum.Open, ["subject"] = "The ledger export does not say why money was given back.", ["blocking"] = true, ["author_employee_id"] = _Story.IdOf("Quality Judge"), ["addressee_employee_id"] = _Story.IdOf("Engineer"),
                ["author_text"] = "REQ-3 says that the ledger names the reason. Finance asks for it at every audit, and without it support has to look up every single row.", ["author_evidence"] = "jobs/ledger-export.ts:1\nexport const columns = ['id', 'amount', 'date'];",
                ["addressee_text"] = "The request also says that the columns must not change before the audit in March. The reason is in the ledger itself, only the export leaves it out.", ["level"] = EscalationLevelEnum.Person, ["held_since_utc"] = _Story.Ago(0, 5), ["voyage_id"] = _Voyage,
                ["mission_id"] = ledger, ["created_utc"] = _Story.Ago(0, 7)
            }, _Story.By("Engineer", DutyEnum.Build, _Lineage)).ConfigureAwait(false);
        }

        private async Task<string> FindingAsync(string judge, string mission, string who, string vessel, string scenario, string fix, string? evidence, string file, int line, string disposition, string reason, bool agreed)
        {
            string id = _Story.Id("fnd_");
            await _Story.Rows.AddAsync("findings", new Row
            {
                ["id"] = id, ["state"] = agreed ? FindingStateEnum.Closed : FindingStateEnum.Disputed, ["subject_kind"] = FindingSubjectKindEnum.Change, ["severity"] = "Blocking", ["scenario"] = scenario, ["required_fix"] = fix, ["evidence"] = evidence, ["file_path"] = file, ["line_number"] = line,
                ["author_employee_id"] = _Story.IdOf("Quality Judge"), ["author_employee_name"] = "Quality Judge", ["author_mission_id"] = judge, ["addressee_employee_id"] = _Story.IdOf(who), ["addressee_employee_name"] = who, ["subject_mission_id"] = mission, ["voyage_id"] = _Voyage,
                ["vessel_id"] = vessel, ["lineage_id"] = _Lineage, ["disposition"] = disposition, ["disposition_reason"] = reason, ["disposed_utc"] = _Story.Ago(1.6), ["verification"] = agreed ? "Verified" : "Reopened", ["verification_evidence"] = agreed ? "The same call answers 422 now." : "The requirement still stands.",
                ["verified_utc"] = _Story.Ago(1.5), ["upheld"] = agreed ? true : null, ["source_key"] = id, ["created_utc"] = _Story.Ago(1.8), ["last_update_utc"] = _Story.Ago(1.5), ["closed_utc"] = agreed ? _Story.Ago(1.5) : null
            }).ConfigureAwait(false);
            int sequence = 0;
            foreach (string act in new[] { "Filed", "Disposed", agreed ? "Verified" : "Reopened" })
                await _Story.Rows.AddAsync("finding_events", new Row
                {
                    ["id"] = _Story.Id("fne_"), ["finding_id"] = id, ["sequence"] = ++sequence, ["act"] = act, ["state"] = sequence == 1 ? "Open" : sequence == 2 ? "Answered" : agreed ? "Closed" : "Disputed", ["disposition"] = sequence == 2 ? disposition : null,
                    ["text"] = sequence == 1 ? null : sequence == 2 ? reason : agreed ? "The same call answers 422 now." : "The requirement still stands.", ["actor_employee_id"] = _Story.IdOf(sequence == 2 ? who : "Quality Judge"), ["created_utc"] = _Story.Ago(1.9 - (0.12 * sequence))
                }).ConfigureAwait(false);
            return id;
        }

        private async Task QuestionsAsync(string build, string ledger)
        {
            string open = _Story.Id("esc_");
            await _Story.Rows.AddAsync("escalations", new Row
            {
                ["id"] = open, ["state"] = EscalationStateEnum.Open, ["question"] = "Should a refund be possible after 90 days?", ["context_text"] = "The payment provider keeps the card for 90 days. After that a refund needs a bank transfer, which costs 4 dollars and takes three days.",
                ["options_json"] = JsonSerializer.Serialize(new[] { new { Label = "No, refuse it", Detail = "The customer is told to write to support." }, new { Label = "Yes, by bank transfer", Detail = "4 dollars each, three days." }, new { Label = "Yes, as store credit", Detail = "Free, and at once." } }),
                ["recommendation"] = 3, ["severity"] = EscalationSeverityEnum.High, ["blocking"] = false, ["language"] = "en", ["level"] = EscalationLevelEnum.Person, ["held_since_utc"] = _Story.Ago(0, 4), ["mission_id"] = build, ["voyage_id"] = _Voyage, ["question_key"] = "refund-window", ["created_utc"] = _Story.Ago(0, 9)
            }, _Story.By("Senior Engineer", DutyEnum.Build, _Lineage)).ConfigureAwait(false);
            int sequence = 0;
            foreach (string step in new[] { "Raised", "PassedUp", "PassedUp" })
                await _Story.Rows.AddAsync("escalation_steps", new Row
                {
                    ["id"] = _Story.Id("ess_"), ["escalation_id"] = open, ["sequence"] = ++sequence, ["step"] = step, ["by_employee_id"] = _Story.IdOf(sequence == 1 ? "Senior Engineer" : sequence == 2 ? "Engineering Director" : DemoStory.Executive),
                    ["to_employee_id"] = sequence == 1 ? _Story.IdOf("Engineering Director") : sequence == 2 ? _Story.IdOf(DemoStory.Executive) : null, ["text"] = sequence == 1 ? "Should a refund be possible after 90 days?" : sequence == 2 ? "This is a decision about the product." : "This costs money, so a person decides.",
                    ["created_utc"] = _Story.Ago(0, 10 - (2 * sequence))
                }).ConfigureAwait(false);

            async Task Consult(string from, string to, string question, string answer, double days)
            {
                await _Story.Rows.AddAsync("consults", new Row
                {
                    ["id"] = _Story.Id("cns_"), ["state"] = ConsultStateEnum.Answered, ["asker_employee_id"] = _Story.IdOf(from), ["asker_mission_id"] = from == "Engineer" ? ledger : build, ["question_text"] = question, ["answer_text"] = answer, ["references_json"] = "[\"docs/returns.md\"]", ["depth"] = 1, ["hop"] = 3,
                    ["created_utc"] = _Story.Ago(days), ["started_utc"] = _Story.Ago(days - 0.001), ["completed_utc"] = _Story.Ago(days - 0.004)
                }, _Story.By(to, DutyEnum.Converse, _Lineage, WorkTriggerKindEnum.Employee)).ConfigureAwait(false);
            }

            await Consult("Senior Engineer", "Technical Writer", "Where is it written down how long a customer may send something back?", "In docs/returns.md. It is thirty days.", 2.48).ConfigureAwait(false);
            await Consult("Engineer", "Software Architect", "May I add a column to the ledger export?", "No. Decision 1 of the plan keeps the columns as they are, because finance reads them.", 2.39).ConfigureAwait(false);
        }

        private async Task MessagesAsync()
        {
            string thread = _Story.Id("mth_");
            await _Story.Rows.AddAsync("message_threads", new Row { ["id"] = thread, ["subject"] = "Audit of finance in March", ["state"] = MessageThreadStateEnum.Open, ["message_count"] = 3, ["created_by_user_id"] = _Story.People.OwnerId, ["lineage_id"] = _Lineage, ["created_utc"] = _Story.Ago(2.9), ["last_message_utc"] = _Story.Ago(2.3) }).ConfigureAwait(false);
            string[] texts = { "Finance has its audit in March. Please change nothing in the export before that.", "Understood. The columns stay as they are.", "The plan says the same now. I look at both changes before they land." };
            string?[] from = { null, "Engineer", "Engineering Director" };
            for (int i = 0; i < texts.Length; i++)
            {
                string message = _Story.Id("amg_");
                string? sender = from[i];
                await _Story.Rows.AddAsync("agent_messages", new Row
                {
                    ["id"] = message, ["thread_id"] = thread, ["sequence"] = i + 1, ["sender_employee_id"] = sender == null ? null : _Story.IdOf(sender), ["sender_user_id"] = sender == null ? _Story.People.OwnerId : null, ["body_text"] = texts[i], ["urgency"] = i == 0 ? "Urgent" : "Normal", ["hop"] = i,
                    ["lineage_id"] = _Lineage, ["created_utc"] = _Story.Ago(2.9 - (0.3 * i))
                }).ConfigureAwait(false);
                foreach (string to in new[] { "Engineering Director", "Engineer" }.Where(n => n != sender))
                    await _Story.Rows.AddAsync("agent_message_recipients", new Row { ["id"] = _Story.Id("amr_"), ["message_id"] = message, ["thread_id"] = thread, ["employee_id"] = _Story.IdOf(to), ["delivered_utc"] = _Story.Ago(2.85 - (0.3 * i)), ["created_utc"] = _Story.Ago(2.9 - (0.3 * i)) }).ConfigureAwait(false);
            }
        }

        // A request that began to feed itself. A guard stopped it, and only a person lets it go on.
        private async Task<string> FrozenAsync()
        {
            string lineage = _Story.Id("lin_");
            string freeze = _Story.Id("frz_");
            // 6 missions and 195 answers: one more than the limit of 200.
            await LineageAsync(lineage, LineageStateEnum.Frozen, _Story.Ago(1.1), 195, 6).ConfigureAwait(false);
            string mission = "";
            string? after = null;
            string[] titles = { "Tidy up the names in all tests", "Rename the tests of the checkout", "Rename the tests of the payments", "Rename the tests of the search", "Rename the tests of the reviews", "Rename the tests of the cart" };
            for (int i = 0; i < titles.Length; i++)
            {
                mission = _Story.Id("msn_");
                DateTime begun = _Story.Ago(1.1 - (0.15 * i));
                await _Story.Rows.AddAsync("missions", new Row
                {
                    ["id"] = mission, ["title"] = titles[i], ["description"] = titles[i] + ".", ["status"] = MissionStatusEnum.Complete, ["priority"] = 100, ["captain_id"] = _Story.Captains["codex-1"].Id, ["vessel_id"] = _Story.Vessels["storefront"].Id,
                    ["branch_name"] = "armada/test-names/" + mission.Substring(4), ["depends_on_mission_id"] = after, ["agent_output"] = titles[i] + ". Found more tests to rename.\n[ARMADA:RESULT] COMPLETE", ["total_runtime_ms"] = 9 * 60000L,
                    ["hop"] = Math.Min(i + 1, 4), ["lineage_depth"] = Math.Min(i + 1, 2), ["requested_by_employee_id"] = _Story.IdOf(DemoStory.Executive), ["created_utc"] = begun.AddMinutes(-2), ["started_utc"] = begun, ["completed_utc"] = begun.AddMinutes(9)
                }, _Story.By(i == 0 ? "Software Architect" : "Engineer", i == 0 ? DutyEnum.Plan : DutyEnum.Build, lineage)).ConfigureAwait(false);
                after = mission;
            }

            await _Story.Rows.AddAsync("freezes", new Row { ["id"] = freeze, ["scope_kind"] = FreezeScopeEnum.Lineage, ["scope_id"] = lineage, ["reason"] = "One request caused 201 missions and answers. The limit is 200.", ["cancel_running"] = false, ["placed_by_kind"] = "Guard", ["guard"] = GuardEnum.LineageWork, ["created_utc"] = _Story.Ago(0, 6) }).ConfigureAwait(false);
            object[] chain =
            {
                new { Kind = "Lineage", Id = lineage, Title = "Tidy up the names in all tests", EmployeeId = _Story.IdOf(DemoStory.Executive), Hop = 0, CreatedUtc = _Story.Ago(1.1) },
                new { Kind = "Mission", Id = mission, Title = "Rename the tests of the cart", EmployeeId = _Story.IdOf("Engineer"), Hop = 4, CreatedUtc = _Story.Ago(0, 8) }
            };
            async Task Guard(GuardEnum guard, GuardActionEnum action, int limit, int used, string detail, string? frozen, double days)
            {
                await _Story.Rows.AddAsync("guard_events", new Row
                {
                    ["id"] = _Story.Id("gev_"), ["guard"] = guard, ["action"] = action, ["lineage_id"] = frozen == null ? null : lineage, ["root_lineage_id"] = frozen == null ? null : lineage, ["employee_id"] = _Story.IdOf("Engineer"), ["freeze_id"] = frozen, ["limit_value"] = limit, ["used_value"] = used,
                    ["detail"] = detail, ["chain"] = frozen == null ? "[]" : JsonSerializer.Serialize(chain), ["other_employee_id"] = guard == GuardEnum.PingPong ? _Story.IdOf("Quality Judge") : null, ["created_utc"] = _Story.Ago(days)
                }).ConfigureAwait(false);
            }

            await Guard(GuardEnum.LineageWork, GuardActionEnum.FreezeLineage, 200, 201, "One request caused 201 missions and answers.", freeze, 0.25).ConfigureAwait(false);
            await Guard(GuardEnum.PingPong, GuardActionEnum.Escalate, 3, 3, "The same two employees answered each other three times without a change.", null, 8).ConfigureAwait(false);
            await Guard(GuardEnum.ReviewRounds, GuardActionEnum.Escalate, 2, 3, "The third review round began.", null, 17).ConfigureAwait(false);
            await Guard(GuardEnum.HopLimit, GuardActionEnum.Refuse, 8, 9, "The ninth hand-over was refused.", null, 23).ConfigureAwait(false);
            return lineage;
        }
    }
}
