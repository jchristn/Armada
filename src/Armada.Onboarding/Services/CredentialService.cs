namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Bearer tokens (Admiral credentials) for the app, Harbor and MCP. A new token is returned once and never emailed
    /// or logged.
    /// </summary>
    public class CredentialService
    {
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public CredentialService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// Credentials the session user can see (their own; a tenant admin sees the tenant's).
        /// </summary>
        /// <param name="session">User session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Credentials without tokens.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<List<PortalCredential>> ListAsync(PortalSession session, CancellationToken token = default)
        {
            string userToken = _Sessions.RequireAdmiralToken(session);
            IAdmiralGateway gateway = _Context.GatewayFor(session);
            try
            {
                List<AdmiralCredential> credentials = await gateway.ListCredentialsAsync(userToken, token).ConfigureAwait(false);
                Dictionary<string, string> emails = new Dictionary<string, string>(StringComparer.Ordinal);
                if (session.IsTenantAdmin)
                {
                    foreach (AdmiralUser user in await gateway.ListUsersAsync(userToken, token).ConfigureAwait(false)) emails[user.Id] = user.Email;
                }
                else if (session.UserId != null && session.Email != null)
                {
                    emails[session.UserId] = session.Email;
                }

                return credentials
                    .Where(c => String.Equals(c.TenantId, session.TenantId, StringComparison.Ordinal))
                    .Where(c => session.IsTenantAdmin || String.Equals(c.UserId, session.UserId, StringComparison.Ordinal))
                    .Select(c => new PortalCredential
                    {
                        Id = c.Id,
                        Name = c.Name,
                        Active = c.Active,
                        CreatedUtc = c.CreatedUtc,
                        UserId = c.UserId,
                        UserEmail = emails.TryGetValue(c.UserId, out string? email) ? email : null
                    })
                    .ToList();
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Create a bearer token for the session user.
        /// </summary>
        /// <param name="session">User session.</param>
        /// <param name="request">Name.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credential with its token (shown once).</returns>
        /// <exception cref="OnboardingException">400 for a missing name.</exception>
        public async Task<CredentialCreated> CreateAsync(PortalSession session, CredentialCreateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            string userToken = _Sessions.RequireAdmiralToken(session);
            string name = InputRules.Required(request.Name, "Name", 100);
            try
            {
                AdmiralCredential created = await _Context.GatewayFor(session).CreateCredentialAsync(userToken, session.TenantId!, session.UserId!, name, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(session.AccountId, actor, "admiral.credential.create", created.Id + " " + name, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(created.BearerToken)) throw OnboardingException.Upstream("The Admiral did not return a token.");
                return new CredentialCreated { Id = created.Id, Name = created.Name ?? name, BearerToken = created.BearerToken };
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Revoke a credential.
        /// </summary>
        /// <param name="session">User session.</param>
        /// <param name="id">Credential id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="OnboardingException">404 when not found.</exception>
        public async Task DeleteAsync(PortalSession session, string id, RequestActor actor, CancellationToken token = default)
        {
            string userToken = _Sessions.RequireAdmiralToken(session);
            try
            {
                await _Context.GatewayFor(session).DeleteCredentialAsync(userToken, id, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(session.AccountId, actor, "admiral.credential.delete", id, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }
    }
}
