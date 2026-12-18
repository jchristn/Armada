namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;

    /// <summary>
    /// Emails the account's address and the tenant's other administrators when somebody outside the tenant changed an
    /// administrator's account. The Admirals record who is told; they have no mailer. An address that fails is tried again on
    /// every pass for a day. One pass runs at a time, under the job's lease.
    /// </summary>
    public class AccountNoticeService
    {
        private static readonly TimeSpan _GiveUpAfter = TimeSpan.FromHours(24);
        private readonly string _Header = "[AccountNotices] ";
        private readonly OnboardingContext _Context;
        private readonly Dictionary<string, HashSet<string>> _Delivered = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        public AccountNoticeService(OnboardingContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Send the emails that are due on every Admiral. An Admiral that does not answer does not keep the others waiting.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Notices finished.</returns>
        public async Task<int> SendDueAsync(CancellationToken token = default)
        {
            int finished = 0;
            foreach (IAdmiralGateway gateway in _Context.Admirals.All)
            {
                try
                {
                    foreach (AccountNotice notice in await gateway.ListUnsentAccountNoticesAsync(token).ConfigureAwait(false))
                    {
                        if (!await SendAsync(gateway, notice, token).ConfigureAwait(false)) continue;
                        await gateway.MarkAccountNoticeSentAsync(notice.Id, token).ConfigureAwait(false);
                        _Delivered.Remove(notice.Id);
                        finished++;
                    }
                }
                catch (AdmiralGatewayException e)
                {
                    _Context.Logging.Warn(_Header + "account notices of Admiral " + gateway.AdmiralId + " could not be sent: " + e.Message);
                }
            }

            return finished;
        }

        private async Task<bool> SendAsync(IAdmiralGateway gateway, AccountNotice notice, CancellationToken token)
        {
            string tenantName = (await gateway.GetTenantAsync(notice.TenantId, token).ConfigureAwait(false))?.Name ?? notice.TenantId;
            if (!_Delivered.TryGetValue(notice.Id, out HashSet<string>? delivered)) _Delivered[notice.Id] = delivered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string recipient in notice.Recipients.Where(r => !delivered.Contains(r)).ToList())
            {
                if (await _Context.SendEmailAsync(_Context.Templates.AdministratorChanged(recipient, tenantName, notice), token).ConfigureAwait(false)) delivered.Add(recipient);
            }

            if (notice.Recipients.All(delivered.Contains)) return true;
            if (_Context.Now - notice.CreatedUtc < _GiveUpAfter) return false;
            _Context.Logging.Warn(_Header + "gave up on " + notice.Recipients.Count(r => !delivered.Contains(r)) + " address(es) of account notice " + notice.Id);
            return true;
        }
    }
}
