namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Services;

    /// <summary>
    /// The items of publishing in Needs You: a version to approve, a registry key that ends, and repositories left for a person to update.
    /// </summary>
    public static class PublishingInbox
    {
        #region Public-Methods

        /// <summary>
        /// The name of the kind, or null when the item is not one of publishing.
        /// </summary>
        /// <param name="kind">Kind of the inbox item.</param>
        /// <returns>English catalog text, or null.</returns>
        public static string? Label(string? kind)
        {
            switch (kind)
            {
                case InboxItemKinds.ReleaseApproval: return "Release approval";
                case InboxItemKinds.KeyExpiry: return "Registry key expires";
                case InboxItemKinds.PropagationLeft: return "Update by hand";
                default: return null;
            }
        }

        /// <summary>
        /// What a person can do with an item, by key.
        /// </summary>
        /// <param name="item">Inbox item, or null.</param>
        /// <returns>Keys and their labels; empty when the item is not one of publishing.</returns>
        public static List<KeyValuePair<string, string>> Keys(InboxItem? item)
        {
            List<KeyValuePair<string, string>> keys = new List<KeyValuePair<string, string>>();
            switch (item?.Kind)
            {
                case InboxItemKinds.ReleaseApproval:
                    keys.Add(new KeyValuePair<string, string>("a", "Approve..."));
                    keys.Add(new KeyValuePair<string, string>("d", "Reject"));
                    keys.Add(new KeyValuePair<string, string>("x", "Read all of it"));
                    break;
                case InboxItemKinds.KeyExpiry:
                    keys.Add(new KeyValuePair<string, string>("e", "Replace the key"));
                    if (!String.IsNullOrEmpty(item.RegistryKey?.KeyPageUrl)) keys.Add(new KeyValuePair<string, string>("o", "Open the key page"));
                    break;
                case InboxItemKinds.PropagationLeft:
                    keys.Add(new KeyValuePair<string, string>("a", "Say it is done"));
                    break;
                default: break;
            }

            return keys;
        }

        /// <summary>
        /// Act on a key. Every act opens a form or a question first; none is done by the key alone.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <param name="item">Item.</param>
        /// <param name="key">Key.</param>
        /// <returns>True when the key belongs to the item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Decide(TuiContext context, ApprovalItem item, char key)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(item);
            InboxItem? inbox = item.Inbox;
            if (inbox == null || String.IsNullOrEmpty(inbox.EntityId) || !Keys(inbox).Exists(k => k.Key == key.ToString())) return false;
            Action refresh = context.Status.RefreshInbox;
            switch (inbox.Kind)
            {
                case InboxItemKinds.ReleaseApproval:
                    ReleaseApprovalDialogs approvals = new ReleaseApprovalDialogs(context);
                    if (key == 'a') approvals.Ask(inbox.EntityId, refresh);
                    else if (key == 'd') approvals.AskReject(inbox.EntityId, refresh);
                    else approvals.Open(inbox.EntityId);
                    return true;
                case InboxItemKinds.KeyExpiry:
                    if (key == 'o') context.External.OpenUrl(inbox.RegistryKey!.KeyPageUrl!);
                    else new SecretDialogs(context).Replace(new Secret { Id = inbox.EntityId, Name = inbox.EntityName ?? inbox.EntityId }, refresh);
                    return true;
                default:
                    new ReleaseRunDialogs(context).Settle(inbox.EntityId, refresh);
                    return true;
            }
        }

        #endregion
    }
}
