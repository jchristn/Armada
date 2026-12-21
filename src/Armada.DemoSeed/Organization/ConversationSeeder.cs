namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Seeds conversations with employees that have an office.
    /// </summary>
    public sealed class ConversationSeeder
    {
        private readonly DemoStory _Story;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">Story.</param>
        public ConversationSeeder(DemoStory story)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
        }

        /// <summary>
        /// Seed the small conversations.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            string shop = await SmallAsync(DemoStory.Executive, "What shipped last week?", 6, new[]
            {
                "What shipped last week?",
                "Nine changes landed. The ones that customers notice:\n\n| Change | Repository |\n|---|---|\n| The menu works with the keyboard | storefront |\n| A refused voucher says why | storefront |\n| The delivery page is half as long | help-center |\n\nOne is stuck: the wide dialog of the design kit is wider than a phone. The Engineer has it again.",
                "Good. Please make the voucher limit count for each customer.",
                "Done: I gave it to the Engineer with the steps to see the problem. It is the first thing in the backlog."
            }).ConfigureAwait(false);
            await SmallAsync(EmployeeSeedService.ExecutiveName, "Where do I see what a change cost?", 12, new[]
            {
                "Where do I see what a change cost?",
                "Open the mission and look at **Cost and timing**. For a whole request, open its lineage: it adds up every mission and every answer. Over weeks, **Insights > Capacity** shows it for each employee, model and login."
            }).ConfigureAwait(false);

            string decided = _Story.Id("aap_");
            await _Story.Rows.AddAsync("proposals", new Row
            {
                ["id"] = decided, ["conversation_id"] = shop, ["tool_name"] = "create_employee", ["arguments_text"] = "{\"name\":\"Sales Engineer\",\"duties\":[\"Build\",\"Release\"]}", ["summary_text"] = "Hire Sales Engineer", ["source"] = ProposalSourceEnum.Captain, ["status"] = ProposalStatusEnum.Rejected,
                ["reason_text"] = "Two shops asked for help with their own pages.", ["decision_reason"] = "Not now. Let the Engineer do it, and tell me if it takes more than a day a week.", ["decided_by_user_id"] = _Story.People.OwnerId, ["decided_utc"] = _Story.Ago(5.5), ["created_utc"] = _Story.Ago(5.9)
            }, _Story.By(DemoStory.Executive, DutyEnum.Converse, null)).ConfigureAwait(false);
        }

        /// <summary>
        /// Write a conversation.
        /// </summary>
        /// <param name="id">Its id.</param>
        /// <param name="employee">Who answers.</param>
        /// <param name="title">Title.</param>
        /// <param name="lineage">Lineage of the turns, or null.</param>
        /// <param name="begun">Time of the first message.</param>
        /// <param name="texts">Messages: the person writes the first one, then they take turns.</param>
        /// <returns>Task.</returns>
        public async Task AddAsync(string id, string employee, string title, string? lineage, DateTime begun, string[] texts)
        {
            ArgumentNullException.ThrowIfNull(texts);
            DateTime last = begun.AddMinutes(7 * texts.Length);
            string captain = _Story.Captains["claude-1"].Id;
            await _Story.Rows.AddAsync("conversations", new Row
            {
                ["id"] = id, ["user_id"] = _Story.People.OwnerId, ["title"] = title, ["captain_id"] = captain, ["employee_id"] = _Story.IdOf(employee), ["message_count"] = texts.Length, ["last_message_utc"] = last, ["created_utc"] = begun, ["last_update_utc"] = last
            }).ConfigureAwait(false);
            for (int i = 0; i < texts.Length; i++)
            {
                bool person = i % 2 == 0;
                string message = _Story.Id("amg_");
                DateTime at = begun.AddMinutes(7 * i);
                await _Story.Rows.AddAsync("conversation_messages", new Row
                {
                    ["id"] = message, ["user_id"] = _Story.People.OwnerId, ["conversation_id"] = id, ["sequence"] = i + 1, ["role"] = person ? ConversationMessageRoleEnum.User : ConversationMessageRoleEnum.Assistant, ["kind"] = ConversationMessageKindEnum.Text, ["content_text"] = texts[i],
                    ["captain_id"] = person ? null : captain, ["duration_ms"] = person ? null : 5200 + (texts[i].Length * 9), ["ttft_ms"] = person ? null : 900, ["input_tokens"] = person ? null : 8200 + (i * 700), ["output_tokens"] = person ? null : texts[i].Length / 4, ["created_utc"] = at
                }).ConfigureAwait(false);
                if (!person)
                    await _Story.Rows.AddAsync("turns", new Row
                    {
                        ["id"] = _Story.Id("trn_"), ["kind"] = TurnKindEnum.Message, ["state"] = TurnStateEnum.Finished, ["conversation_id"] = id, ["reply_message_id"] = message, ["hop"] = 0, ["captain_id"] = captain, ["created_utc"] = at.AddSeconds(-9), ["started_utc"] = at.AddSeconds(-8), ["ended_utc"] = at
                    }, _Story.By(employee, DutyEnum.Converse, lineage)).ConfigureAwait(false);
            }
        }

        private async Task<string> SmallAsync(string employee, string title, double days, string[] texts)
        {
            string id = _Story.Id("ath_");
            await AddAsync(id, employee, title, null, _Story.Ago(days), texts).ConfigureAwait(false);
            return id;
        }
    }
}
