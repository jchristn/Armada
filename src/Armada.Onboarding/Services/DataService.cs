namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Payments;

    /// <summary>
    /// The Data page: exports streamed through from the Admiral, and account deletion with a grace period followed by
    /// a purge job.
    /// </summary>
    public class DataService
    {
        #region Private-Members

        private readonly string _Header = "[DataService] ";
        private const string _DeletionReason = "Deletion requested";
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;
        private readonly AccountService _Accounts;
        private readonly AccountStateService _States;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <param name="accounts">Account service (password checks).</param>
        /// <param name="states">Account states.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public DataService(OnboardingContext context, SessionService sessions, AccountService accounts, AccountStateService states)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
            _Accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _States = states ?? throw new ArgumentNullException(nameof(states));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Exports of the session's tenant.
        /// </summary>
        /// <param name="session">Tenant admin session (restricted allowed).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Exports.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<List<TenantExport>> ListExportsAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            try
            {
                return await _Context.GatewayFor(session).ListExportsAsync(session.TenantId!, _Sessions.AdmiralToken(session), token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Start an export.
        /// </summary>
        /// <param name="session">Tenant admin session (restricted allowed).</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Export.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<TenantExport> StartExportAsync(PortalSession session, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            string? userToken = _Sessions.AdmiralToken(session);
            try
            {
                TenantExport export = await _Context.GatewayFor(session).StartExportAsync(session.TenantId!, userToken, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(session.AccountId, actor, "admiral.export.start", export.Id + (userToken == null ? " (sysadmin, restricted session)" : ""), token).ConfigureAwait(false);
                return export;
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Open an export's zip for streaming to the browser. Dispose the result.
        /// </summary>
        /// <param name="session">Tenant admin session (restricted allowed).</param>
        /// <param name="exportId">Export id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Download.</returns>
        /// <exception cref="OnboardingException">On Admiral failure.</exception>
        public async Task<AdmiralDownload> DownloadExportAsync(PortalSession session, string exportId, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            string? userToken = _Sessions.AdmiralToken(session);
            try
            {
                AdmiralDownload download = await _Context.GatewayFor(session).DownloadExportAsync(session.TenantId!, exportId, userToken, token).ConfigureAwait(false);
                await _Context.Audit.WriteAsync(session.AccountId, actor, "admiral.export.download", exportId, token).ConfigureAwait(false);
                return download;
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }

        /// <summary>
        /// Deletion status of an account.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status.</returns>
        public async Task<DeletionStatus> GetDeletionAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            DeletionRequest? request = await _Context.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (request == null) return new DeletionStatus { Requested = false };
            return new DeletionStatus
            {
                Requested = !request.Cancelled,
                RequestedUtc = request.RequestedUtc,
                PurgeAfterUtc = request.PurgeAfterUtc,
                Cancelled = request.Cancelled,
                Completed = request.Completed
            };
        }

        /// <summary>
        /// Ask for the account to be deleted: confirm the tenant name and the password; the tenant becomes
        /// PendingDeletion and is purged after the grace period.
        /// </summary>
        /// <param name="session">Tenant admin session (restricted allowed).</param>
        /// <param name="account">Account.</param>
        /// <param name="request">Confirmation.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status.</returns>
        /// <exception cref="OnboardingException">400 when the tenant name does not match, 403 for a wrong password,
        /// 409 when deletion was already requested.</exception>
        public async Task<DeletionStatus> RequestDeletionAsync(PortalSession session, Account account, DeletionCreateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(account);
            ArgumentNullException.ThrowIfNull(request);
            if (account.State == AccountStateEnum.PendingDeletion) throw OnboardingException.Conflict("Deletion was already requested.");
            if (account.State == AccountStateEnum.Deleted) throw OnboardingException.Conflict("This account was deleted.");
            if (!String.Equals((request.ConfirmTenantName ?? "").Trim(), account.TenantName, StringComparison.Ordinal))
            {
                throw OnboardingException.BadRequest("Type the tenant name exactly to confirm.");
            }

            await _Accounts.RequirePasswordAsync(session, request.Password, token).ConfigureAwait(false);
            DateTime now = _Context.Now;
            DateTime purgeAfter = now.AddDays(_Context.Settings.DeletionGraceDays);
            DeletionRequest deletion = new DeletionRequest
            {
                Id = OnboardingIds.New(OnboardingIds.Deletion),
                AccountId = account.Id,
                TenantId = account.TenantId,
                RequestedBy = session.Email ?? session.UserId ?? "",
                RequestedUtc = now,
                PurgeAfterUtc = purgeAfter
            };
            // The request first: an account that waits for a deletion nobody recorded could be neither purged nor kept.
            await _Context.Database.DeletionRequests.CreateAsync(deletion, token).ConfigureAwait(false);
            AccountStateEnum stateBefore = account.State;
            string? reasonBefore = account.StateReason;
            try
            {
                await _States.SetAsync(account, AccountStateEnum.PendingDeletion, _DeletionReason, purgeAfter, actor, token).ConfigureAwait(false);
            }
            catch (Exception e)
            {
                // The Admiral may have taken it without answering, and it purges a tenant that waits for its deletion. So it is
                // put back first; when that fails too, the deletion stands, where the person sees it and can cancel it.
                if (await UndoDeletionAsync(account, stateBefore, reasonBefore, e).ConfigureAwait(false))
                {
                    deletion.Cancelled = true;
                    deletion.CancelledUtc = _Context.Now;
                    await _Context.Database.DeletionRequests.UpdateAsync(deletion, CancellationToken.None).ConfigureAwait(false);
                    throw;
                }

                account.State = AccountStateEnum.PendingDeletion;
                account.StateReason = _DeletionReason;
                account.LastUpdateUtc = _Context.Now;
                await _Context.Database.Accounts.UpdateAsync(account, CancellationToken.None).ConfigureAwait(false);
                await _Context.Database.Sessions.RestrictByTenantAsync(account.TenantId, CancellationToken.None).ConfigureAwait(false);
                _Context.Logging.Warn(_Header + "the deletion of " + account.Id + " was not confirmed and could not be undone, so it stands: " + e.Message);
            }

            await _Context.Audit.WriteAsync(account.Id, actor, "deletion.request", "purge after " + purgeAfter.ToString("o"), token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.DeletionRequested(account.OwnerEmail, account.TenantName, purgeAfter), token).ConfigureAwait(false);
            return await GetDeletionAsync(account, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Cancel a pending deletion: the account is Active again, or Suspended when staff or its subscription suspend it.
        /// </summary>
        /// <param name="account">Account.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status.</returns>
        /// <exception cref="OnboardingException">409 when there is no pending deletion.</exception>
        public async Task<DeletionStatus> CancelDeletionAsync(Account account, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            DeletionRequest? deletion = await _Context.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (account.State != AccountStateEnum.PendingDeletion || deletion == null || deletion.Cancelled || deletion.Completed)
            {
                throw OnboardingException.Conflict("There is no pending deletion to cancel.");
            }

            Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
            string? suspended = account.StaffHold ? "Suspended by support" : BillingService.SuspensionReason(subscription, _Context.Now, _Context.Settings.PastDueGraceDays);
            await _States.SetAsync(account, suspended == null ? AccountStateEnum.Active : AccountStateEnum.Suspended, suspended, null, actor, token).ConfigureAwait(false);
            deletion.Cancelled = true;
            deletion.CancelledUtc = _Context.Now;
            await _Context.Database.DeletionRequests.UpdateAsync(deletion, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, actor, "deletion.cancel", deletion.Id, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.DeletionCancelled(account.OwnerEmail, account.TenantName), token).ConfigureAwait(false);
            return await GetDeletionAsync(account, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Purge every account whose grace period ended. A 404 from the Admiral means its own housekeeping purged the
        /// tenant already, which counts as done.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Accounts purged.</returns>
        public async Task<int> RunPurgeAsync(CancellationToken token = default)
        {
            int purged = 0;
            foreach (DeletionRequest deletion in await _Context.Database.DeletionRequests.ListDueAsync(_Context.Now, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                Account? account = await _Context.Database.Accounts.ReadAsync(deletion.AccountId, token).ConfigureAwait(false);
                // Deleted and still listed: the last steps did not finish, and each is safe to take again.
                if (account == null || account.State != AccountStateEnum.PendingDeletion && account.State != AccountStateEnum.Deleted) continue;
                DeletionRequest? latest = await _Context.Database.DeletionRequests.ReadLatestByAccountAsync(account.Id, token).ConfigureAwait(false);
                if (latest != null && latest.Id != deletion.Id) continue;
                if (await PurgeAsync(account, deletion, token).ConfigureAwait(false)) purged++;
            }

            return purged;
        }

        #endregion

        #region Private-Methods

        private async Task<bool> UndoDeletionAsync(Account account, AccountStateEnum state, string? reason, Exception failure)
        {
            // The Admiral refused it, so there is nothing to undo.
            if (failure.InnerException is AdmiralGatewayException refused && refused.StatusCode >= 400 && refused.StatusCode < 500 && refused.StatusCode != 408) return true;
            try
            {
                await _States.SetAsync(account, state, reason, null, RequestActor.System, CancellationToken.None).ConfigureAwait(false);
                return true;
            }
            catch (OnboardingException e)
            {
                _Context.Logging.Warn(_Header + "could not undo the deletion of " + account.Id + ": " + e.Message);
                return false;
            }
        }

        private async Task<bool> PurgeAsync(Account account, DeletionRequest deletion, CancellationToken token)
        {
            IAdmiralGateway gateway = _Context.GatewayFor(account);
            string receipt;
            try
            {
                TenantPurgeReceipt result = await gateway.PurgeTenantAsync(account.TenantId, token).ConfigureAwait(false);
                receipt = OnboardingJson.Serialize(result);
            }
            catch (AdmiralGatewayException e) when (e.StatusCode == 404)
            {
                receipt = deletion.Receipt ?? OnboardingJson.Serialize(new TenantPurgeReceipt { TenantId = account.TenantId, PurgedUtc = _Context.Now });
                _Context.Logging.Info(_Header + "tenant " + account.TenantId + " was already purged by the Admiral");
            }
            catch (AdmiralGatewayException e)
            {
                deletion.Attempts++;
                deletion.LastError = e.Message;
                await _Context.Database.DeletionRequests.UpdateAsync(deletion, token).ConfigureAwait(false);
                _Context.Logging.Warn(_Header + "purge of " + account.TenantId + " failed (attempt " + deletion.Attempts + "): " + e.Message);
                return false;
            }

            await _Context.Audit.WriteAsync(account.Id, RequestActor.System, "admiral.tenant.purge", account.TenantId, token).ConfigureAwait(false);
            deletion.Receipt = receipt;
            Subscription? subscription = await _Context.Database.Subscriptions.ReadByAccountAsync(account.Id, token).ConfigureAwait(false);
            if (subscription?.ProviderSubscriptionId != null && _Context.Payments.Enabled)
            {
                try
                {
                    await _Context.Payments.CancelNowAsync(subscription.ProviderSubscriptionId, token).ConfigureAwait(false);
                }
                catch (PaymentProviderException e)
                {
                    // The deletion is not complete while the customer is still billed: the next run tries again.
                    deletion.Attempts++;
                    deletion.LastError = "The subscription could not be cancelled: " + e.Message;
                    await _Context.Database.DeletionRequests.UpdateAsync(deletion, token).ConfigureAwait(false);
                    _Context.Logging.Warn(_Header + "could not cancel the provider subscription of " + account.Id + " (attempt " + deletion.Attempts + "): " + e.Message);
                    return false;
                }
            }

            if (subscription != null)
            {
                subscription.Status = SubscriptionStatusEnum.Canceled;
                subscription.LastUpdateUtc = _Context.Now;
                await _Context.Database.Subscriptions.UpdateAsync(subscription, token).ConfigureAwait(false);
            }

            await _Context.Database.Sessions.DeleteByTenantAsync(account.TenantId, token).ConfigureAwait(false);
            await _Context.Database.AccountUsers.DeleteByTenantAsync(account.TenantId, token).ConfigureAwait(false);
            account.State = AccountStateEnum.Deleted;
            account.StateReason = "Deleted at the owner's request";
            account.LastUpdateUtc = _Context.Now;
            await _Context.Database.Accounts.UpdateAsync(account, token).ConfigureAwait(false);
            deletion.Completed = true;
            deletion.CompletedUtc = _Context.Now;
            deletion.LastError = null;
            await _Context.Database.DeletionRequests.UpdateAsync(deletion, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(account.Id, RequestActor.System, "account.deleted", deletion.Id, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.DeletionCompleted(account.OwnerEmail, account.TenantName), token).ConfigureAwait(false);
            return true;
        }

        #endregion
    }
}
