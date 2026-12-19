namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// A tenant admin's users and invitations. User calls run with the admin's Admiral session; accepting an invitation
    /// creates the user with the sysadmin token.
    /// </summary>
    public class TenantUserService
    {
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TenantUserService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// The tenant's users.
        /// </summary>
        /// <param name="session">Tenant admin session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Users.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<List<PortalUser>> ListAsync(PortalSession session, CancellationToken token = default)
        {
            string userToken = _Sessions.RequireAdmiralToken(session);
            try
            {
                List<AdmiralUser> users = await _Context.GatewayFor(session).ListUsersAsync(userToken, token).ConfigureAwait(false);
                return users.Where(u => String.Equals(u.TenantId, session.TenantId, StringComparison.Ordinal)).Select(ToPortal).ToList();
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Activate, deactivate, or change the tenant admin flag of a user.
        /// </summary>
        /// <param name="session">Tenant admin session.</param>
        /// <param name="userId">User id.</param>
        /// <param name="request">Changes.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User.</returns>
        /// <exception cref="OnboardingException">400 when changing yourself, 404 when not found.</exception>
        public async Task<PortalUser> UpdateAsync(PortalSession session, string userId, UserUpdateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string userToken = _Sessions.RequireAdmiralToken(session);
            if (String.Equals(userId, session.UserId, StringComparison.Ordinal)) throw OnboardingException.BadRequest("You cannot change your own access here.");
            IAdmiralGateway gateway = _Context.GatewayFor(session);
            try
            {
                AdmiralUser? user = await gateway.GetUserAsync(userId, userToken, token).ConfigureAwait(false);
                if (user == null || !String.Equals(user.TenantId, session.TenantId, StringComparison.Ordinal)) throw OnboardingException.NotFound("No such user.");
                bool wasAdmin = user.IsTenantAdmin;
                AdmiralUserUpdate update = AccountService.ToUpdate(user);
                if (request.Active.HasValue) update.Active = request.Active.Value;
                if (request.IsTenantAdmin.HasValue) update.IsTenantAdmin = request.IsTenantAdmin.Value;
                AdmiralUser updated = await gateway.UpdateUserAsync(userId, update, userToken, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(session.AccountId, actor, "admiral.user.update", userId + " active " + updated.Active + " tenant admin " + updated.IsTenantAdmin, token).ConfigureAwait(false);
                // A session keeps the rights it was opened with, so losing one ends it.
                if (!updated.Active || (wasAdmin && !updated.IsTenantAdmin)) await _Context.Database.Sessions.DeleteByUserAsync(session.TenantId!, userId, token).ConfigureAwait(false);
                return ToPortal(updated);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Invite someone to the tenant by email.
        /// </summary>
        /// <param name="session">Tenant admin session.</param>
        /// <param name="request">Invitation.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invitation.</returns>
        /// <exception cref="OnboardingException">400 for an invalid email, 409 when the user limit is reached.</exception>
        public async Task<Invitation> InviteAsync(PortalSession session, InvitationCreateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            _Sessions.RequireAdmiralToken(session);
            if (session.AccountId == null) throw OnboardingException.BadRequest("This tenant has no hosted account.");
            string email = InputRules.Email(request.Email);
            List<PortalUser> existing = await ListAsync(session, token).ConfigureAwait(false);
            if (existing.Any(u => String.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase))) throw OnboardingException.Conflict("That person is already a user of this tenant.");

            string raw = TokenGenerator.NewToken(32);
            DateTime now = _Context.Now;
            Invitation invitation = new Invitation
            {
                Id = OnboardingIds.New(OnboardingIds.Invitation),
                AccountId = session.AccountId,
                TenantId = session.TenantId!,
                Email = email,
                FirstName = InputRules.Optional(request.FirstName, "FirstName", 64),
                LastName = InputRules.Optional(request.LastName, "LastName", 64),
                IsTenantAdmin = request.IsTenantAdmin,
                TokenHash = SecretHasher.Sha256(raw),
                CreatedBy = session.Email,
                CreatedUtc = now,
                ExpiresUtc = now.AddDays(_Context.Settings.InvitationDays)
            };
            await _Context.Database.Invitations.CreateAsync(invitation, token).ConfigureAwait(false);
            string inviter = String.Join(" ", new[] { session.FirstName, session.LastName }.Where(s => !String.IsNullOrEmpty(s)));
            await _Context.SendEmailAsync(_Context.Templates.Invitation(email, inviter.Length > 0 ? inviter : session.Email, session.TenantName ?? "", raw, invitation.ExpiresUtc), token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(session.AccountId, actor, "invitation.create", invitation.Id + " for " + email, token).ConfigureAwait(false);
            return invitation;
        }

        /// <summary>
        /// Open invitations of the session's tenant.
        /// </summary>
        /// <param name="session">Tenant admin session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invitations.</returns>
        public async Task<List<Invitation>> ListInvitationsAsync(PortalSession session, CancellationToken token = default)
        {
            if (session.AccountId == null) return new List<Invitation>();
            List<Invitation> all = await _Context.Database.Invitations.ListByAccountAsync(session.AccountId, token).ConfigureAwait(false);
            DateTime now = _Context.Now;
            return all.Where(i => i.AcceptedUtc == null && i.RevokedUtc == null && i.ExpiresUtc > now).ToList();
        }

        /// <summary>
        /// Revoke an invitation.
        /// </summary>
        /// <param name="session">Tenant admin session.</param>
        /// <param name="id">Invitation id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">404 when not found.</exception>
        public async Task RevokeAsync(PortalSession session, string id, RequestActor actor, CancellationToken token = default)
        {
            Invitation? invitation = await _Context.Database.Invitations.ReadAsync(id, token).ConfigureAwait(false);
            if (invitation == null || !String.Equals(invitation.AccountId, session.AccountId, StringComparison.Ordinal)) throw OnboardingException.NotFound("No such invitation.");
            if (invitation.RevokedUtc != null) return;
            invitation.RevokedUtc = _Context.Now;
            await _Context.Database.Invitations.UpdateAsync(invitation, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(session.AccountId, actor, "invitation.revoke", id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// What an invitation link is for.
        /// </summary>
        /// <param name="rawToken">Token from the email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lookup.</returns>
        /// <exception cref="OnboardingException">410 for an unknown, used, revoked or expired link.</exception>
        public async Task<InvitationLookup> LookupAsync(string? rawToken, CancellationToken token = default)
        {
            Invitation invitation = await OpenInvitationAsync(rawToken, token).ConfigureAwait(false);
            Account? account = await _Context.Database.Accounts.ReadAsync(invitation.AccountId, token).ConfigureAwait(false);
            return new InvitationLookup { Email = invitation.Email, TenantName = account?.TenantName ?? "", ExpiresUtc = invitation.ExpiresUtc };
        }

        /// <summary>
        /// Accept an invitation: create the user on the Admiral and sign them in.
        /// </summary>
        /// <param name="request">Token, names and password.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>New session.</returns>
        /// <exception cref="OnboardingException">400 for a weak password, 409 when the tenant is at its user limit,
        /// 410 for a bad link.</exception>
        public async Task<SessionIssue> AcceptAsync(InvitationAcceptRequest request, string? ipAddress, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string password = InputRules.NewPassword(request.Password);
            // Checked before the invitation is used up.
            string? firstName = InputRules.Optional(request.FirstName, "FirstName", 64);
            string? lastName = InputRules.Optional(request.LastName, "LastName", 64);
            Invitation invitation = await OpenInvitationAsync(request.Token, token).ConfigureAwait(false);
            Account? account = await _Context.Database.Accounts.ReadAsync(invitation.AccountId, token).ConfigureAwait(false);
            if (account == null || account.State != AccountStateEnum.Active) throw OnboardingException.Gone("This tenant is not accepting new users right now.");
            if (!await _Context.Database.Invitations.TryAcceptAsync(invitation.Id, _Context.Now, token).ConfigureAwait(false)) throw OnboardingException.Gone("This invitation was already used or has expired.");

            IAdmiralGateway gateway = _Context.GatewayFor(account);
            RequestActor actor = new RequestActor { Type = "User", Email = invitation.Email, IpAddress = ipAddress };
            AdmiralUser user;
            try
            {
                user = await gateway.CreateUserAsync(new AdmiralUserUpdate
                {
                    TenantId = invitation.TenantId,
                    Email = invitation.Email,
                    Password = password,
                    FirstName = firstName ?? invitation.FirstName,
                    LastName = lastName ?? invitation.LastName,
                    IsTenantAdmin = invitation.IsTenantAdmin,
                    Active = true
                }, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                invitation.AcceptedUtc = null;
                await _Context.Database.Invitations.UpdateAsync(invitation, token).ConfigureAwait(false);
                if (e.StatusCode == 409) throw OnboardingException.Conflict("The tenant cannot add this user: " + e.Message);
                throw OnboardingContext.Translate(e);
            }

            actor.Id = user.Id;
            await _Context.Audit.WriteAsync(account.Id, actor, "admiral.user.create", user.Id + " from invitation " + invitation.Id, token).ConfigureAwait(false);
            await _Context.Database.AccountUsers.UpsertAsync(new AccountUser { TenantId = invitation.TenantId, UserId = user.Id, Email = invitation.Email, AccountId = account.Id, LastSeenUtc = _Context.Now }, token).ConfigureAwait(false);

            try
            {
                AdmiralSignIn? signIn = await gateway.AuthenticateAsync(invitation.TenantId, invitation.Email, password, token).ConfigureAwait(false);
                if (signIn == null) throw OnboardingException.NotAuthorized("Your user is ready. Sign in to continue.");
                PortalSession template = new PortalSession
                {
                    UserId = user.Id,
                    TenantId = invitation.TenantId,
                    TenantName = account.TenantName,
                    Email = invitation.Email,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    IsTenantAdmin = user.IsTenantAdmin,
                    AccountId = account.Id,
                    AdmiralId = account.AdmiralId
                };
                return await _Sessions.CreateUserSessionAsync(template, signIn.Token, ipAddress, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        private async Task<Invitation> OpenInvitationAsync(string? rawToken, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(rawToken)) throw OnboardingException.BadRequest("Token is required.");
            Invitation? invitation = await _Context.Database.Invitations.ReadByTokenHashAsync(SecretHasher.Sha256(rawToken.Trim()), token).ConfigureAwait(false);
            if (invitation == null || invitation.AcceptedUtc != null || invitation.RevokedUtc != null || invitation.ExpiresUtc <= _Context.Now)
            {
                throw OnboardingException.Gone("This invitation is not valid, was already used, or has expired.");
            }

            return invitation;
        }

        private static PortalUser ToPortal(AdmiralUser user)
        {
            return new PortalUser
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IsTenantAdmin = user.IsTenantAdmin,
                Active = user.Active,
                CreatedUtc = user.CreatedUtc
            };
        }
    }
}
