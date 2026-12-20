namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Holds back the account of an administrator that somebody outside its tenant created, reset, promoted or turned on
    /// again, and records who must be told (AG-2.23). The wait is fixed when the change is made, so a setting that is lowered
    /// later does not shorten it. An account that is held back counts as outside too: it cannot pass its own change on to
    /// another account that would not wait. Thread safe.
    /// </summary>
    public sealed class AccountChangeService
    {
        #region Public-Members

        /// <summary>
        /// Called with the event of each change that was made, to send it to the tenant's administrators and to the account.
        /// Null calls nothing.
        /// </summary>
        public Action<ArmadaEvent>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[AccountChangeService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly Func<DateTime> _Clock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Admiral settings, read on every call.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="clock">UTC clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">The database, settings or logging is missing.</exception>
        public AccountChangeService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, Func<DateTime>? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store a user, and the notice first when the change needs one, so that no account works before its hold does.
        /// </summary>
        /// <param name="caller">Who makes the change.</param>
        /// <param name="before">The account as it is, or null when it is being created.</param>
        /// <param name="after">The account as it will be.</param>
        /// <param name="store">Stores the account.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored account.</returns>
        /// <exception cref="ArgumentNullException">The caller, the account or the store is missing.</exception>
        public async Task<UserMaster> StoreAsync(AuthContext caller, UserMaster? before, UserMaster after, Func<Task<UserMaster>> store, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (after == null) throw new ArgumentNullException(nameof(after));
            if (store == null) throw new ArgumentNullException(nameof(store));
            AccountNotice? notice = await BuildAsync(caller, before, after, token).ConfigureAwait(false);
            if (notice == null) return await store().ConfigureAwait(false);
            await _Database.AccountNotices.CreateAsync(notice, token).ConfigureAwait(false);
            UserMaster stored;
            try
            {
                stored = await store().ConfigureAwait(false);
            }
            catch (Exception)
            {
                await _Database.AccountNotices.DeleteAsync(notice.Id, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            await AnnounceAsync(notice).ConfigureAwait(false);
            return stored;
        }

        /// <summary>
        /// Refuse a reveal, a loan or a command on a host to an account that is held back.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, or null when nothing holds the account.</returns>
        /// <exception cref="ArgumentNullException">The caller is missing.</exception>
        public async Task<ActRefusal?> CheckAsync(AuthContext caller, CancellationToken token = default)
        {
            return await ReadHoldAsync(_Database, caller, _Clock(), token).ConfigureAwait(false);
        }

        /// <summary>
        /// The refusal of an account that is held back, for a rule that has no service at hand.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, or null when nothing holds the account.</returns>
        /// <exception cref="ArgumentNullException">The database or the caller is missing.</exception>
        public static async Task<ActRefusal?> ReadHoldAsync(DatabaseDriver database, AuthContext caller, DateTime nowUtc, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(caller.UserId)) return null;
            AccountNotice? hold = await database.AccountNotices.ReadHoldAsync(caller.UserId, nowUtc, token).ConfigureAwait(false);
            return hold == null ? null : new ActRefusal(ActRefusal.AccountHeld, "Somebody outside this tenant changed your account, so it can reveal tokens, lend approvals, choose where a secret is sent and run commands on hosts only from "
                + hold.HeldUntilUtc!.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC. Another administrator of the tenant can do it now.");
        }

        #endregion

        #region Private-Methods

        private async Task<AccountNotice?> BuildAsync(AuthContext caller, UserMaster? before, UserMaster after, CancellationToken token)
        {
            int hours = _Settings.Access.HoldHours(_Settings.HostedMode);
            if (hours == 0 && !_Settings.HostedMode) return null;
            AccountChangeEnum? change = ChangeOf(before, after);
            if (change == null || !await IsOutsideAsync(caller, after, token).ConfigureAwait(false)) return null;

            string email = before?.Email ?? after.Email;
            List<UserMaster> people = await _Database.Users.EnumerateAsync(after.TenantId, token).ConfigureAwait(false);
            DateTime now = _Clock();
            return new AccountNotice
            {
                TenantId = after.TenantId,
                UserId = after.Id,
                Email = email,
                Change = change.Value,
                ChangedByUserId = caller.UserId,
                BySignUpService = caller.CredentialKind == CredentialKindEnum.Provisioning,
                Recipients = people.Where(u => u.Active && IsAdministrator(u) && u.Id != after.Id && u.Id != Constants.SystemUserId).Select(u => u.Email)
                    .Prepend(email).Distinct(StringComparer.OrdinalIgnoreCase).Take(CollectionLimits.MaxRequestItems).ToList(),
                HeldUntilUtc = hours == 0 || change == AccountChangeEnum.EmailChanged ? null : now.AddHours(hours),
                CreatedUtc = now
            };
        }

        // The worst change names the notice. A change of the address holds nothing back by itself: what follows it, a new
        // password, does.
        private static AccountChangeEnum? ChangeOf(UserMaster? before, UserMaster after)
        {
            if (!IsAdministrator(after)) return null;
            if (before == null) return AccountChangeEnum.Created;
            if (!IsAdministrator(before) || (after.IsAdmin && !before.IsAdmin)) return AccountChangeEnum.Promoted;
            if (!String.Equals(before.PasswordSha256, after.PasswordSha256, StringComparison.Ordinal)) return AccountChangeEnum.PasswordReset;
            if (!before.Active && after.Active) return AccountChangeEnum.Reactivated;
            return String.Equals(before.Email, after.Email, StringComparison.OrdinalIgnoreCase) ? null : AccountChangeEnum.EmailChanged;
        }

        private async Task<bool> IsOutsideAsync(AuthContext caller, UserMaster account, CancellationToken token)
        {
            if (caller.CredentialKind == CredentialKindEnum.Provisioning) return true;
            if (!String.Equals(caller.TenantId, account.TenantId, StringComparison.Ordinal)) return true;
            if (String.Equals(caller.UserId, account.Id, StringComparison.Ordinal)) return false;
            return await CheckAsync(caller, token).ConfigureAwait(false) != null;
        }

        private static bool IsAdministrator(UserMaster user)
        {
            return user.IsAdmin || user.IsTenantAdmin;
        }

        private async Task AnnounceAsync(AccountNotice notice)
        {
            string what = notice.Change switch
            {
                AccountChangeEnum.Created => "Administrator " + notice.Email + " was added to this tenant",
                AccountChangeEnum.Promoted => notice.Email + " was made an administrator",
                AccountChangeEnum.PasswordReset => "The password of administrator " + notice.Email + " was set",
                AccountChangeEnum.Reactivated => "The account of administrator " + notice.Email + " was turned on again",
                _ => "The address of administrator " + notice.Email + " was changed"
            };
            ArmadaEvent evt = new ArmadaEvent(AccountNotice.EventType, what + (notice.BySignUpService ? " through the account portal." : " by somebody outside this tenant."))
            {
                TenantId = notice.TenantId,
                UserId = notice.UserId,
                EntityType = "user",
                EntityId = notice.UserId
            };
            _Logging.Info(_Header + notice.Change + " of " + notice.UserId + " in tenant " + notice.TenantId + " by " + notice.ChangedByUserId + " (" + notice.Id + ")");
            try
            {
                await _Database.Events.CreateAsync(evt).ConfigureAwait(false);
                OnChanged?.Invoke(evt);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not announce " + notice.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
