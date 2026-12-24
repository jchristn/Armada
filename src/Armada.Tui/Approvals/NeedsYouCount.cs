namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// How many items wait in Needs You: one count for the header, the status bar, the dock and the sidebar's badge, so
    /// that no two places say different numbers (the dashboard's sidebar counts the same items).
    /// </summary>
    public static class NeedsYouCount
    {
        /// <summary>
        /// The count of every item that waits in Needs You: decisions, problems and notices, and an approval that arrived
        /// live before the next read of the inbox lists it.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static int Waiting(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<InboxItem> inbox = context.Status.Inbox.Where(i => i != null).ToList();
            HashSet<string> listed = new HashSet<string>(inbox.Select(i => ApprovalSources.FromInbox(i)?.Key).Where(k => k != null).Select(k => k!), StringComparer.Ordinal);
            return inbox.Count + context.Approvals.Items.Count(a => !listed.Contains(a.Key));
        }
    }
}
