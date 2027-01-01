namespace Armada.Core.Services.Localization
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Reflection;
    using Armada.Core.Models;

    /// <summary>
    /// Every sentence the server writes for a person on a push, an inbox item or a push test. Each template is a phrase key
    /// of the shared catalog (<c>src/Armada.Core/Resources/i18n</c>), translated in every locale, so a client
    /// words the sentence in its own language. A push or an inbox item can only be built from this list. A new sentence is
    /// a constant here plus its translations; <c>Services.ServerMessages</c> fails without them. Thread safe.
    /// </summary>
    public static class ServerMessages
    {
        #region Public-Members

        /// <summary>Push title: a mission waits for review.</summary>
        public const string ReviewNeeded = "Review needed";

        /// <summary>Push body.</summary>
        public const string ReviewNeededBody = "Mission \"{{mission}}\" is awaiting review.";

        /// <summary>Push title.</summary>
        public const string LandingFailed = "Landing failed";

        /// <summary>Push body.</summary>
        public const string LandingFailedBody = "The work of mission \"{{mission}}\" could not be landed.";

        /// <summary>Push title.</summary>
        public const string MissionFailed = "Mission failed";

        /// <summary>Push body.</summary>
        public const string MissionFailedBody = "Mission \"{{mission}}\" failed.";

        /// <summary>Push title.</summary>
        public const string TieredUp = "Mission tiered up";

        /// <summary>Push body, when the new captain is not known.</summary>
        public const string TieredUpBody = "Mission \"{{mission}}\" moved up its ladder.";

        /// <summary>Push body.</summary>
        public const string TieredUpToBody = "Mission \"{{mission}}\" moved to captain \"{{captain}}\".";

        /// <summary>Push title.</summary>
        public const string RecoveryExhausted = "Recovery exhausted";

        /// <summary>Push body.</summary>
        public const string RecoveryExhaustedBody = "Mission \"{{mission}}\" did not land after its rescue attempts ({{attempts}}) and needs a person.";

        /// <summary>Push title.</summary>
        public const string VoyageComplete = "Voyage complete";

        /// <summary>Push body.</summary>
        public const string VoyageCompleteBody = "Voyage \"{{voyage}}\" finished.";

        /// <summary>Push title.</summary>
        public const string VoyageFailed = "Voyage failed";

        /// <summary>Push body.</summary>
        public const string VoyageFailedBody = "Voyage \"{{voyage}}\" finished with failures.";

        /// <summary>Push title.</summary>
        public const string CaptainStalled = "Captain stalled";

        /// <summary>Push body.</summary>
        public const string CaptainStalledBody = "Captain \"{{captain}}\" is stalled and may need recovery.";

        /// <summary>Push title.</summary>
        public const string DeploymentApproval = "Deployment approval";

        /// <summary>Push body.</summary>
        public const string DeploymentApprovalBody = "A deployment to \"{{environment}}\" is waiting for approval.";

        /// <summary>Push title.</summary>
        public const string PermissionRequested = "Permission requested";

        /// <summary>Push body.</summary>
        public const string PermissionCaptainSummaryBody = "Captain \"{{captain}}\" wants to use {{tool}}: {{summary}}";

        /// <summary>Push body.</summary>
        public const string PermissionCaptainBody = "Captain \"{{captain}}\" wants to use {{tool}}.";

        /// <summary>Push body.</summary>
        public const string PermissionSummaryBody = "A captain wants to use {{tool}}: {{summary}}";

        /// <summary>Push body.</summary>
        public const string PermissionBody = "A captain wants to use {{tool}}.";

        /// <summary>Push title.</summary>
        public const string ModelAlert = "Model alert";

        /// <summary>Push title.</summary>
        public const string LoginExpired = "Runtime login expired";

        /// <summary>Push title.</summary>
        public const string LoginSignedOut = "Runtime login signed out";

        /// <summary>Push body.</summary>
        public const string LoginSignedOutBody = "Login \"{{login}}\" ({{runtime}}) needs a new sign-in; its idle captains are held until it verifies.";

        /// <summary>Push title.</summary>
        public const string LoginRenewalFailing = "Runtime login renewal failing";

        /// <summary>Push body.</summary>
        public const string LoginRenewalFailingBody = "Login \"{{login}}\" could not renew its sign-in. Its usage may go stale; verify it or sign in again.";

        /// <summary>Push title.</summary>
        public const string ApprovalNeeded = "Approval needed";

        /// <summary>Push body.</summary>
        public const string AskProposalBody = "An executive proposes: {{summary}}";

        /// <summary>Push title.</summary>
        public const string BriefFiled = "A new brief";

        /// <summary>Push title, and the title of the Needs You item.</summary>
        public const string WakeAttention = "{{employee}} needs you";

        /// <summary>Push body.</summary>
        public const string WakeAttentionBody = "{{order}}: {{condition}}";

        /// <summary>Push title.</summary>
        public const string StandingOrderPaused = "Standing order paused";

        /// <summary>Push body.</summary>
        public const string StandingOrderPausedBody = "{{order}} stopped waking {{employee}}: its last wakes failed. Check it, then resume it.";

        /// <summary>Inbox title.</summary>
        public const string InboxWakeAttention = "{{employee}} needs you: {{order}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxWakeAttentionDetail = "A standing order found something a person must look at. It waits until you answer.";

        /// <summary>Push body.</summary>
        public const string BriefBody = "{{executive}}: {{title}}. Open it to read the rest.";

        /// <summary>Push title.</summary>
        public const string StageOverTime = "Stage over its time";

        /// <summary>Push title.</summary>
        public const string StageFailedForTime = "Stage failed for time";

        /// <summary>Push title.</summary>
        public const string StageRerouted = "Stage rerouted";

        /// <summary>Push title: nobody else can take the stage.</summary>
        public const string StageOverBudget = "Stage over budget";

        /// <summary>Push body.</summary>
        public const string StageBudgetWarnBody = "Stage \"{{mission}}\" is over its {{budget}} min budget after {{elapsed}} min; it keeps running.";

        /// <summary>Push body.</summary>
        public const string StageBudgetFailBody = "Stage \"{{mission}}\" failed: over its {{budget}} min budget after {{elapsed}} min.";

        /// <summary>Push body.</summary>
        public const string StageBudgetRerouteBody = "Stage \"{{mission}}\" moved away from captain \"{{captain}}\": over its {{budget}} min budget after {{elapsed}} min.";

        /// <summary>Push body.</summary>
        public const string StageBudgetHoldBody = "Stage \"{{mission}}\" is over its {{budget}} min budget after {{elapsed}} min and no other captain can take it; it is waiting for you.";

        /// <summary>Push body.</summary>
        public const string StageSilentWarnBody = "Stage \"{{mission}}\" gave no first response in {{seconds}} s; it keeps running.";

        /// <summary>Push body.</summary>
        public const string StageSilentFailBody = "Stage \"{{mission}}\" failed: no first response in {{seconds}} s.";

        /// <summary>Push body.</summary>
        public const string StageSilentRerouteBody = "Stage \"{{mission}}\" moved away from captain \"{{captain}}\": no first response in {{seconds}} s.";

        /// <summary>Push body.</summary>
        public const string StageSilentHoldBody = "Stage \"{{mission}}\" gave no first response in {{seconds}} s and no other captain can take it; it is waiting for you.";

        /// <summary>Push title.</summary>
        public const string TestPush = "Armada test notification";

        /// <summary>Push body.</summary>
        public const string TestPushBody = "Push notifications from this Admiral reach {{device}}.";

        /// <summary>Push body, when the device has no name.</summary>
        public const string TestPushUnnamedBody = "Push notifications from this Admiral reach this device.";

        /// <summary>Push test result.</summary>
        public const string PushDisabled = "Push notifications are disabled in the server settings";

        /// <summary>Push test result.</summary>
        public const string PushDeviceInactive = "The device is inactive; open the app to register it again";

        /// <summary>Push test result.</summary>
        public const string PushRateLimited = "Too many pushes for this user in the last minute";

        /// <summary>Push test result.</summary>
        public const string PushAccepted = "Accepted by the Expo Push Service";

        /// <summary>Inbox title.</summary>
        public const string InboxReview = "Review: {{mission}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxReviewDetail = "Awaiting your review.";

        /// <summary>Inbox detail.</summary>
        public const string InboxReviewOverdueDetail = "Review is overdue and is awaiting your approval.";

        /// <summary>Inbox title.</summary>
        public const string InboxLandingFailed = "Landing failed: {{mission}}";

        /// <summary>Why nothing was pushed or merged: a file of a commit holds the value of a secret.</summary>
        public const string CommitHoldsSecret = "Nothing was pushed or merged. The value of the secret {{secret}} is in {{file}}, in commit {{commit}}. Replace the key, have the commit rewritten so that no commit holds the value, and then ask again.";

        /// <summary>Why nothing was pushed or merged: the message of a commit holds the value of a secret.</summary>
        public const string CommitMessageHoldsSecret = "Nothing was pushed or merged. The value of the secret {{secret}} is in the message of commit {{commit}}. Replace the key, have the commit rewritten so that no commit holds the value, and then ask again.";

        /// <summary>Why nothing was pushed or merged: the commits could not be searched for a secret.</summary>
        public const string CommitSecretUnreadable = "Nothing was pushed or merged. Armada could not look for the value of the secret {{secret}} in the commits, because the value or the commits cannot be read where the value is kept. Make sure that its computer is connected and up to date, and then ask again.";

        /// <summary>Why nothing was pushed or merged: the time or the size ran out before every commit was searched for secrets.</summary>
        public const string CommitsTooLarge = "Nothing was pushed or merged. The commits are too large to look through for secrets in the time allowed. Ask again, have large files taken out of the commits, or look through them yourself and push the branch by hand.";

        /// <summary>Inbox title of a release whose tag was not pushed.</summary>
        public const string InboxReleaseHeld = "Release stopped: {{vessel}} {{version}}";

        /// <summary>Inbox detail, when no reason is stored.</summary>
        public const string InboxLandingFailedDetail = "The work could not be landed.";

        /// <summary>Inbox detail of work whose merge a person cancelled.</summary>
        public const string InboxMergeCancelledDetail = "The merge was cancelled. The work waits on branch {{branch}}: retry the landing, or cancel the mission.";

        /// <summary>Inbox title of merges that wait for their remote.</summary>
        public const string InboxRemoteUnreachable = "The remote of {{vessel}} cannot be reached";

        /// <summary>Inbox detail of merges that wait for their remote.</summary>
        public const string InboxRemoteUnreachableDetail = "Merges into {{target}} wait in the queue and go on by themselves when it answers. Git said: {{error}}";

        /// <summary>Inbox detail of work whose pull request was closed.</summary>
        public const string InboxPullRequestClosedDetail = "Pull request {{url}} was closed without merging. Reopen it and retry the landing, retry the landing to open a new one, or cancel the mission.";

        /// <summary>Inbox title.</summary>
        public const string InboxFailed = "Failed: {{mission}}";

        /// <summary>Inbox detail, when no reason is stored.</summary>
        public const string InboxFailedDetail = "The mission failed.";

        /// <summary>Inbox title. The subject is a mission title or a branch.</summary>
        public const string InboxMergeFailed = "Merge failed: {{subject}} -> {{target}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxMergeMissionDetail = "Mission \"{{mission}}\" (branch {{branch}}) could not be merged into {{target}}. It failed testing or landing and needs attention.";

        /// <summary>Inbox detail with the test output.</summary>
        public const string InboxMergeMissionOutputDetail = "Mission \"{{mission}}\" (branch {{branch}}) could not be merged into {{target}}. {{output}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxMergeBranchDetail = "Branch {{branch}} could not be merged into {{target}}. It failed testing or landing and needs attention.";

        /// <summary>Inbox detail with the test output.</summary>
        public const string InboxMergeBranchOutputDetail = "Branch {{branch}} could not be merged into {{target}}. {{output}}";

        /// <summary>Inbox title.</summary>
        public const string InboxStalledCaptain = "Stalled captain: {{captain}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxStalledCaptainDetail = "This captain is stalled and may need recovery or a dock reclaim.";

        /// <summary>Inbox title.</summary>
        public const string InboxReleaseApproval = "Approve release: {{vessel}} {{version}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxReleaseApprovalDetail = "Choose the version number. A published version cannot be changed or published again.";

        /// <summary>Inbox title.</summary>
        public const string InboxReleaseWithdrawal = "Approve withdrawal: {{vessel}} {{version}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxReleaseWithdrawalDetail = "Withdrawing hides the version from new installs. Whoever has it keeps it.";

        /// <summary>Inbox title.</summary>
        public const string InboxReleaseLostPush = "Was the push lost? {{vessel}} {{version}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxReleaseLostPushDetail = "A push of this release began and Armada cannot find out whether it arrived. Declare it lost to end the release, or wait for its Harbor.";

        /// <summary>Inbox title.</summary>
        public const string InboxPropagationLeft = "Update by hand: what uses {{vessel}} {{version}}";

        /// <summary>Which repositories a release left for a person.</summary>
        public const string InboxPropagationLeftDetail = "Repositories left for you: {{count}} ({{vessels}}). They depend on each other or publish something themselves, so no update was started there.";

        /// <summary>A registry key expires.</summary>
        public const string InboxKeyExpires = "Registry key {{key}} expires on {{date}}";

        /// <summary>Inbox title.</summary>
        public const string InboxKeyExpired = "Registry key {{key}} expired on {{date}}";

        /// <summary>Inbox title.</summary>
        public const string InboxKeyRefused = "A registry refused key {{key}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxKeyDetail = "Create a new key on the registry's page and replace the value in the Vault. Who may use it stays the same. On a phone, finish this on a computer.";

        /// <summary>Inbox detail.</summary>
        public const string InboxKeyBlockedDetail = "Releases that wait for this key: {{count}}. Create a new key on the registry's page and replace the value in the Vault. Who may use it stays the same. On a phone, finish this on a computer.";

        /// <summary>Inbox title.</summary>
        public const string InboxChatSecretExpires = "The client secret of the Teams connection {{name}} expires on {{date}}";

        /// <summary>Inbox title.</summary>
        public const string InboxChatSecretExpired = "The client secret of the Teams connection {{name}} expired on {{date}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxChatSecretDetail = "Create a new client secret in Microsoft Entra, then enter it and its date at the connection. Until then Teams stops working when the old one expires.";

        /// <summary>Push title.</summary>
        public const string RegistryKey = "Registry key";

        /// <summary>Push title.</summary>
        public const string ReleaseApproval = "Release approval";

        /// <summary>Push title.</summary>
        public const string ReleasePublished = "Release published";

        /// <summary>Push body. The release is its vessel and version.</summary>
        public const string ReleasePublishedBody = "{{release}} is published.";

        /// <summary>Push title.</summary>
        public const string ReleaseFailed = "Release failed";

        /// <summary>Push body.</summary>
        public const string ReleaseFailedBody = "{{release}} failed. Open it to see why and what is published already.";

        /// <summary>Push title.</summary>
        public const string ReleaseStopped = "Release stopped";

        /// <summary>Push body.</summary>
        public const string ReleaseStoppedBody = "{{release}} waits for a person. Open it to see what is missing.";

        /// <summary>Inbox detail.</summary>
        public const string InboxDeploymentApprovalDetail = "A deployment is waiting for your approval before it runs.";

        /// <summary>Inbox title.</summary>
        public const string InboxDeploymentFailed = "Deployment failed: {{environment}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxDeploymentFailedDetail = "A deployment failed and needs attention.";

        /// <summary>Inbox detail.</summary>
        public const string InboxVerificationFailedDetail = "Deployment verification failed and needs attention.";

        /// <summary>Inbox title.</summary>
        public const string InboxAskProposal = "Waiting for your approval: {{summary}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxAskProposalDetail = "An executive proposed an action in a conversation and is waiting for you to approve or deny it.";

        /// <summary>Inbox title.</summary>
        public const string InboxPermission = "CLI permission: {{tool}} {{summary}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionMissionDetail = "Captain {{captain}} is waiting for permission to run {{tool}} in mission \"{{mission}}\".";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionAskDetail = "Captain {{captain}} is waiting for permission to run {{tool}} in a conversation.";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionDetail = "Captain {{captain}} is waiting for permission to run {{tool}}.";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionMissionAdminDetail = "Captain {{captain}} is waiting for permission to run {{tool}} in mission \"{{mission}}\". An admin must decide it.";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionAskAdminDetail = "Captain {{captain}} is waiting for permission to run {{tool}} in a conversation. An admin must decide it.";

        /// <summary>Inbox detail.</summary>
        public const string InboxPermissionAdminDetail = "Captain {{captain}} is waiting for permission to run {{tool}}. An admin must decide it.";

        /// <summary>Inbox title.</summary>
        public const string InboxJobFailed = "Background task failed: {{task}}";

        /// <summary>Inbox title.</summary>
        public const string InboxUsageCaptureFailed = "Background task failed: Captain usage capture";

        /// <summary>Inbox title.</summary>
        public const string InboxUsageCaptureRuntimeFailed = "Background task failed: Captain usage capture ({{runtime}})";

        /// <summary>Inbox detail.</summary>
        public const string InboxJobFailedDetail = "The task could not finish. Open the related view to investigate and retry. A new attempt replaces this item.";

        /// <summary>Inbox detail.</summary>
        public const string InboxJobFailedReasonDetail = "The task could not finish. Open the related view to investigate and retry. A new attempt replaces this item. Reported reason: {{reason}}";

        /// <summary>Inbox title.</summary>
        public const string InboxSelectionBlocked = "Captain selection is waiting: {{mission}}";

        /// <summary>Inbox title of a message that no captain may answer.</summary>
        public const string InboxTurnWaiting = "{{person}} waits for an answer from {{employee}}";

        /// <summary>Inbox detail when the server setting for conversations lists no captain that may answer.</summary>
        public const string InboxTurnWaitingServerCaptains = "The server setting \"Captains for conversations and disputes\" lists no captain that may answer this person. Add a captain that it matches, or change the setting.";

        /// <summary>Inbox detail when no captain may answer the person.</summary>
        public const string InboxTurnWaitingNoCaptain = "No captain may answer this person. Give the executive a captain that belongs to nobody or to its owner, or give the person a captain of their own.";

        /// <summary>Inbox detail when the login of the captain is signed out or turned off.</summary>
        public const string InboxTurnWaitingSignedOut = "The login of the captain that would answer is signed out or turned off. Sign it in, or give the executive another captain.";

        /// <summary>What waits for an item: nothing.</summary>
        public const string InboxWaitsNothing = "No work waits for this.";

        /// <summary>What waits for an item: the mission that asked.</summary>
        public const string InboxWaitsMission = "The mission waits until this is answered.";

        /// <summary>What waits for an item: the rest of the voyage.</summary>
        public const string InboxWaitsVoyage = "The later stages of its voyage wait.";

        /// <summary>What waits for an item: the conversation that asked.</summary>
        public const string InboxWaitsConversation = "The conversation waits until this is answered.";

        /// <summary>What waits for an item: the deployment.</summary>
        public const string InboxWaitsDeployment = "The deployment waits until this is answered.";

        /// <summary>What waits for an item: the work a freeze holds.</summary>
        public const string InboxWaitsFreeze = "Everything this freeze holds waits until it is released.";

        /// <summary>Title of an escalation.</summary>
        public const string InboxEscalation = "{{employee}} asks: {{question}}";

        /// <summary>Detail of an escalation.</summary>
        public const string InboxEscalationDetail = "Choose one of its options or write an answer. The answer goes back to {{employee}}.";

        /// <summary>Detail of the questions of a conversation.</summary>
        public const string InboxQuestionDetail = "Answer in the conversation. The answer goes back to {{employee}}.";

        /// <summary>Title of a dispute.</summary>
        public const string InboxDispute = "{{author}} and {{addressee}} disagree: {{subject}}";

        /// <summary>Detail of a dispute.</summary>
        public const string InboxDisputeDetail = "Read both positions and decide once. The decision binds both.";

        /// <summary>Title of a dispute that a manager decides while the work it stopped waits.</summary>
        public const string InboxDisputeHeld = "{{holder}} decides a dispute: {{subject}}";

        /// <summary>Detail of a dispute that a manager decides.</summary>
        public const string InboxDisputeHeldDetail = "{{author}} and {{addressee}} disagree, and the work waits for {{holder}}. You do not have to act, but you can decide it yourself.";

        /// <summary>Title of a lineage that ran for too long. The detail is the stored reason.</summary>
        public const string InboxLineageRenewal = "Long-running work needs your go-ahead";

        /// <summary>Detail of a guard's freeze without a stored reason.</summary>
        public const string InboxFreezeDetail = "Release it to let the work start again, or leave it stopped.";

        /// <summary>Title of the push notification about the freeze of a guard, which names no work.</summary>
        public const string GuardFreezePush = "A guard stopped work";

        /// <summary>Title of the push for an escalation.</summary>
        public const string EscalationPush = "A question for you";

        /// <summary>Title of the push for a dispute.</summary>
        public const string DisputePush = "A disagreement to decide";

        /// <summary>Inbox title. The subject is an executive or the id of a lineage.</summary>
        public const string InboxGuardFroze = "A guard froze work: {{subject}}";

        /// <summary>Inbox detail. The guard is its stable name.</summary>
        public const string InboxGuardFrozeDetail = "{{guard}} counted {{used}} and the limit is {{limit}}. Release it to allow as much again, raise the limit for this work only, or close it and cancel what is left.";

        /// <summary>Inbox title. The subject is an executive.</summary>
        public const string InboxGuardFrozeOrganization = "A guard froze the organization of {{subject}}";

        /// <summary>Inbox detail. The guard is its stable name.</summary>
        public const string InboxGuardFrozeOrganizationDetail = "{{guard}} counted {{used}} and the limit is {{limit}}. Release it to allow as much again today. It stays frozen until then.";

        /// <summary>Inbox title of an escalation nobody has answered for a day.</summary>
        public const string InboxOrgEscalationWaiting = "A question waits for an answer: {{employee}}";

        /// <summary>Inbox detail of it.</summary>
        public const string InboxOrgEscalationWaitingDetail = "Days without an answer: {{days}}. Its work may stand still until a person answers.";

        /// <summary>Inbox title of an employee whose first-pass rate fell.</summary>
        public const string InboxOrgFirstPassFell = "First-pass rate fell: {{employee}}";

        /// <summary>Inbox detail of it.</summary>
        public const string InboxOrgFirstPassFellDetail = "Passed the first time in the last 30 days: {{passed}} of {{verified}}. In the 30 days before: {{passedBefore}} of {{verifiedBefore}}. Look at what changed: its captains, its instructions or the size of its work.";

        /// <summary>Inbox title of a manager at its span limit.</summary>
        public const string InboxOrgSpanLimit = "No room for another direct report: {{employee}}";

        /// <summary>Inbox detail of it.</summary>
        public const string InboxOrgSpanLimitDetail = "Direct reports: {{reports}} of {{limit}}. A hire or a move under this manager is refused. Move some of them, or raise the limit.";

        /// <summary>Inbox title of an employee the same guard keeps stopping.</summary>
        public const string InboxOrgGuardRepeated = "The same limit keeps stopping {{employee}}";

        /// <summary>Inbox detail of it.</summary>
        public const string InboxOrgGuardRepeatedDetail = "Guard: {{guard}}. Trips in the last 7 days: {{trips}}. Look at the work it stops, or change the limit.";

        /// <summary>Inbox title. The scope is an employee, a lineage or the tenant.</summary>
        public const string InboxBudgetWarning = "Budget used up: {{scope}}";

        /// <summary>Inbox detail of a budget in tokens.</summary>
        public const string InboxBudgetTokensDetail = "It reached its limit of {{limit}} tokens. Work goes on. Raise the budget, or freeze the work if it should stop.";

        /// <summary>Inbox detail of a budget in US dollars.</summary>
        public const string InboxBudgetCostDetail = "It reached its limit of {{limit}} US dollars. The cost may be an estimate at published prices. Work goes on. Raise the budget, or freeze the work if it should stop.";

        /// <summary>Inbox detail of a budget in percent of a runtime login's usage window.</summary>
        public const string InboxBudgetAllowanceDetail = "It reached its limit of {{limit}} percent of the login's usage window. Work goes on. Raise the budget, or freeze the work if it should stop.";

        /// <summary>Inbox title.</summary>
        public const string InboxCardChanged = "Agent Card changed: {{employee}}";

        /// <summary>Inbox detail.</summary>
        public const string InboxCardChangedDetail = "This remote employee takes no work until a person accepts its new Agent Card. Open it to see what changed.";

        /// <summary>Model alert. The subject lists the model, the employee and the vessel.</summary>
        public const string AlertFirstPass = "First pass {{count}} of {{of}} ({{rate}}): {{subject}}";

        /// <summary>Model alert detail.</summary>
        public const string AlertFirstPassDetail = "First-pass success is below {{threshold}}. Consider moving this model down in the {{employee}} priorities, or evaluate it again.";

        /// <summary>Model alert.</summary>
        public const string AlertTierUps = "{{count}} tier-ups away in a row: {{subject}}";

        /// <summary>Model alert detail.</summary>
        public const string AlertTierUpsDetail = "The last {{count}} attempts moved to another captain. Consider moving this model down in the {{employee}} priorities.";

        /// <summary>Model alert.</summary>
        public const string AlertRepairs = "Protocol repairs in {{count}} of {{of}} attempts ({{rate}}): {{subject}}";

        /// <summary>Model alert detail.</summary>
        public const string AlertRepairsDetail = "The protocol repair rate is above {{threshold}}. The work may be fine and the report wrong: try the compact template before a different model.";

        /// <summary>Model alert.</summary>
        public const string AlertCost = "{{tokens}} tokens per accepted result: {{subject}}";

        /// <summary>Model alert detail.</summary>
        public const string AlertCostDetail = "The limit is {{threshold}} tokens per accepted result, a multiple of what the other models of the {{employee}} use.";

        /// <summary>Model alert.</summary>
        public const string AlertTier = "Outcome data suggests tier {{suggested}}: {{subject}}";

        /// <summary>Model alert detail.</summary>
        public const string AlertTierDetail = "Routing uses tier {{current}}. Nothing changes until an administrator applies the suggestion or sets the tier of the profile.";

        /// <summary>What the Shared account level protects.</summary>
        public const string ContainmentSharedProtects = "Captains run under the Admiral's own account, so nothing here stops a captain that sets out to go around Armada. Authority, guards and freezes govern and record what agents do through Armada.";

        /// <summary>What the Separate account level protects.</summary>
        public const string ContainmentSeparateProtects = "Captains cannot read the Admiral's data or people's credentials, so person-only acts, guards and freezes hold. Captains on one Harbor share an account, so one can read another run's token or key while that run lasts.";

        /// <summary>What an unknown level protects.</summary>
        public const string ContainmentUnknownProtects = "Armada cannot tell what keeps captains away from the Admiral's data. Count on nothing here to stop a captain that sets out to go around Armada.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentHarborNotRequired = "Captains may run under the Admiral's own account, because Armada does not require a Harbor for them.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentCaptainInAdmiral = "Captain \"{{captain}}\" runs inside the Admiral, under its account.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentVesselOnAdmiral = "The commands of vessel \"{{vessel}}\" run under the Admiral's own account.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentSameAccount = "Harbor \"{{harbor}}\" runs under the Admiral's own account.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentPrivilegedHarbor = "Harbor \"{{harbor}}\" runs with administrator rights on the Admiral's computer.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentDataReadable = "Other accounts on the Admiral's computer can read its data.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentNoHarbor = "No Harbor is connected, so Armada does not know where captains will run.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentHarborSilent = "Harbor \"{{harbor}}\" does not say which account it runs under. Update it.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentContainer = "The Admiral or Harbor \"{{harbor}}\" runs in a container, so Armada cannot tell whether they share files.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentDataUnchecked = "Armada cannot check on this computer who else can read the Admiral's data.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentSeparate = "Every connected Harbor runs under another account than the Admiral, and none can read its data.";

        /// <summary>Containment advice beside a grant.</summary>
        public const string ContainmentRecommendation = "Run captains under a separate account before you grant this.";

        /// <summary>What the Separate host level protects.</summary>
        public const string ContainmentHostProtects = "Only a run that is given this secret can reach it: no other captain runs any command it likes on the computer that holds it. That run itself can read the value while it lasts.";

        /// <summary>Containment reason.</summary>
        public const string ContainmentSeparateHost = "Harbor {{harbor}} is a publishing host on another computer than the Admiral, and the secret is stored there.";

        /// <summary>Containment advice beside a secret grant.</summary>
        public const string ContainmentSecretRecommendation = "Keep this secret on a publishing Harbor, so that no other captain can read it.";

        /// <summary>Warning beside a secret grant.</summary>
        public const string ContainmentSecretShared = "On {{host}} these captains run any command they like for other employees, and could read the value while a run has it: {{captains}}.";

        /// <summary>Warning beside a secret grant.</summary>
        public const string ContainmentSecretSent = "The Admiral keeps this value and sends it to Harbor {{host}} for each run.";

        /// <summary>Authority preview: what authority does not cover.</summary>
        public const string AuthorityNotOwnTools = "What the employee's agent does on its computer with tools of its own, such as a shell command or a file write. The command rules of its captain decide that.";

        /// <summary>Authority preview: what authority does not cover.</summary>
        public const string AuthorityNotDispatchedWork = "What captains do in the work it starts. That work runs under each captain's own command rules and containment level.";

        /// <summary>Authority preview: what authority does not cover.</summary>
        public const string AuthorityNotBypass = "Captains that run every command without asking. On a shared account such a captain can run any command, a push with this computer's credentials included, and Armada cannot stop it.";

        /// <summary>Authority preview: what authority does not cover.</summary>
        public const string AuthorityNotPersonOnly = "Acts that stay with a person whatever is granted, such as approving a deployment, creating a user or lending an approval.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityAnyPlace = "In every fleet and vessel.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityPlaces = "Only in: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityAnyCaptain = "With any captain.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityCaptains = "Only with: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityModels = "Only with these models: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityTiers = "Only with these tiers: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityAnyPipeline = "With any pipeline.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityPipelines = "Only with these pipelines: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityAnyDuty = "For any duty.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityDuties = "Only for these duties: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityLandingModes = "Only with these landing modes: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityTeams = "Only in the teams of: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityOther = "Only for: {{names}}.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityParallel = "At most {{count}} running at once.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityHeadcount = "At most {{count}} employees below it.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityDepth = "At most {{count}} levels below it.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityRate = "At most {{count}} posts an hour on each channel.";

        /// <summary>Authority limit of writing in chat channels.</summary>
        public const string AuthorityChannels = "In {{names}}.";

        /// <summary>Authority limit of writing in chat channels.</summary>
        public const string AuthorityConnections = "In every linked channel of {{names}}.";

        /// <summary>Authority limit of writing in chat channels.</summary>
        public const string AuthorityAnyChannel = "In every linked channel.";

        /// <summary>Authority limit of writing in chat channels, without one of its own.</summary>
        public const string AuthorityChatPace = "As often as the limits of a channel allow.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityAfterUntrusted = "Also after it has read text from strangers, with no person reading the post first.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityExpires = "Until {{time}} UTC.";

        /// <summary>Authority limit.</summary>
        public const string AuthorityDelegable = "It may pass this on to its team.";

        /// <summary>Why a voyage has no blockers: it is complete.</summary>
        public const string VoyageIsComplete = "The voyage is complete.";

        /// <summary>Why a voyage has no blockers: it failed.</summary>
        public const string VoyageIsFailed = "The voyage ended as failed.";

        /// <summary>Why a voyage has no blockers: it was cancelled.</summary>
        public const string VoyageIsCancelled = "The voyage was cancelled.";

        /// <summary>Why a voyage is not finished: it has no stages.</summary>
        public const string VoyageNoStages = "The voyage has no stages, so nothing will finish it; add a mission or cancel it.";

        /// <summary>Why a voyage is not finished: it closes next.</summary>
        public const string VoyageCloses = "Every stage has finished; the voyage closes on the next dispatch pass.";

        /// <summary>Nothing blocks a voyage, and one stage runs.</summary>
        public const string VoyageOneRuns = "Nothing blocks the voyage: 1 stage is running.";

        /// <summary>Nothing blocks a voyage, and its stages run.</summary>
        public const string VoyageRuns = "Nothing blocks the voyage: {{count}} stages are running.";

        /// <summary>Why a voyage is not finished: the merge queue tests a stage.</summary>
        public const string StageTesting = "Stage \"{{stage}}\" is landing: the merge queue is testing its work.";

        /// <summary>Why a voyage is not finished: the merge queue merges a stage.</summary>
        public const string StageMerging = "Stage \"{{stage}}\" is landing: the merge queue is merging its work.";

        /// <summary>Why a voyage is not finished: the merge queue entry of a stage failed.</summary>
        public const string StageMergeFailed = "Stage \"{{stage}}\" could not land: its merge queue entry failed.";

        /// <summary>Why a voyage is not finished: the merge queue tests of a stage failed.</summary>
        public const string StageMergeTestsFailed = "Stage \"{{stage}}\" could not land: its merge queue entry failed (tests exited {{code}}).";

        /// <summary>Why a voyage is not finished: a stage waits in the merge queue.</summary>
        public const string StageMergeQueued = "Stage \"{{stage}}\" is waiting in the merge queue to land.";

        /// <summary>Why a voyage is not finished: someone must allow the landing of a stage.</summary>
        public const string StageLandingHeld = "Stage \"{{stage}}\" produced work that waits for someone to allow its landing, because the employee that asked for it may not land it.";

        /// <summary>Why a voyage is not finished: a pull request is open.</summary>
        public const string StagePullRequest = "Stage \"{{stage}}\" is waiting for its pull request to merge.";

        /// <summary>Why a voyage is not finished: a pull request is open, with its address.</summary>
        public const string StagePullRequestUrl = "Stage \"{{stage}}\" is waiting for its pull request to merge ({{url}}).";

        /// <summary>Why a voyage is not finished: the work of a stage has not landed.</summary>
        public const string StageWaitsToLand = "Stage \"{{stage}}\" produced work that is waiting to land.";

        /// <summary>Why a voyage is not finished: a review with a default answer.</summary>
        public const string StageInReviewUntil = "Stage \"{{stage}}\" is held for review; its default answer applies at {{time}} UTC.";

        /// <summary>Why a voyage is not finished: a person must review a stage.</summary>
        public const string StageInReview = "Stage \"{{stage}}\" is held for review and waits for a person to approve or deny it.";

        /// <summary>Why a voyage is not finished: a command prompt is open.</summary>
        public const string StageWaitsForPrompt = "Stage \"{{stage}}\" waits for a person to answer a command prompt. Its work is kept, and the answer in Needs You starts it again.";

        /// <summary>Why a voyage is not finished: a question is open.</summary>
        public const string StageWaitsForAnswer = "Stage \"{{stage}}\" waits for the answer to a question it raised. Its work is kept, and the answer starts it again.";

        /// <summary>Why a voyage is not finished: a review waits for the decision of a dispute over its finding.</summary>
        public const string StageWaitsForDispute = "Stage \"{{stage}}\" waits for a manager or a person to decide the dispute over finding {{finding}}. Upheld, the work goes back to its builder; overruled, the review runs again.";

        /// <summary>Why a slice waits: its planner answers a finding about the plan.</summary>
        public const string PlanAnswered = "Finding {{finding}} says the plan is wrong. {{holder}} is answering it in mission {{mission}}.";

        /// <summary>Why a slice waits: nobody answers the finding about the plan.</summary>
        public const string PlanUnanswered = "Finding {{finding}} says the plan is wrong. No planner is working on it: answer the finding to let the work go on.";

        /// <summary>Why a voyage is not finished: a plan change is open.</summary>
        public const string StageWaitsForPlan = "Stage \"{{stage}}\" waits for a change to the plan. Its work is kept, and the change, or its refusal, starts it again.";

        /// <summary>Why a voyage is not finished: the landing of a stage failed.</summary>
        public const string StageLandingFailed = "Stage \"{{stage}}\" could not land.";

        /// <summary>Why a voyage is not finished: the landing of a stage failed, with the stored reason.</summary>
        public const string StageLandingFailedWhy = "Stage \"{{stage}}\" could not land: {{reason}}.";

        /// <summary>Why a voyage is not finished: the time budget of a stage is spent.</summary>
        public const string StageBudgetSpent = "Stage \"{{stage}}\" used its time budget of {{minutes}} min and no other captain can take it; it waits for you to extend the budget, choose a captain, or cancel.";

        /// <summary>Why a voyage is not finished: the time budget of a stage is spent and no longer stored.</summary>
        public const string StageBudgetSpentNoLimit = "Stage \"{{stage}}\" used its time budget and no other captain can take it; it waits for you to extend the budget, choose a captain, or cancel.";

        /// <summary>Why a voyage is not finished: a stage is blocked.</summary>
        public const string StageBlocked = "Stage \"{{stage}}\" is blocked and needs a person.";

        /// <summary>Why a voyage is not finished: a stage is blocked, with the stored reason.</summary>
        public const string StageBlockedWhy = "Stage \"{{stage}}\" is blocked and needs a person: {{reason}}.";

        /// <summary>Why a voyage is not finished: a stage failed.</summary>
        public const string StageFailed = "Stage \"{{stage}}\" failed and needs a person to restart it or cancel the voyage.";

        /// <summary>Why a voyage is not finished: a stage failed, with the stored reason.</summary>
        public const string StageFailedWhy = "Stage \"{{stage}}\" failed and needs a person to restart it or cancel the voyage: {{reason}}.";

        /// <summary>Why a voyage is not finished: a state no rule explains.</summary>
        public const string StageUnexplained = "Stage \"{{stage}}\" is {{status}}, which no rule explains.";

        /// <summary>Why a voyage is not finished: a stage starts next.</summary>
        public const string StageReady = "Stage \"{{stage}}\" is ready and starts on the next dispatch pass.";

        /// <summary>Why a voyage is not finished: a named earlier stage has not finished.</summary>
        public const string StageAfterStage = "Stage \"{{stage}}\" is waiting for stage \"{{upstream}}\" to finish.";

        /// <summary>Why a voyage is not finished: an earlier stage has not finished.</summary>
        public const string StageAfterEarlier = "Stage \"{{stage}}\" is waiting for an earlier stage.";

        /// <summary>Why a voyage is not finished: an earlier stage has not finished, with the stored reason.</summary>
        public const string StageAfterEarlierWhy = "Stage \"{{stage}}\" is waiting for an earlier stage: {{reason}}.";

        /// <summary>Why a voyage is not finished: no captain is eligible.</summary>
        public const string StageNoCaptain = "Stage \"{{stage}}\" has no captain that can take it.";

        /// <summary>Why a voyage is not finished: no captain is eligible, with the stored reason.</summary>
        public const string StageNoCaptainWhy = "Stage \"{{stage}}\" has no captain that can take it: {{reason}}.";

        /// <summary>Why a voyage is not finished: a stage waits after failed launches.</summary>
        public const string StageBacksOff = "Stage \"{{stage}}\" is backing off after failed launches.";

        /// <summary>Why a voyage is not finished: a stage waits after failed launches, with the stored reason.</summary>
        public const string StageBacksOffWhy = "Stage \"{{stage}}\" is backing off after failed launches: {{reason}}.";

        /// <summary>Why a voyage is not finished: a waiting stage needs a person.</summary>
        public const string StageNeedsPerson = "Stage \"{{stage}}\" needs a person.";

        /// <summary>Why a voyage is not finished: a waiting stage needs a person, with the stored reason.</summary>
        public const string StageNeedsPersonWhy = "Stage \"{{stage}}\" needs a person: {{reason}}.";

        /// <summary>Why a voyage is not finished: a freeze holds a stage.</summary>
        public const string StageFrozen = "Stage \"{{stage}}\" is frozen until a person releases the freeze.";

        /// <summary>Why a voyage is not finished: a freeze holds a stage, with the stored reason.</summary>
        public const string StageFrozenWhy = "Stage \"{{stage}}\" is frozen: {{reason}}.";

        /// <summary>Why a voyage is not finished: a stage waits for capacity.</summary>
        public const string StageWaitsForCapacity = "Stage \"{{stage}}\" is waiting for capacity.";

        /// <summary>Why a voyage is not finished: a stage waits for capacity, with the stored reason.</summary>
        public const string StageWaitsForCapacityWhy = "Stage \"{{stage}}\" is waiting for capacity: {{reason}}.";

        /// <summary>Why a voyage is not finished: the captain of a stage is gone.</summary>
        public const string StageLostCaptain = "Stage \"{{stage}}\" lost its captain; recovery requeues it.";

        /// <summary>Why a voyage is not finished: the captain of a stage does not work.</summary>
        public const string StageCaptainStopped = "Stage \"{{stage}}\" has a captain that stopped working on it; recovery relaunches or reroutes it.";

        /// <summary>Why a voyage is not finished: a running stage is past its budget.</summary>
        public const string StagePastBudget = "Stage \"{{stage}}\" is past its {{minutes}} min budget and still running ({{elapsed}} so far).";

        /// <summary>
        /// English text of every key: the key itself for the constants above, and the shared explanation for the
        /// <c>usageSelection.reason</c> keys.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Templates { get; } = Load();

        #endregion

        #region Private-Methods

        private static IReadOnlyDictionary<string, string> Load()
        {
            Dictionary<string, string> templates = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                [DeploymentApprovalLabel.EnvironmentAndTitleTemplate] = DeploymentApprovalLabel.EnvironmentAndTitleTemplate,
                [DeploymentApprovalLabel.EnvironmentOnlyTemplate] = DeploymentApprovalLabel.EnvironmentOnlyTemplate,
                [DeploymentApprovalLabel.TitleOnlyTemplate] = DeploymentApprovalLabel.TitleOnlyTemplate,
                [DeploymentApprovalLabel.UnnamedText] = DeploymentApprovalLabel.UnnamedText
            };
            foreach (Type list in new[] { typeof(ServerMessages), typeof(UpgradeMessages), typeof(HarborMessages), typeof(UrlProbeMessages) })
                foreach (FieldInfo field in list.GetFields(BindingFlags.Public | BindingFlags.Static))
                    if (field.IsLiteral && field.GetRawConstantValue() is string template) templates[template] = template;
            foreach (string key in UsageSelectionText.Keys)
                if (key.StartsWith("usageSelection.reason.", StringComparison.Ordinal)) templates[key] = UsageSelectionText.Get(key);
            return new ReadOnlyDictionary<string, string>(templates);
        }

        #endregion
    }
}
