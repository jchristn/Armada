namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads a turn of a conversation as the run that the delivery planner judges, and decides whether a signed-in person
    /// started it. What it cannot tell counts as not started by a person.
    /// </summary>
    public static class SecretTurnReader
    {
        // How many answered permission prompts in a row are followed back to the message that began the work.
        private const int _MaxAnswers = 100;
        private const string _AskAgain = " Ask the person to write the request in this conversation in Armada, and get the secret in that turn.";

        /// <summary>
        /// Describe a turn.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="turn">Turn.</param>
        /// <param name="harborId">The Harbor it runs on, or null for the Admiral's host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The run.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database or turn is null.</exception>
        public static async Task<SecretRun> ReadAsync(DatabaseDriver database, Turn turn, string? harborId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(turn);
            string? refusal = await FindRefusalAsync(database, turn, token).ConfigureAwait(false);
            return new SecretRun
            {
                TenantId = turn.TenantId,
                Kind = SecretRunKindEnum.Turn,
                RunId = turn.ConversationId ?? turn.Id,
                EmployeeId = turn.EmployeeId,
                Duty = DutyEnum.Converse,
                HarborId = harborId,
                LineageId = turn.LineageId,
                OnDemand = true,
                StartedByPerson = refusal == null,
                NotByPerson = refusal
            };
        }

        private static async Task<string?> FindRefusalAsync(DatabaseDriver database, Turn turn, CancellationToken token)
        {
            Turn? asked = turn;
            for (int step = 0; step < _MaxAnswers && asked != null; step++)
            {
                if (String.IsNullOrEmpty(asked.ConversationId)) return "This turn answers a consult or a wake and no person in a conversation, so it receives no secrets." + _AskAgain;
                List<EmployeeInboxItem> held = await ReadHeldAsync(database, asked, token).ConfigureAwait(false);
                string? outside = await FindOutsiderAsync(database, held, token).ConfigureAwait(false);
                if (outside != null) return "This turn " + outside + ", and a request from outside Armada receives no secrets." + _AskAgain;
                if (asked.Kind == TurnKindEnum.Message) return await HasActiveSenderAsync(database, asked, held, token).ConfigureAwait(false) ? null : "No signed-in person of this tenant started this turn, so it receives no secrets." + _AskAgain;
                if (asked.Kind != TurnKindEnum.FollowUp) break;
                asked = await ReadAskingTurnAsync(database, asked, held, token).ConfigureAwait(false);
            }

            return "Armada started this turn itself (a wake, a report or an answer to a proposal), and no person asked in it, so it receives no secrets." + _AskAgain;
        }

        private static async Task<List<EmployeeInboxItem>> ReadHeldAsync(DatabaseDriver database, Turn turn, CancellationToken token)
        {
            List<EmployeeInboxItem> held = await database.EmployeeInbox.EnumerateByTurnAsync(turn.Id, token).ConfigureAwait(false);
            if (turn.InboxItemId == null || held.Any(i => i.Id == turn.InboxItemId)) return held;
            EmployeeInboxItem? own = await database.EmployeeInbox.ReadAsync(turn.InboxItemId, token).ConfigureAwait(false);
            if (own != null) held.Add(own);
            return held;
        }

        private static bool IsMessage(EmployeeInboxItem item)
        {
            return item.Kind == InboxItemKindEnum.Message && item.MessageId != null && item.SenderEmployeeId == null;
        }

        private static async Task<bool> HasActiveSenderAsync(DatabaseDriver database, Turn turn, List<EmployeeInboxItem> held, CancellationToken token)
        {
            foreach (string sender in held.Where(IsMessage).Select(i => i.SenderUserId ?? turn.UserId).Where(u => !String.IsNullOrEmpty(u)).Distinct(StringComparer.Ordinal))
                if ((await database.Users.ReadAsync(turn.TenantId, sender, token).ConfigureAwait(false))?.Active == true) return true;
            return false;
        }

        // One word from outside is enough: the model reads all of them as one request.
        private static async Task<string?> FindOutsiderAsync(DatabaseDriver database, List<EmployeeInboxItem> held, CancellationToken token)
        {
            if (held.Count == 0) return null;
            if (held.Any(i => i.DedupeKey?.StartsWith("trigger:", StringComparison.Ordinal) == true)) return "carries what a trigger sent";
            List<string> messages = held.Where(i => i.MessageId != null).Select(i => i.MessageId!).ToList();
            if (messages.Count > 0 && (await database.ChatEvents.EnumerateByMessagesAsync(messages, token).ConfigureAwait(false)).Count > 0) return "answers a message of a chat service (Slack or Teams)";
            List<string> items = held.Select(i => i.Id).ToList();
            foreach (Wake wake in await database.Wakes.EnumerateByInboxItemsAsync(items, token).ConfigureAwait(false))
            {
                switch (wake.Source)
                {
                    case WakeSourceEnum.Webhook: return "was started by a webhook";
                    case WakeSourceEnum.Event: return "was started by an event trigger";
                    case WakeSourceEnum.GitHub: return "was started by a GitHub trigger";
                    case WakeSourceEnum.Chat: return "answers a message of a chat service (Slack or Teams)";
                }
            }

            return (await database.AgentTasks.EnumerateByInboxItemsAsync(items, token).ConfigureAwait(false)).Any(t => t.CallerKind == AgentTaskCallerKindEnum.Peer) ? "answers an agent outside Armada" : null;
        }

        // A turn that stopped at a permission prompt goes on in a new one once a person answers. That one is the same request.
        private static async Task<Turn?> ReadAskingTurnAsync(DatabaseDriver database, Turn turn, List<EmployeeInboxItem> held, CancellationToken token)
        {
            foreach (EmployeeInboxItem item in held.Where(i => i.DedupeKey?.StartsWith(CliPermissionService.AnswerNoteKey, StringComparison.Ordinal) == true))
            {
                CliPermissionRequest? request = await database.CliPermissionRequests.ReadAsync(item.DedupeKey!.Substring(CliPermissionService.AnswerNoteKey.Length), token).ConfigureAwait(false);
                if (request == null || request.TenantId != turn.TenantId || request.ConversationId != turn.ConversationId) continue;
                if (request.DecisionSource != CliPermissionDecisionSourceEnum.Approver || String.IsNullOrEmpty(request.DecidedByUserId)) continue;
                Turn? asking = await database.Turns.ReadStartedByAsync(turn.TenantId, turn.ConversationId!, request.CreatedUtc, token).ConfigureAwait(false);
                if (asking != null && asking.Id != turn.Id && asking.EmployeeId == turn.EmployeeId) return asking;
            }

            return null;
        }
    }
}
