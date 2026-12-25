namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hiring;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Services;

    /// <summary>
    /// The name of each kind in Needs You and its single-key decisions. Thread-safe (stateless).
    /// </summary>
    public static class ApprovalKeys
    {
        #region Private-Members

        private static readonly string[] _OwnKeys = new[] { "retry_landing", "restart", "resume", "pause" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether an item is a hire request, which a person may change before approving it.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>True for a hire request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the item is null.</exception>
        public static bool IsHire(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return item.Kind == ApprovalKindEnum.Proposal && (item.Proposal?.ToolName ?? item.ToolName) == HiringService.Tool;
        }

        /// <summary>
        /// Name of an item's kind.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>English label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static string Label(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            switch (item.Kind)
            {
                case ApprovalKindEnum.Proposal: return "Proposal";
                case ApprovalKindEnum.MissionReview: return "Mission review";
                case ApprovalKindEnum.DeploymentApproval: return "Deployment approval";
                case ApprovalKindEnum.FailedLanding: return "Failed landing";
                case ApprovalKindEnum.StalledCaptain: return "Stalled captain";
                case ApprovalKindEnum.CliPermission: return "CLI permission";
                case ApprovalKindEnum.FailedMission: return "Failed mission";
                case ApprovalKindEnum.ModelAlert: return "Model alert";
                default: break;
            }

            string? feedback = FeedbackApprovals.Label(item.Inbox);
            if (feedback != null) return feedback;
            switch (item.Inbox?.Kind)
            {
                case InboxItemKinds.MergeFailed: return "Failed merge";
                case InboxItemKinds.DeploymentFailed: return "Failed deployment";
                case InboxItemKinds.SelectionBlocked: return "No captain free";
                case InboxItemKinds.TurnWaiting: return "Unanswered message";
                case InboxItemKinds.CardChanged: return "Changed Agent Card";
                case InboxItemKinds.BackgroundJobFailed: return "Failed job";
                case InboxItemKinds.WakeAttention: return "Wake needs you";
                default: return PublishingInbox.Label(item.Inbox?.Kind) ?? "Other";
            }
        }

        /// <summary>
        /// Decision keys of an item, most used first.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Key and label pairs.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static List<KeyValuePair<string, string>> For(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            List<KeyValuePair<string, string>> keys = new List<KeyValuePair<string, string>>();
            switch (item.Kind)
            {
                case ApprovalKindEnum.Proposal:
                    Add(keys, "a", "Approve");
                    Add(keys, "d", "Deny");
                    Add(keys, "x", "Details");
                    if (IsHire(item)) Add(keys, "e", "Edit");
                    Add(keys, "A", "Approve and allow from now on");
                    break;
                case ApprovalKindEnum.MissionReview:
                    Add(keys, "a", "Approve");
                    Add(keys, "c", "Conditionally Approve");
                    Add(keys, "m", "More Work Required");
                    Add(keys, "d", "Deny");
                    break;
                case ApprovalKindEnum.DeploymentApproval:
                    Add(keys, "a", "Approve");
                    Add(keys, "d", "Deny");
                    break;
                case ApprovalKindEnum.FailedLanding:
                    Add(keys, "l", "Retry Landing");
                    break;
                case ApprovalKindEnum.StalledCaptain:
                    Add(keys, "s", "Stop");
                    Add(keys, "R", "Recall");
                    Add(keys, "t", "Restart");
                    break;
                case ApprovalKindEnum.CliPermission:
                    if (item.CliPermission == null || !item.CliPermission.CanDecide) return keys;
                    Add(keys, "a", "Allow once");
                    if (item.CliPermission.CanRemember) Add(keys, "A", "Allow and remember");
                    if (item.CliPermission.CanAllowForConversation) Add(keys, "b", "Allow for this conversation");
                    Add(keys, "d", "Deny");
                    break;
                case ApprovalKindEnum.FailedMission:
                    Add(keys, "t", "Restart");
                    break;
                case ApprovalKindEnum.ModelAlert:
                    Add(keys, "a", "Suggested actions");
                    break;
                default:
                    keys.AddRange(PublishingInbox.Keys(item.Inbox));
                    if (item.Inbox?.Kind != InboxItemKinds.WakeAttention) break;
                    Add(keys, "u", "Resume the order");
                    Add(keys, "p", "Pause the order");
                    break;
            }

            foreach (KeyValuePair<char, InboxAnswerWords> answer in OtherAnswers(item)) Add(keys, answer.Key.ToString(), answer.Value.Label);
            keys.AddRange(FeedbackApprovals.Keys(item.Inbox));
            Add(keys, "z", "Snooze");
            return keys;
        }

        /// <summary>
        /// Every option the item declares that has no key of its own above, with its key: x cancels, and any other is numbered.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <returns>Key and words of each.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static List<KeyValuePair<char, InboxAnswerWords>> OtherAnswers(ApprovalItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            List<KeyValuePair<char, InboxAnswerWords>> others = new List<KeyValuePair<char, InboxAnswerWords>>();
            foreach (InboxAnswerWords words in InboxAnswerWords.For(item.Inbox))
            {
                if (_OwnKeys.Contains(words.Option)) continue;
                others.Add(new KeyValuePair<char, InboxAnswerWords>(words.Option == "cancel" ? 'x' : (char)('1' + others.Count), words));
            }

            return others;
        }

        #endregion

        #region Private-Methods

        private static void Add(List<KeyValuePair<string, string>> keys, string key, string label)
        {
            keys.Add(new KeyValuePair<string, string>(key, label));
        }

        #endregion
    }
}
