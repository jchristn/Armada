namespace Armada.Tui.Approvals
{
    using System;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// How many decisions wait, counted as the Needs You screen lists them: those the approval queue keeps, and the other
    /// inbox items the server puts in the Decision tier (questions, disputes, guard freezes, registry keys and the like).
    /// </summary>
    public static class NeedsYouDecisions
    {
        /// <summary>
        /// The count for the header, the status bar and the dock.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static int Count(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            int others = context.Status.Inbox.Count(i => i != null && i.Tier == InboxTierEnum.Decision && ApprovalSources.FromInbox(i) == null);
            return context.Approvals.DecisionCount + others;
        }
    }
}
