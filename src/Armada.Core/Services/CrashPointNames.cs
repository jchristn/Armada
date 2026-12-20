namespace Armada.Core.Services
{
    /// <summary>
    /// Names of the <see cref="CrashPoints"/> placed between the writes of multi-step operations. Each name says which
    /// write has happened and which has not.
    /// </summary>
    public static class CrashPointNames
    {
        /// <summary>The Building voyage row exists; none of its missions do.</summary>
        public const string VoyageCreated = "voyage.created";

        /// <summary>Every mission of a Building voyage was written in one transaction; the voyage is not Open yet.</summary>
        public const string VoyageMissionCreated = "voyage.mission-created";

        /// <summary>
        /// After a voyage's missions are written and it moved from Building to Open, before the assignment pass.
        /// </summary>
        public const string VoyageOpened = "voyage.opened";

        /// <summary>A first-stage mission of an Open voyage was assigned (and possibly launched); every mission exists.</summary>
        public const string VoyageMissionAssigned = "voyage.mission-assigned";

        /// <summary>The agent process started; the captain's process id is not recorded yet.</summary>
        public const string LaunchBeforeProcessRecorded = "launch.before-process-recorded";

        /// <summary>A finished run is WorkProduced; none of the checks of its work has run.</summary>
        public const string CompletionRecorded = "completion.recorded";

        /// <summary>A stage handoff prepared its dependent stages in memory; none is written.</summary>
        public const string HandoffPlanned = "handoff.planned";

        /// <summary>A stage handoff wrote every dependent stage's branch and handoff note in one transaction.</summary>
        public const string HandoffWritten = "handoff.written";

        /// <summary>An Architect fan-out was computed in memory; none of its rows is written.</summary>
        public const string FanOutPlanned = "fanout.planned";

        /// <summary>
        /// An Architect fan-out (every slice, stage, rewiring and the completion mark) was written in one transaction; its
        /// envelope events are not recorded yet.
        /// </summary>
        public const string FanOutWritten = "fanout.written";

        /// <summary>The merge queue pushed the verified commit; the entry is not marked Landed.</summary>
        public const string MergeQueuePushed = "mergequeue.pushed";

        /// <summary>The merge entry is Landed; the mission is not marked Complete.</summary>
        public const string MergeQueueEntryLanded = "mergequeue.entry-landed";

        /// <summary>A recovery incident was created; its failure kind is not recorded yet.</summary>
        public const string RecoveryIncidentCreated = "recovery.incident-created";

        /// <summary>A rescue mission was created; the incident does not reference it yet.</summary>
        public const string RecoveryRescueCreated = "recovery.rescue-created";

        /// <summary>A turn is stored as Queued; the dispatcher has not seen it.</summary>
        public const string TurnQueued = "turn.queued";

        /// <summary>A turn is Running and holds its captain's slot; its run token is not minted and no model started.</summary>
        public const string TurnAdmitted = "turn.admitted";

        /// <summary>A turn's run token is minted; the model has not answered.</summary>
        public const string TurnTokenMinted = "turn.token-minted";

        /// <summary>A turn's reply is stored; the turn is still Running.</summary>
        public const string TurnReplyStored = "turn.reply-stored";

        /// <summary>An item is in an employee's inbox; its message is not in the conversation and no turn was started for it.</summary>
        public const string InboxItemFiled = "inbox.item-filed";

        /// <summary>A person's message and its inbox item are stored; no turn was started for them.</summary>
        public const string InboxMessageStored = "inbox.message-stored";

        /// <summary>A running turn was handed its inbox items; the conversation holds no place for the reply.</summary>
        public const string InboxItemsDelivered = "inbox.items-delivered";

        /// <summary>The inbox items of a turn are done; the turn itself is still Running.</summary>
        public const string InboxItemsDone = "inbox.items-done";

        /// <summary>The new state of tracked work is stored with its milestones; none of them is posted.</summary>
        public const string WorkStateStored = "work.state-stored";

        /// <summary>A milestone of tracked work is in the conversation; it still counts as to be posted.</summary>
        public const string WorkMilestonePosted = "work.milestone-posted";

        /// <summary>The completion notice of ended work is filed; its milestone still counts as to be posted.</summary>
        public const string WorkNoticeFiled = "work.notice-filed";

        /// <summary>A Publish mission is recorded on its release; the mission does not exist yet.</summary>
        public const string PublishMissionRecorded = "publish.mission-recorded";

        /// <summary>A push was written down as begun; the captain has no key and nothing was pushed.</summary>
        public const string PublishPushStarted = "publish.push-started";

        /// <summary>A registry took a package; its publish intent does not say so yet.</summary>
        public const string PublishPushed = "publish.pushed";

        /// <summary>A registry took the images of a container for some platforms; the index is not pushed.</summary>
        public const string PublishPartPushed = "publish.part-pushed";

        /// <summary>A Harbor wrote down that a push begins; nothing was pushed.</summary>
        public const string HarborPushBegun = "publish.harbor-push-begun";

        /// <summary>A push on a Harbor ended; its record and the Admiral do not say so yet.</summary>
        public const string HarborPushEnded = "publish.harbor-push-ended";

        /// <summary>The tag of a release is at the remote; the release does not say so yet.</summary>
        public const string ReleaseTagPushed = "release.tag-pushed";

        /// <summary>The branch of a release joined the merge queue; the release does not say so yet.</summary>
        public const string ReleaseMergeQueued = "release.merge-queued";

        /// <summary>A notification delivery is stored as Pending; no request was sent.</summary>
        public const string NotificationDeliveryQueued = "notification.delivery-queued";

        /// <summary>A wake row is written for its order and due instant; the order's next due instant is not moved yet.</summary>
        public const string WakeClaimed = "wake.claimed";

        /// <summary>A wake names the inbox item its turn will read; the item is not filed yet.</summary>
        public const string WakeItemPlanned = "wake.item-planned";

        /// <summary>A wake's item is filed for the employee's turn; the wake is still Claimed.</summary>
        public const string WakeTurnFiled = "wake.turn-filed";

        /// <summary>A wake's outcome is stored; the order's interval, hold and failure count are not updated yet.</summary>
        public const string WakeOutcomeStored = "wake.outcome-stored";

        /// <summary>A trigger's fire is logged; the wake or item it starts is not requested yet (AG-5.7).</summary>
        public const string TriggerFired = "trigger.fired";

        /// <summary>A notification request was sent; its outcome is not stored.</summary>
        public const string NotificationSent = "notification.sent";
    }
}
