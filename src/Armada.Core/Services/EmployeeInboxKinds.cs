namespace Armada.Core.Services
{
    using Armada.Core.Enums;

    /// <summary>
    /// What each kind of an employee's inbox item does (AG-5.3).
    /// </summary>
    public static class EmployeeInboxKinds
    {
        /// <summary>
        /// Whether a kind is read by a follow-up turn as a note: everything but a person's message and a completion notice, which
        /// have turns of their own.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True for a note, an assignment, a consult ticket, a finding notice, an escalation and its answer.</returns>
        public static bool IsNoteLike(InboxItemKindEnum kind)
        {
            return kind != InboxItemKindEnum.Message && kind != InboxItemKindEnum.CompletionNotice;
        }

        /// <summary>
        /// Whether a kind can go stale, and so takes an expiry: a note, a completion notice, a consult ticket and a finding notice.
        /// An assignment, an escalation and its answer, and a person's message wait until a run disposes of them.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True when it takes an expiry.</returns>
        public static bool CanGoStale(InboxItemKindEnum kind)
        {
            return kind == InboxItemKindEnum.Note || kind == InboxItemKindEnum.CompletionNotice || kind == InboxItemKindEnum.ConsultTicket || kind == InboxItemKindEnum.FindingNotice;
        }

        /// <summary>
        /// Whether a run that failed holding an item of this kind returns it for redelivery. A person's message is not: the
        /// failure is shown in their conversation, where they can send it again.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True when it is redelivered.</returns>
        public static bool IsRedelivered(InboxItemKindEnum kind)
        {
            return kind != InboxItemKindEnum.Message;
        }
    }
}
