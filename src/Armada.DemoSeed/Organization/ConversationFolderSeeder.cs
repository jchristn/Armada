namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Threading.Tasks;

    /// <summary>
    /// Seeds the folders in which the owner of the history keeps conversations with the executive, and files some there.
    /// </summary>
    public sealed class ConversationFolderSeeder
    {
        private readonly DemoStory _Story;

        /// <summary>
        /// Create the seeder.
        /// </summary>
        /// <param name="story">Story.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="story"/> is null.</exception>
        public ConversationFolderSeeder(DemoStory story)
        {
            _Story = story ?? throw new ArgumentNullException(nameof(story));
        }

        /// <summary>
        /// Seed. The conversations of the other parts exist by then.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task SeedAsync()
        {
            string checkout = await FolderAsync("Checkout", null, 0, false).ConfigureAwait(false);
            string refunds = await FolderAsync("Refunds", checkout, 0, false).ConfigureAwait(false);
            string payments = await FolderAsync("Payment methods", checkout, 1, true).ConfigureAwait(false);
            string weekly = await FolderAsync("Weekly reviews", null, 1, false).ConfigureAwait(false);
            await FolderAsync("Ideas", null, 2, true).ConfigureAwait(false);

            await _Story.Rows.ExecuteAsync("UPDATE conversations SET folder_id = @folder, folder_position = 0 WHERE title = 'Partial refunds'", new Row { ["folder"] = refunds }).ConfigureAwait(false);
            await _Story.Rows.ExecuteAsync("UPDATE conversations SET folder_id = @folder, folder_position = 0 WHERE title = 'What shipped last week?'", new Row { ["folder"] = weekly }).ConfigureAwait(false);
            await TalkAsync("Refunds after 90 days", refunds, 1, 2, "Can a customer still get a refund after 90 days?", "Not today: `checkout-api` refuses it. Two shops asked for it, so I put the question to you in **Needs You**.").ConfigureAwait(false);
            await TalkAsync("Vouchers at checkout", checkout, 0, 9, "Why do vouchers fail so often at checkout?", "Most of them are expired. The page now says so, and names the date. The rest are vouchers of another shop.").ConfigureAwait(false);
            await TalkAsync("Pay by bank transfer", payments, 0, 15, "How much work is paying by bank transfer?", "About a week: an account for each shop, matching what arrives to the orders, and a reminder after ten days.").ConfigureAwait(false);
            await TalkAsync("The week before the sale", weekly, 1, 13, "Are we ready for the sale?", "Yes. The load test passed at three times the usual traffic, and nothing is planned to land that day.").ConfigureAwait(false);
        }

        private async Task<string> FolderAsync(string name, string? parent, int position, bool collapsed)
        {
            string id = _Story.Id("cfl_");
            await _Story.Rows.AddAsync("conversation_folders", new Row
            {
                ["id"] = id, ["user_id"] = _Story.People.OwnerId, ["employee_id"] = _Story.IdOf(DemoStory.Executive), ["parent_folder_id"] = parent, ["name"] = name, ["position"] = position, ["collapsed"] = collapsed ? 1 : 0, ["created_utc"] = _Story.Ago(20)
            }).ConfigureAwait(false);
            return id;
        }

        private async Task TalkAsync(string title, string folder, int position, double days, string question, string answer)
        {
            string id = _Story.Id("ath_");
            await new ConversationSeeder(_Story).AddAsync(id, DemoStory.Executive, title, null, _Story.Ago(days), new[] { question, answer }).ConfigureAwait(false);
            await _Story.Rows.ExecuteAsync("UPDATE conversations SET folder_id = @folder, folder_position = @position WHERE id = @id", new Row { ["folder"] = folder, ["position"] = position, ["id"] = id }).ConfigureAwait(false);
        }
    }
}
