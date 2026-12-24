namespace Armada.Core.Services.Authority
{
    using System;
    using System.Linq;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Says a decision in plain words: what happened, why, and what to do.
    /// </summary>
    internal static class AuthorityText
    {
        internal static string Explain(AuthorityDecision decision, AuthorityAct act)
        {
            string kind = decision.MissingKind.HasValue ? "You hold no authority to " + AuthorityKindCatalog.For(decision.MissingKind.Value).Text + " here" : "";
            switch (decision.Reason)
            {
                case AuthorityReasonEnum.CallerPermission: return "Your own permission covers it.";
                case AuthorityReasonEnum.SignedInPerson: return "A signed-in person does it.";
                case AuthorityReasonEnum.LentApproval: return "The owner of this token lent it this kind of approval.";
                case AuthorityReasonEnum.ProvisioningCredential: return "The onboarding service may do it.";
                case AuthorityReasonEnum.RunPlumbing: return "Every run may call it.";
                case AuthorityReasonEnum.DutyTool: return "It is a tool of your duty.";
                case AuthorityReasonEnum.CoveredByItem: return "Your authority covers it: " + String.Join(", ", decision.ItemIds.DefaultIfEmpty("a draft")) + ".";
                case AuthorityReasonEnum.ReadByDirector: return "You may read it.";
                case AuthorityReasonEnum.FreezeBelow: return "You may freeze the employees below you.";
                case AuthorityReasonEnum.Frozen: return "A freeze is on, so " + act.Name + " is refused until a person releases it. A person can still answer.";
                case AuthorityReasonEnum.Undeclared: return act.Name + " is not open to employees.";
                case AuthorityReasonEnum.PersonOnly: return PersonOnlyText(act);
                case AuthorityReasonEnum.ElevationRequired: return act.PersonOnly!.Description + " This needs fresh proof that you are present. Enter your password again and retry.";
                case AuthorityReasonEnum.Relayed: return act.PersonOnly!.Description + " This is refused through the remote-access Proxy. Open the Admiral directly to do it.";
                case AuthorityReasonEnum.AccountHeld: return act.PersonOnly!.Description + " Somebody outside this tenant changed your account, so it waits until the hold ends. Another administrator of the tenant can do it now.";
                case AuthorityReasonEnum.RoleRequired: return "Your role does not allow " + act.Name + ".";
                case AuthorityReasonEnum.ServerAdminOnly: return "Only a server administrator can do this: " + act.Name + ". Ask one to run it. Nothing was proposed, because nobody in this tenant can approve it.";
                case AuthorityReasonEnum.ForeignHarbor: return "Only the person who owns this Harbor, or a server administrator, may run a command on it.";
                case AuthorityReasonEnum.RunsOnly: return act.Name + " is for the runs of employees only.";
                case AuthorityReasonEnum.OwnDefinition: return "An employee cannot change itself or one above it. Ask your manager.";
                case AuthorityReasonEnum.OutsideSubtree: return "That employee is not below you, so you cannot change it.";
                case AuthorityReasonEnum.NotInDuty: return act.Name + " is not a tool of your duty.";
                case AuthorityReasonEnum.PersonBehindCannot: return "A person this work is for could not do it themselves, so one of the approvers has to.";
                case AuthorityReasonEnum.NotGranted: return kind + ". One of the approvers can allow it.";
                case AuthorityReasonEnum.OutOfScope: return kind + ": what you hold does not reach this. One of the approvers can allow it.";
                case AuthorityReasonEnum.LimitReached: return "Your authority to " + AuthorityKindCatalog.For(decision.MissingKind!.Value).Text + " is at its limit. One of the approvers can allow more.";
                case AuthorityReasonEnum.ReadUntrusted: return "This run has read text from outside, and your authority to " + AuthorityKindCatalog.For(decision.MissingKind!.Value).Text + " does not cover a post after that. One of the approvers can allow it.";
                case AuthorityReasonEnum.Expired: return "Your authority to " + AuthorityKindCatalog.For(decision.MissingKind!.Value).Text + " has expired. One of the approvers can grant it again.";
                case AuthorityReasonEnum.GrantorLostRights: return "Your authority to " + AuthorityKindCatalog.For(decision.MissingKind!.Value).Text + " stopped, because the person who granted it can no longer do it. One of the approvers can grant it again.";
                default: return "No authority covers " + act.Name + ", so a person approves it each time.";
            }
        }

        private static string PersonOnlyText(AuthorityAct act)
        {
            if (act.PersonOnly == null) return act.Name + " is for people only.";
            string text = "Only a signed-in person may do this: " + act.PersonOnly.Description;
            return act.PersonOnly.LendableKind.HasValue
                ? text + " A harness token can when its owner lent it " + act.PersonOnly.LendableKind.Value + " approvals."
                : text + " Sign in to Armada and do it there.";
        }
    }
}
