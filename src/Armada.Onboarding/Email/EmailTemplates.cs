namespace Armada.Onboarding.Email
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// The transactional email texts. Links point at the portal routes on the public URL (<c>/verify</c>,
    /// <c>/reset</c>, <c>/invite</c>, <c>/email/verify</c>). Bearer tokens are never put in email.
    /// </summary>
    public class EmailTemplates
    {
        private readonly string _PublicUrl;
        private const string _Signature = "\n\nThe Armada team";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="publicUrl">Portal public URL.</param>
        /// <exception cref="ArgumentNullException">The URL is empty.</exception>
        public EmailTemplates(string publicUrl)
        {
            if (String.IsNullOrWhiteSpace(publicUrl)) throw new ArgumentNullException(nameof(publicUrl));
            _PublicUrl = publicUrl.TrimEnd('/');
        }

        /// <summary>Sign-up verification link.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="firstName">First name.</param>
        /// <param name="token">Verification token.</param>
        /// <param name="expiresUtc">Expiry.</param>
        /// <returns>Message.</returns>
        public EmailMessage SignupVerify(string to, string? firstName, string token, DateTime expiresUtc)
        {
            return Build(to, "signup-verify", "Confirm your email to finish signing up for Armada",
                Greeting(firstName) + "Confirm your email address to create your Armada account:\n\n" + Link("/verify", token) +
                "\n\nThe link works until " + Format(expiresUtc) + ". If you did not sign up, ignore this message.");
        }

        /// <summary>Sign-up attempt for an email that already has an account.</summary>
        /// <param name="to">Recipient.</param>
        /// <returns>Message.</returns>
        public EmailMessage AlreadyRegistered(string to)
        {
            return Build(to, "signup-existing", "You already have an Armada account",
                "Someone tried to sign up for Armada with this address, which already has an account. Sign in at " + _PublicUrl +
                "/login, or reset your password at " + _PublicUrl + "/forgot if you have forgotten it. If this was not you, ignore this message.");
        }

        /// <summary>The account became ready after a background provisioning retry.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <returns>Message.</returns>
        public EmailMessage AccountReady(string to, string tenantName)
        {
            return Build(to, "account-ready", "Your Armada account is ready",
                "Your Armada account for " + tenantName + " is ready. Sign in at " + _PublicUrl + "/login to get started.");
        }

        /// <summary>Password reset link.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="token">Reset token.</param>
        /// <param name="expiresUtc">Expiry.</param>
        /// <returns>Message.</returns>
        public EmailMessage PasswordReset(string to, string tenantName, string token, DateTime expiresUtc)
        {
            return Build(to, "password-reset", "Reset your Armada password",
                "Use this link to choose a new password for your account in " + tenantName + ":\n\n" + Link("/reset", token) +
                "\n\nThe link works once, until " + Format(expiresUtc) + ". If you did not ask for this, ignore this message; your password is unchanged.");
        }

        /// <summary>Password changed notice.</summary>
        /// <param name="to">Recipient.</param>
        /// <returns>Message.</returns>
        public EmailMessage PasswordChanged(string to)
        {
            return Build(to, "password-changed", "Your Armada password was changed",
                "The password of your Armada account was changed. If this was not you, reset it at " + _PublicUrl + "/forgot and contact support.");
        }

        /// <summary>Somebody outside the tenant changed the account of one of its administrators.</summary>
        /// <param name="to">The account's address, or another administrator's.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="notice">What was changed.</param>
        /// <returns>Message.</returns>
        public EmailMessage AdministratorChanged(string to, string tenantName, AccountNotice notice)
        {
            string what = notice.Change switch
            {
                AccountChangeEnum.Created => "The account " + notice.Email + " was added to " + tenantName + " as an administrator",
                AccountChangeEnum.Promoted => "The account " + notice.Email + " was made an administrator of " + tenantName,
                AccountChangeEnum.PasswordReset => "The password of the administrator " + notice.Email + " of " + tenantName + " was set",
                AccountChangeEnum.Reactivated => "The account of the administrator " + notice.Email + " of " + tenantName + " was turned on again",
                _ => "The email address of the administrator " + notice.Email + " of " + tenantName + " was changed"
            };
            return Build(to, "administrator-changed", "An administrator account of " + tenantName + " was changed",
                what + " on " + Format(notice.CreatedUtc) + (notice.BySignUpService ? ", through the account portal." : ", by the operator of this Armada service.") +
                (notice.HeldUntilUtc.HasValue ? " Until " + Format(notice.HeldUntilUtc.Value) + " the account can neither show a stored token nor lend an approval." : "") +
                "\n\nIf nobody in your team asked for this, deactivate the account at " + _PublicUrl + "/users and contact support.");
        }

        /// <summary>Email change verification link, sent to the new address.</summary>
        /// <param name="to">New address.</param>
        /// <param name="token">Token.</param>
        /// <param name="expiresUtc">Expiry.</param>
        /// <returns>Message.</returns>
        public EmailMessage EmailChangeVerify(string to, string token, DateTime expiresUtc)
        {
            return Build(to, "email-change-verify", "Confirm your new Armada email address",
                "Confirm this address for your Armada account:\n\n" + Link("/email/verify", token) + "\n\nThe link works once, until " + Format(expiresUtc) + ".");
        }

        /// <summary>Email changed notice, sent to the old address.</summary>
        /// <param name="to">Old address.</param>
        /// <param name="newEmail">New address.</param>
        /// <returns>Message.</returns>
        public EmailMessage EmailChanged(string to, string newEmail)
        {
            return Build(to, "email-changed", "Your Armada email address was changed",
                "The email address of your Armada account was changed to " + newEmail + ". If this was not you, contact support.");
        }

        /// <summary>Invitation to join a tenant.</summary>
        /// <param name="to">Invitee.</param>
        /// <param name="inviter">Inviter email.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="token">Token.</param>
        /// <param name="expiresUtc">Expiry.</param>
        /// <returns>Message.</returns>
        public EmailMessage Invitation(string to, string? inviter, string tenantName, string token, DateTime expiresUtc)
        {
            return Build(to, "invitation", "You are invited to " + tenantName + " on Armada",
                (inviter ?? "A tenant admin") + " invited you to join " + tenantName + " on Armada. Accept the invitation and choose a password:\n\n" +
                Link("/invite", token) + "\n\nThe invitation works until " + Format(expiresUtc) + ".");
        }

        /// <summary>A payment failed (sent when the subscription becomes past due and as reminders).</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="suspendAfterUtc">When the account is suspended if still unpaid.</param>
        /// <returns>Message.</returns>
        public EmailMessage PaymentFailed(string to, string tenantName, DateTime suspendAfterUtc)
        {
            return Build(to, "payment-failed", "Payment problem with your Armada subscription",
                "We could not collect the payment for " + tenantName + ". Update your card at " + _PublicUrl +
                "/billing/payment-methods. If the payment is still missing on " + Format(suspendAfterUtc) + ", the account will be suspended.");
        }

        /// <summary>The account was suspended.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="reason">Reason.</param>
        /// <returns>Message.</returns>
        public EmailMessage Suspended(string to, string tenantName, string reason)
        {
            return Build(to, "account-suspended", "Your Armada account is suspended",
                "The Armada account " + tenantName + " is suspended: " + reason + ". You can still sign in to the portal at " + _PublicUrl +
                " to update billing, export your data or contact support.");
        }

        /// <summary>The account is active again.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <returns>Message.</returns>
        public EmailMessage Resumed(string to, string tenantName)
        {
            return Build(to, "account-resumed", "Your Armada account is active again", "The Armada account " + tenantName + " is active again.");
        }

        /// <summary>A payment succeeded.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="number">Invoice number.</param>
        /// <param name="amountCents">Amount.</param>
        /// <param name="currency">Currency.</param>
        /// <returns>Message.</returns>
        public EmailMessage Receipt(string to, string? number, long amountCents, string currency)
        {
            return Build(to, "receipt", "Armada receipt " + (number ?? ""),
                "Thank you. We received " + (amountCents / 100.0).ToString("0.00", CultureInfo.InvariantCulture) + " " + currency.ToUpperInvariant() +
                (number != null ? " for invoice " + number : "") + ". Your billing history is at " + _PublicUrl + "/billing/history.");
        }

        /// <summary>Deletion requested.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="purgeAfterUtc">Purge time.</param>
        /// <returns>Message.</returns>
        public EmailMessage DeletionRequested(string to, string tenantName, DateTime purgeAfterUtc)
        {
            return Build(to, "deletion-requested", "Your Armada account will be deleted",
                "Deletion of the Armada account " + tenantName + " was requested. Its data will be deleted permanently after " + Format(purgeAfterUtc) +
                ". Until then a tenant admin can cancel the deletion at " + _PublicUrl + "/data.");
        }

        /// <summary>Deletion cancelled.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <returns>Message.</returns>
        public EmailMessage DeletionCancelled(string to, string tenantName)
        {
            return Build(to, "deletion-cancelled", "Deletion of your Armada account was cancelled", "The deletion of " + tenantName + " was cancelled. The account is active again.");
        }

        /// <summary>Deletion completed.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <returns>Message.</returns>
        public EmailMessage DeletionCompleted(string to, string tenantName)
        {
            return Build(to, "deletion-completed", "Your Armada account was deleted", "The Armada account " + tenantName + " and its data were deleted.");
        }

        /// <summary>Case opened, to the customer.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="subject">Subject.</param>
        /// <returns>Message.</returns>
        public EmailMessage SupportOpened(string to, string caseId, string subject)
        {
            return Build(to, "support-opened", "Support case " + caseId + ": " + subject,
                "We received your support case \"" + subject + "\" and will answer soon. Follow it at " + _PublicUrl + "/support/" + caseId + ".");
        }

        /// <summary>New case or customer reply, to the support address.</summary>
        /// <param name="to">Support address.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="subject">Subject.</param>
        /// <param name="from">Customer email.</param>
        /// <param name="body">Text.</param>
        /// <returns>Message.</returns>
        public EmailMessage SupportNotifyStaff(string to, string caseId, string subject, string from, string body)
        {
            return Build(to, "support-staff", "[" + caseId + "] " + subject, "From " + from + ":\n\n" + body + "\n\nOpen the case at " + _PublicUrl + "/staff/support/" + caseId + ".");
        }

        /// <summary>Staff reply, to the customer.</summary>
        /// <param name="to">Recipient.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="subject">Subject.</param>
        /// <returns>Message.</returns>
        public EmailMessage SupportReplied(string to, string caseId, string subject)
        {
            return Build(to, "support-reply", "Reply on support case " + caseId + ": " + subject,
                "Support replied on your case \"" + subject + "\". Read it at " + _PublicUrl + "/support/" + caseId + ".");
        }

        private EmailMessage Build(string to, string template, string subject, string body)
        {
            return new EmailMessage { To = to, Template = template, Subject = subject, Body = body + _Signature };
        }

        private string Link(string path, string token)
        {
            return _PublicUrl + path + "?token=" + Uri.EscapeDataString(token);
        }

        private static string Greeting(string? firstName)
        {
            return String.IsNullOrWhiteSpace(firstName) ? "Hello,\n\n" : "Hello " + firstName.Trim() + ",\n\n";
        }

        private static string Format(DateTime utc)
        {
            return utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
        }
    }
}
