namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Models;
    using SyslogLogging;

    /// <summary>
    /// Writes the audit log: every portal and staff action that changes something and every Admiral call made on an
    /// account's behalf. Never throws; a failed write is logged. Never pass secrets in the detail.
    /// </summary>
    public class AuditService
    {
        private readonly string _Header = "[AuditService] ";
        private readonly OnboardingDatabase _Database;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="time">Clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AuditService(OnboardingDatabase database, TimeProvider time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Time = time ?? throw new ArgumentNullException(nameof(time));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Append an entry.
        /// </summary>
        /// <param name="accountId">Account, or null.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="action">Action name.</param>
        /// <param name="detail">Detail (no secrets).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task WriteAsync(string? accountId, RequestActor actor, string action, string? detail = null, CancellationToken token = default)
        {
            actor ??= RequestActor.System;
            AuditEntry entry = new AuditEntry
            {
                Id = OnboardingIds.New(OnboardingIds.Audit),
                AccountId = accountId,
                ActorType = actor.Type,
                ActorId = actor.Id,
                ActorEmail = actor.Email,
                Action = action,
                Detail = detail != null && detail.Length > 2000 ? detail.Substring(0, 2000) : detail,
                IpAddress = actor.IpAddress,
                CreatedUtc = _Time.GetUtcNow().UtcDateTime
            };

            try
            {
                await _Database.Audit.CreateAsync(entry, token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not write audit entry " + action + ": " + e.Message);
            }
        }
    }
}
