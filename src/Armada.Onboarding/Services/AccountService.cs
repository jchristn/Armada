namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// The signed-in person's account: profile, password, email change, and password reset by email.
    /// </summary>
    public class AccountService
    {
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AccountService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// Change first and last name on the Admiral.
        /// </summary>
        /// <param name="session">Unrestricted user session.</param>
        /// <param name="request">Names.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Updated session.</returns>
        /// <exception cref="OnboardingException">400 for invalid names, 403 for a restricted session.</exception>
        public async Task<PortalSession> UpdateProfileAsync(PortalSession session, ProfileUpdateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(request);
            string userToken = _Sessions.RequireAdmiralToken(session);
            string? firstName = InputRules.Optional(request.FirstName, "FirstName", 64);
            string? lastName = InputRules.Optional(request.LastName, "LastName", 64);
            IAdmiralGateway gateway = _Context.GatewayFor(session);
            try
            {
                AdmiralUser? user = await gateway.GetUserAsync(session.UserId!, userToken, token).ConfigureAwait(false);
                if (user == null) throw OnboardingException.NotFound("Your user was not found on the Admiral.");
                AdmiralUserUpdate update = ToUpdate(user);
                update.FirstName = firstName;
                update.LastName = lastName;
                await gateway.UpdateUserAsync(user.Id, update, userToken, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            session.FirstName = firstName;
            session.LastName = lastName;
            await _Context.Database.Sessions.UpdateAsync(session, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(session.AccountId, actor, "account.profile", null, token).ConfigureAwait(false);
            return session;
        }

        /// <summary>
        /// Change the person's own password.
        /// </summary>
        /// <param name="session">Unrestricted user session.</param>
        /// <param name="request">Current and new password.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">400 for a weak password, 403 when the current password is wrong.</exception>
        public async Task ChangePasswordAsync(PortalSession session, PasswordChangeBody request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(request);
            string userToken = _Sessions.RequireAdmiralToken(session);
            if (String.IsNullOrEmpty(request.CurrentPassword)) throw OnboardingException.BadRequest("CurrentPassword is required.");
            string newPassword = InputRules.NewPassword(request.NewPassword, "NewPassword");
            if (String.Equals(newPassword, request.CurrentPassword, StringComparison.Ordinal)) throw OnboardingException.BadRequest("NewPassword must differ from CurrentPassword.");
            try
            {
                await _Context.GatewayFor(session).ChangePasswordAsync(userToken, request.CurrentPassword, newPassword, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e) when (e.StatusCode == 403)
            {
                throw OnboardingException.Forbidden("The current password is incorrect.");
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Audit.WriteAsync(session.AccountId, actor, "account.password", null, token).ConfigureAwait(false);
            if (session.Email != null) await _Context.SendEmailAsync(_Context.Templates.PasswordChanged(session.Email), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Start an email change: check the password and send a link to the new address.
        /// </summary>
        /// <param name="session">Unrestricted user session.</param>
        /// <param name="request">New email and password.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">400 for an invalid email, 403 for a wrong password.</exception>
        public async Task RequestEmailChangeAsync(PortalSession session, EmailChangeRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(request);
            _Sessions.RequireAdmiralToken(session);
            string newEmail = InputRules.Email(request.NewEmail);
            if (String.IsNullOrEmpty(request.Password)) throw OnboardingException.BadRequest("Password is required.");
            if (String.Equals(newEmail, session.Email, StringComparison.Ordinal)) throw OnboardingException.BadRequest("That is already your email address.");
            await RequirePasswordAsync(session, request.Password, token).ConfigureAwait(false);

            string raw = TokenGenerator.NewToken(32);
            DateTime now = _Context.Now;
            OneTimeToken item = new OneTimeToken
            {
                Id = OnboardingIds.New(OnboardingIds.Token),
                Purpose = OneTimeTokenPurposeEnum.EmailChange,
                TokenHash = SecretHasher.Sha256(raw),
                TenantId = session.TenantId!,
                UserId = session.UserId!,
                Email = session.Email ?? "",
                NewEmail = newEmail,
                ExpiresUtc = now.AddMinutes(_Context.Settings.OneTimeTokenMinutes),
                CreatedUtc = now
            };
            await _Context.Database.OneTimeTokens.CreateAsync(item, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.EmailChangeVerify(newEmail, raw, item.ExpiresUtc), token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(session.AccountId, actor, "account.email-change-requested", null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Finish an email change from the link.
        /// </summary>
        /// <param name="rawToken">Token from the email.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">410 for an unknown, used or expired link.</exception>
        public async Task VerifyEmailChangeAsync(string? rawToken, string? ipAddress, CancellationToken token = default)
        {
            OneTimeToken item = await UseTokenAsync(rawToken, OneTimeTokenPurposeEnum.EmailChange, token).ConfigureAwait(false);
            Account? account = await _Context.Database.Accounts.ReadByTenantAsync(item.TenantId, null, token).ConfigureAwait(false);
            IAdmiralGateway gateway = _Context.GatewayFor(account);
            try
            {
                AdmiralUser? user = await gateway.GetUserAsync(item.UserId, null, token).ConfigureAwait(false);
                if (user == null) throw OnboardingException.Gone("The user no longer exists.");
                AdmiralUserUpdate update = ToUpdate(user);
                update.Email = item.NewEmail!;
                await gateway.UpdateUserAsync(user.Id, update, null, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            RequestActor actor = new RequestActor { Type = "User", Id = item.UserId, Email = item.NewEmail, IpAddress = ipAddress };
            await _Context.Audit.WriteAsync(account?.Id, actor, "admiral.user.email", "changed by link", token).ConfigureAwait(false);
            await _Context.Database.AccountUsers.UpsertAsync(new AccountUser { TenantId = item.TenantId, UserId = item.UserId, Email = item.NewEmail!, AccountId = account?.Id, LastSeenUtc = _Context.Now }, token).ConfigureAwait(false);
            if (account != null && String.Equals(account.OwnerUserId, item.UserId, StringComparison.Ordinal))
            {
                account.OwnerEmail = item.NewEmail!;
                account.LastUpdateUtc = _Context.Now;
                await _Context.Database.Accounts.UpdateAsync(account, token).ConfigureAwait(false);
            }

            await _Context.Database.Sessions.DeleteByUserAsync(item.TenantId, item.UserId, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.EmailChanged(item.Email, item.NewEmail!), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Send password reset links for every tenant the email is known in. Always succeeds.
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">429 over the rate limit.</exception>
        public async Task ForgotPasswordAsync(string? email, string? ipAddress, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(email)) return;
            string normalized = email.Trim().ToLowerInvariant();
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.PasswordForgot, "forgot:ip:" + ipAddress, "forgot:email:" + normalized);
            Dictionary<string, AccountUser> targets = new Dictionary<string, AccountUser>(StringComparer.Ordinal);
            foreach (AccountUser known in await _Context.Database.AccountUsers.ListByEmailAsync(normalized, token).ConfigureAwait(false)) targets[known.TenantId] = known;
            foreach (Account owned in await _Context.Database.Accounts.ListByOwnerEmailAsync(normalized, token).ConfigureAwait(false))
            {
                if (owned.State == AccountStateEnum.Deleted || owned.OwnerUserId == null || targets.ContainsKey(owned.TenantId)) continue;
                targets[owned.TenantId] = new AccountUser { TenantId = owned.TenantId, UserId = owned.OwnerUserId, Email = normalized, AccountId = owned.Id };
            }

            foreach (AccountUser target in targets.Values)
            {
                Account? account = target.AccountId != null ? await _Context.Database.Accounts.ReadAsync(target.AccountId, token).ConfigureAwait(false) : null;
                if (account != null && account.State == AccountStateEnum.Deleted) continue;
                string raw = TokenGenerator.NewToken(32);
                DateTime now = _Context.Now;
                OneTimeToken item = new OneTimeToken
                {
                    Id = OnboardingIds.New(OnboardingIds.Token),
                    Purpose = OneTimeTokenPurposeEnum.PasswordReset,
                    TokenHash = SecretHasher.Sha256(raw),
                    TenantId = target.TenantId,
                    UserId = target.UserId,
                    Email = normalized,
                    ExpiresUtc = now.AddMinutes(_Context.Settings.OneTimeTokenMinutes),
                    CreatedUtc = now
                };
                await _Context.Database.OneTimeTokens.CreateAsync(item, token).ConfigureAwait(false);
                await _Context.SendEmailAsync(_Context.Templates.PasswordReset(normalized, account?.TenantName ?? target.TenantId, raw, item.ExpiresUtc), token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(account?.Id, new RequestActor { Type = "User", Email = normalized, IpAddress = ipAddress }, "account.password-reset-requested", null, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Set a new password from a reset link (single use) and end the user's portal sessions.
        /// </summary>
        /// <param name="request">Token and new password.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">400 for a weak password, 410 for an unknown, used or expired link.</exception>
        public async Task ResetPasswordAsync(PasswordResetRequest request, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string newPassword = InputRules.NewPassword(request.NewPassword, "NewPassword");
            OneTimeToken item = await UseTokenAsync(request.Token, OneTimeTokenPurposeEnum.PasswordReset, token).ConfigureAwait(false);
            Account? account = await _Context.Database.Accounts.ReadByTenantAsync(item.TenantId, null, token).ConfigureAwait(false);
            IAdmiralGateway gateway = _Context.GatewayFor(account);
            try
            {
                AdmiralUser? user = await gateway.GetUserAsync(item.UserId, null, token).ConfigureAwait(false);
                if (user == null) throw OnboardingException.Gone("The user no longer exists.");
                AdmiralUserUpdate update = ToUpdate(user);
                update.Password = newPassword;
                await gateway.UpdateUserAsync(user.Id, update, null, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Database.Sessions.DeleteByUserAsync(item.TenantId, item.UserId, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account?.Id, new RequestActor { Type = "User", Id = item.UserId, Email = item.Email, IpAddress = ipAddress }, "admiral.user.password-reset", null, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.PasswordChanged(item.Email), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Check the session user's password against the Admiral (works for restricted sessions too).
        /// </summary>
        /// <param name="session">User session.</param>
        /// <param name="password">Password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">403 when the password is wrong.</exception>
        public async Task RequirePasswordAsync(PortalSession session, string? password, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            if (String.IsNullOrEmpty(password)) throw OnboardingException.BadRequest("Password is required.");
            VerifyPasswordResult result;
            try
            {
                result = await _Context.GatewayFor(session).VerifyPasswordAsync(session.TenantId!, session.Email!, password, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Audit.WriteAsync(session.AccountId, new RequestActor { Type = "User", Id = session.UserId, Email = session.Email }, "admiral.verify-password", "valid " + result.Valid, token).ConfigureAwait(false);
            if (!result.Valid || !String.Equals(result.UserId, session.UserId, StringComparison.Ordinal)) throw OnboardingException.Forbidden("The password is incorrect.");
        }

        /// <summary>
        /// The full PUT body for a user (the Admiral replaces every field), with nothing changed.
        /// </summary>
        /// <param name="user">User.</param>
        /// <returns>Body.</returns>
        public static AdmiralUserUpdate ToUpdate(AdmiralUser user)
        {
            ArgumentNullException.ThrowIfNull(user);
            return new AdmiralUserUpdate
            {
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsAdmin = user.IsAdmin,
                IsTenantAdmin = user.IsTenantAdmin,
                Active = user.Active
            };
        }

        private async Task<OneTimeToken> UseTokenAsync(string? rawToken, OneTimeTokenPurposeEnum purpose, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(rawToken)) throw OnboardingException.BadRequest("Token is required.");
            OneTimeToken? item = await _Context.Database.OneTimeTokens.ReadByTokenHashAsync(SecretHasher.Sha256(rawToken.Trim()), token).ConfigureAwait(false);
            if (item == null || item.Purpose != purpose) throw OnboardingException.Gone("This link is not valid.");
            if (!await _Context.Database.OneTimeTokens.TryUseAsync(item.Id, _Context.Now, token).ConfigureAwait(false))
            {
                throw OnboardingException.Gone("This link has expired or was already used.");
            }

            return item;
        }
    }
}
