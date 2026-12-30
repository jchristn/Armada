namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Every kind of inbox item: its tier, how it is delivered, where it can be answered and the answers it takes (AG-2.21).
    /// An answer that is not declared here is a person's alone and is refused.
    /// </summary>
    public static class InboxKindCatalog
    {
        #region Public-Members

        /// <summary>
        /// The kinds, in the order the inbox lists them.
        /// </summary>
        public static IReadOnlyList<InboxKind> All { get; } = Build();

        /// <summary>
        /// The answer that also gives the employee the authority to do the same without asking.
        /// </summary>
        public const string ApproveAndAllow = "approve_and_allow";

        /// <summary>
        /// The option of an escalation that takes one of the choices its employee offers, by number in Choice.
        /// </summary>
        public const string Choose = "choose";

        /// <summary>
        /// More kinds than there are, for lists of them.
        /// </summary>
        public const int MaxKinds = 100;

        #endregion

        #region Private-Members

        private const string _Comment = "comment";
        private const string _Seen = "seenReviewUtc";
        private const string _Deployment = "deploymentId";
        private const string _Freeze = "freezeId";
        private const string _Mission = "missionId";
        private const string _Order = "standingOrderId";
        private const string _Request = "requestId";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find a kind.
        /// </summary>
        /// <param name="name">Kind.</param>
        /// <returns>The declaration, or null.</returns>
        public static InboxKind? Find(string? name)
        {
            return All.FirstOrDefault(k => String.Equals(k.Name, name, StringComparison.Ordinal));
        }

        /// <summary>
        /// The kinds an id can belong to, by its prefix.
        /// </summary>
        /// <param name="itemId">Item id.</param>
        /// <returns>The kinds, empty for an id of no kind.</returns>
        public static IReadOnlyList<InboxKind> ForId(string? itemId)
        {
            return String.IsNullOrEmpty(itemId) ? Array.Empty<InboxKind>() : All.Where(k => itemId.StartsWith(k.IdPrefix, StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// The answers of a kind that a linked person may give with a button in a chat (AG-16.10), once an admin allows the kind
        /// there. A notice gets no card. What only a signed-in person may give, needs or confirmation, or leaves a choice open is answered in Armada.
        /// </summary>
        /// <param name="kind">The kind.</param>
        /// <returns>The options, empty when the kind is never answered from chat.</returns>
        /// <exception cref="ArgumentNullException">Thrown when kind is null.</exception>
        public static List<InboxOption> ForChat(InboxKind kind)
        {
            ArgumentNullException.ThrowIfNull(kind);
            if (kind.Tier == InboxTierEnum.Notice) return new List<InboxOption>();
            return kind.Options.Where(o => !o.PersonOnly && !o.NeedsElevation && !o.NeedsConfirmation && (o.ChoiceArgument == null || o.ChoiceValue != null)).ToList();
        }

        /// <summary>
        /// The answers one proposal takes. A request for an authority is granted or denied; there is nothing to approve once.
        /// </summary>
        /// <param name="toolName">Tool the proposal would call.</param>
        /// <param name="canAllow">Whether an authority exists that would cover the act.</param>
        /// <returns>The options.</returns>
        public static List<InboxOption> ForProposal(string? toolName, bool canAllow = true)
        {
            bool isRequest = String.Equals(toolName, AuthorityDelegation.RequestTool, StringComparison.Ordinal);
            return Find(InboxItemKinds.Proposal)!.Options.Where(o => (!isRequest || o.Name != "approve") && (canAllow || o.Name != ApproveAndAllow)).ToList();
        }

        /// <summary>
        /// The options an escalation takes: one of its own choices, when it offers any, or an answer in words.
        /// </summary>
        /// <param name="choices">How many choices it offers.</param>
        /// <returns>The options.</returns>
        public static List<InboxOption> ForEscalation(int choices)
        {
            return Find(InboxItemKinds.Escalation)!.Options.Where(o => choices > 0 || o.Name != Choose).ToList();
        }

        /// <summary>
        /// The kind of the item of a freeze that a guard placed: a lineage that ran for too long waits for its renewal, and
        /// anything else is a stop.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <returns>The kind.</returns>
        public static string ForGuard(GuardEnum? guard)
        {
            return guard == GuardEnum.LineageAge ? InboxItemKinds.LineageRenewal : InboxItemKinds.GuardFreeze;
        }

        /// <summary>
        /// The answers a guard's freeze takes. Only a lineage can be given a higher limit or be closed.
        /// </summary>
        /// <param name="freeze">The freeze.</param>
        /// <returns>The options.</returns>
        /// <exception cref="ArgumentNullException">Thrown when freeze is null.</exception>
        public static List<InboxOption> ForGuardFreeze(Freeze freeze)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            return Find(ForGuard(freeze.Guard))!.Options
                .Where(o => o.Name == "release" || freeze.Scope == FreezeScopeEnum.Lineage && (o.Name != "raise_limit" || freeze.Guard != GuardEnum.Budget)).ToList();
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<InboxKind> Build()
        {
            AttentionClientEnum[] everywhere = Enum.GetValues<AttentionClientEnum>().Where(c => c != AttentionClientEnum.Unknown && c != AttentionClientEnum.Harbor).ToArray();
            return new List<InboxKind>
            {
                new InboxKind
                {
                    Name = InboxItemKinds.Review, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.MissionIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "approve", PersonOnly = true, LendableKind = LendableApprovalEnum.MissionReview, Tool = "approve_mission_review", ItemArgument = _Mission, ReasonArgument = _Comment, SeenArgument = _Seen },
                        new InboxOption { Name = "deny", Tool = "deny_mission_review", ItemArgument = _Mission, ReasonArgument = _Comment, SeenArgument = _Seen }
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.LandingFailed, GroupAnswer = true, Dismissible = true, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.MissionIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "retry_landing", Tool = "retry_landing", ItemArgument = _Mission },
                        new InboxOption { Name = "cancel", Tool = "cancel_mission", ItemArgument = _Mission }
                    }
                },
                new InboxKind { Name = InboxItemKinds.MergeFailed, Dismissible = true, IdPrefix = Constants.MergeEntryIdPrefix },
                new InboxKind { Name = InboxItemKinds.DeploymentFailed, Dismissible = true, IdPrefix = Constants.DeploymentIdPrefix },
                new InboxKind
                {
                    Name = InboxItemKinds.DeploymentApproval, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.DeploymentIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "approve", PersonOnly = true, LendableKind = LendableApprovalEnum.Deployment, Tool = "approve_deployment", ItemArgument = _Deployment, ReasonArgument = _Comment },
                        new InboxOption { Name = "deny", Tool = "deny_deployment", ItemArgument = _Deployment, ReasonArgument = _Comment }
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.Proposal, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.AskActionProposalIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "approve", PersonOnly = true, LendableKind = LendableApprovalEnum.Proposal, Tool = "approve_proposal", ItemArgument = "proposalId", ReasonArgument = "reason", BasisArgument = "argumentsBasis" },
                        new InboxOption { Name = ApproveAndAllow, PersonOnly = true, NeedsElevation = true, NeedsConfirmation = true, Tool = "approve_proposal", ItemArgument = "proposalId", ReasonArgument = "reason", BasisArgument = "argumentsBasis" },
                        new InboxOption { Name = "deny", Tool = "deny_proposal", ItemArgument = "proposalId", ReasonArgument = "reason" }
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.CliPermission, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.CliPermissionRequestIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        Command("allow_once", CliPermissionDecisionEnum.AllowOnce, true, LendableApprovalEnum.CommandRequest),
                        Command("allow_for_conversation", CliPermissionDecisionEnum.AllowForConversation, true, null),
                        Command("allow_and_remember", CliPermissionDecisionEnum.AllowAndRemember, true, null),
                        Command("deny", CliPermissionDecisionEnum.Deny, false, null)
                    }
                },
                // Answered on its own page, where the version, the packages and the files can be read. No tool approves a release.
                new InboxKind { Name = InboxItemKinds.ReleaseApproval, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.ReleaseApprovalIdPrefix },
                // A notice until the last three days of the key, when the item is a decision and is sent as a push.
                new InboxKind { Name = InboxItemKinds.KeyExpiry, Tier = InboxTierEnum.Notice, Delivery = InboxDeliveryEnum.List, IdPrefix = Constants.SecretIdPrefix },
                // Settled on the page of the release, after the repositories were updated by hand.
                new InboxKind { Name = InboxItemKinds.PropagationLeft, Tier = InboxTierEnum.Problem, Delivery = InboxDeliveryEnum.List, IdPrefix = Constants.PropagationIdPrefix },
                new InboxKind
                {
                    Name = InboxItemKinds.WakeAttention, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.WakeIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "resume", Tool = "resume_standing_order", ItemArgument = _Order, ReasonArgument = "reason" },
                        new InboxOption { Name = "pause", Tool = "pause_standing_order", ItemArgument = _Order, ReasonArgument = "reason" }
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.Dispute, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.FindingIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        Decide("uphold", DisputeDecisionEnum.Uphold),
                        Decide("overrule", DisputeDecisionEnum.Overrule),
                        Decide("amend_plan", DisputeDecisionEnum.AmendPlan),
                        Decide("amend_specification", DisputeDecisionEnum.AmendSpecification)
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.GuardFreeze, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.FreezeIdPrefix, AnsweredIn = everywhere,
                    Options = FreezeOptions()
                },
                // Answered in its conversation, where each question has its own options.
                new InboxKind { Name = InboxItemKinds.Question, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.ConversationQuestionSetIdPrefix },
                new InboxKind
                {
                    Name = InboxItemKinds.Escalation, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.EscalationIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = Choose, PersonOnly = true, Tool = "answer_escalation", ItemArgument = "escalationId", ReasonArgument = "answer", ChoiceArgument = "option" },
                        new InboxOption { Name = "answer", PersonOnly = true, Tool = "answer_escalation", ItemArgument = "escalationId", ReasonArgument = "answer" }
                    }
                },
                new InboxKind
                {
                    Name = InboxItemKinds.LineageRenewal, Tier = InboxTierEnum.Decision, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.FreezeIdPrefix, AnsweredIn = everywhere,
                    Options = FreezeOptions()
                },
                new InboxKind
                {
                    Name = InboxItemKinds.Failed, GroupAnswer = true, Dismissible = true, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.MissionIdPrefix, AnsweredIn = everywhere,
                    Options = new[] { new InboxOption { Name = "restart", Tool = "restart_mission", ItemArgument = _Mission } }
                },
                new InboxKind { Name = InboxItemKinds.StalledCaptain, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.CaptainIdPrefix },
                new InboxKind { Name = InboxItemKinds.SelectionBlocked, IdPrefix = Constants.MissionIdPrefix },
                new InboxKind { Name = InboxItemKinds.TurnWaiting, IdPrefix = Constants.TurnIdPrefix },
                new InboxKind { Name = InboxItemKinds.CardChanged, IdPrefix = Constants.EmployeeIdPrefix },
                new InboxKind { Name = InboxItemKinds.BackgroundJobFailed, Dismissible = true, IdPrefix = Constants.JobIdPrefix },
                new InboxKind
                {
                    Name = InboxItemKinds.ModelAlert, Tier = InboxTierEnum.Notice, Delivery = InboxDeliveryEnum.Push, IdPrefix = Constants.ModelAlertIdPrefix, AnsweredIn = everywhere,
                    Options = new[]
                    {
                        new InboxOption { Name = "apply", Tool = "apply_model_alert_action", ItemArgument = "id", ChoiceArgument = "action" },
                        new InboxOption { Name = "ignore", Tool = "ignore_model_alert", ItemArgument = "id" }
                    }
                },
                new InboxKind { Name = InboxItemKinds.BudgetWarning, Tier = InboxTierEnum.Notice, IdPrefix = Constants.BudgetIdPrefix },
                new InboxKind { Name = InboxItemKinds.OrgAlert, Tier = InboxTierEnum.Notice, IdPrefix = Constants.OrgAlertIdPrefix }
            }.AsReadOnly();
        }

        private static InboxOption Decide(string name, DisputeDecisionEnum decision)
        {
            return new InboxOption
            {
                Name = name, PersonOnly = true, Tool = "decide_dispute", ItemArgument = "findingId", ReasonArgument = "reason", ChoiceArgument = "decision", ChoiceValue = decision.ToString()
            };
        }

        private static InboxOption[] FreezeOptions()
        {
            return new[]
            {
                new InboxOption { Name = "release", PersonOnly = true, Tool = "unfreeze", ItemArgument = _Freeze, ReasonArgument = "reason" },
                new InboxOption { Name = "raise_limit", PersonOnly = true, Tool = "unfreeze", ItemArgument = _Freeze, ReasonArgument = "reason", ChoiceArgument = "limit" },
                new InboxOption { Name = "close_lineage", PersonOnly = true, Tool = "unfreeze", ItemArgument = _Freeze, ReasonArgument = "reason", ChoiceArgument = "action", ChoiceValue = nameof(FreezeReleaseActionEnum.CloseLineage) }
            };
        }

        private static InboxOption Command(string name, CliPermissionDecisionEnum decision, bool personOnly, LendableApprovalEnum? lendable)
        {
            return new InboxOption
            {
                Name = name, PersonOnly = personOnly, LendableKind = lendable, Tool = "decide_cli_permission_request", ItemArgument = _Request, ReasonArgument = "message",
                ChoiceArgument = "decision", ChoiceValue = decision.ToString()
            };
        }

        #endregion
    }
}
