namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The Inbox section of a run's prompt (AG-5.3): at most <see cref="MaxItems"/> items, urgent first and then oldest first,
    /// long bodies trimmed, and a line that sends the run to read_incoming for the rest.
    /// </summary>
    public static class InboxSection
    {
        #region Public-Members

        /// <summary>
        /// Most items a run is handed at once.
        /// </summary>
        public const int MaxItems = 50;

        /// <summary>
        /// Most characters of one body in the section; read_incoming has the rest. A wake is never cut.
        /// </summary>
        public const int MaxBodyLength = 2000;

        /// <summary>
        /// The longest notice of finished work that a turn reads: the whole report of a researcher and what to do with it.
        /// </summary>
        public const int MaxNoticeLength = 20000;

        private const int _EndLength = 500;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Order items the way a run reads them: urgent first, then oldest first.
        /// </summary>
        /// <param name="items">Items.</param>
        /// <returns>The items in order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when items is null.</exception>
        public static List<EmployeeInboxItem> Order(IEnumerable<EmployeeInboxItem> items)
        {
            ArgumentNullException.ThrowIfNull(items);
            return items.OrderBy(i => i.Urgency == InboxUrgencyEnum.Urgent ? 0 : 1).ThenBy(i => i.CreatedUtc).ThenBy(i => i.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// The notes a run reads for the items it holds, in order. A plain note or notice reads as it was filed; the other kinds
        /// say what they are, their id (for ack_incoming_item) and whether they are urgent.
        /// </summary>
        /// <param name="held">Items the run holds.</param>
        /// <param name="moreWaiting">How many items still wait beyond these.</param>
        /// <returns>The notes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when held is null.</exception>
        public static List<string> Notes(IEnumerable<EmployeeInboxItem> held, long moreWaiting)
        {
            ArgumentNullException.ThrowIfNull(held);
            List<string> notes = new List<string>();
            foreach (EmployeeInboxItem item in Order(held).Where(i => !String.IsNullOrWhiteSpace(i.Body)))
            {
                // A wake keeps its own limits, and it ends with how to report its outcome. Cut off, every long wake would go unreported.
                bool wake = item.DedupeKey != null && item.DedupeKey.StartsWith(WakeScheduler.DedupePrefix, StringComparison.Ordinal);
                string body = wake ? item.Body!.Trim() : Trim(item.Body!, item.Kind == InboxItemKindEnum.CompletionNotice ? MaxNoticeLength : MaxBodyLength);
                bool plain = (item.Kind == InboxItemKindEnum.Note || item.Kind == InboxItemKindEnum.CompletionNotice || item.Kind == InboxItemKindEnum.Message) && item.Urgency == InboxUrgencyEnum.Normal;
                if (plain) notes.Add(body);
                else notes.Add("[" + Label(item.Kind) + (item.Urgency == InboxUrgencyEnum.Urgent ? ", urgent" : String.Empty) + ", " + item.Id + "] " + body);
            }

            if (moreWaiting > 0)
                notes.Add(moreWaiting + " more item(s) wait in your inbox. Call read_incoming to read them, and ack_incoming_item when you have dealt with one.");
            return notes;
        }

        /// <summary>
        /// Plain words for a kind.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>The words.</returns>
        public static string Label(InboxItemKindEnum kind)
        {
            return kind switch
            {
                InboxItemKindEnum.Message => "Message",
                InboxItemKindEnum.Note => "Note",
                InboxItemKindEnum.CompletionNotice => "Work finished",
                InboxItemKindEnum.Assignment => "Assignment",
                InboxItemKindEnum.ConsultTicket => "Question for you",
                InboxItemKindEnum.FindingNotice => "Finding",
                InboxItemKindEnum.Escalation => "Escalation",
                InboxItemKindEnum.EscalationAnswer => "Answer to your escalation",
                _ => kind.ToString()
            };
        }

        #endregion

        #region Private-Methods

        private static string Trim(string body, int max)
        {
            string text = body.Trim();
            if (text.Length <= max) return text;
            // Both ends stay: a request ends with what Armada says about it, and a long request must not push that out.
            return UntrustedContent.KeepBoundaries(text.Substring(0, max - _EndLength)) + "\n... (trimmed; read_incoming has all of it) ...\n" + UntrustedContent.KeepBoundaries(text.Substring(text.Length - _EndLength));
        }

        #endregion
    }
}
