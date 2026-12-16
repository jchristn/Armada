namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Moves an account between Active, Suspended and PendingDeletion, on the Admiral first and then in the onboarding
    /// database, and restricts the tenant's portal sessions when it leaves Active.
    /// </summary>
    public class AccountStateService
    {
        private readonly OnboardingContext _Context;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        public AccountStateService(OnboardingContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Set the account's state on the Admiral and locally.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="state">New state (not Deleted).</param>
        /// <param name="reason">Reason shown to the person, or null.</param>
        /// <param name="deletionScheduledUtc">When the purge may run (PendingDeletion only).</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The account.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<Account> SetAsync(Account account, AccountStateEnum state, string? reason, DateTime? deletionScheduledUtc, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            if (state == AccountStateEnum.Deleted) throw new ArgumentException("Use the purge job to delete an account.", nameof(state));
            IAdmiralGateway gateway = _Context.GatewayFor(account);
            AdmiralTenantStateRequest request = new AdmiralTenantStateRequest
            {
                State = state == AccountStateEnum.Active ? AdmiralTenantStateEnum.Active : state == AccountStateEnum.Suspended ? AdmiralTenantStateEnum.Suspended : AdmiralTenantStateEnum.PendingDeletion,
                Reason = reason,
                DeletionScheduledUtc = state == AccountStateEnum.PendingDeletion ? deletionScheduledUtc : null
            };

            try
            {
                await gateway.SetTenantStateAsync(account.TenantId, request, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }

            await _Context.Audit.WriteAsync(account.Id, actor, "admiral.tenant.state", state + (reason != null ? ": " + reason : ""), token).ConfigureAwait(false);
            account.State = state;
            account.StateReason = state == AccountStateEnum.Active ? null : reason;
            account.LastUpdateUtc = _Context.Now;
            await _Context.Database.Accounts.UpdateAsync(account, token).ConfigureAwait(false);
            if (state != AccountStateEnum.Active) await _Context.Database.Sessions.RestrictByTenantAsync(account.TenantId, token).ConfigureAwait(false);
            return account;
        }
    }
}
