namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Scheduled verification of runtime logins (ML-3.3). The first pass after start verifies every active login (so a
    /// restarted Admiral re-checks each login before its captains are used again); later passes verify each login once per
    /// <see cref="RuntimeLoginSettings.VerifyIntervalMinutes"/>, read on every pass. Verification runs through
    /// <see cref="IRuntimeLoginOperations.VerifyAsync"/>, which records the observation and quarantines or releases the
    /// bound captains. A login that becomes SignedOut or Expired, and a sign-in expiring within
    /// <see cref="RuntimeLoginSettings.ExpiryWarningDays"/>, is logged, written to the event log
    /// (<c>runtime_login.signed_out</c>, <c>runtime_login.expiring</c>) and passed to <see cref="OnNotification"/>.
    /// Thread safe; one pass runs at a time.
    /// </summary>
    public class RuntimeLoginVerificationService : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Event type written when a login becomes signed out or expired.
        /// </summary>
        public static readonly string SignedOutEventType = "runtime_login.signed_out";

        /// <summary>
        /// Event type written when a login's sign-in expires soon.
        /// </summary>
        public static readonly string ExpiringEventType = "runtime_login.expiring";

        /// <summary>
        /// The event type of a notification the service raises for a login: <see cref="SignedOutEventType"/> while the login
        /// is signed out or expired, otherwise <see cref="ExpiringEventType"/> (the service warns of expiry only while the
        /// login is signed in). A <see cref="OnNotification"/> handler receives the message, not the type, and uses this.
        /// </summary>
        /// <param name="login">The notified login.</param>
        /// <returns>The event type.</returns>
        /// <exception cref="ArgumentNullException">The login is null.</exception>
        public static string NotificationEventType(RuntimeLogin login)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            return login.Status == RuntimeLoginStatusEnum.SignedOut || login.Status == RuntimeLoginStatusEnum.Expired
                ? SignedOutEventType
                : ExpiringEventType;
        }

        /// <summary>
        /// Seconds between checks for due logins. Default 60, clamped to 5..3600. A login is verified only when due.
        /// </summary>
        public int CheckIntervalSeconds
        {
            get => _CheckIntervalSeconds;
            set => _CheckIntervalSeconds = value < 5 ? 5 : (value > 3600 ? 3600 : value);
        }

        /// <summary>
        /// Called with a login and an operator-facing message when the login becomes signed out or expired, or its sign-in
        /// expires soon (for example to raise an Armada notification). Exceptions are logged and swallowed. Null (the
        /// default) does nothing beyond the log and event.
        /// </summary>
        public Func<RuntimeLogin, string, Task>? OnNotification { get; set; } = null;

        /// <summary>
        /// Clock. Default <see cref="TimeProvider.System"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? throw new ArgumentNullException(nameof(Time));
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[RuntimeLoginVerificationService] ";
        private readonly IRuntimeLoginOperations _Operations;
        private readonly DatabaseDriver _Database;
        private readonly RuntimeLoginSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, DateTime> _LastAttemptUtc = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, DateTime> _LastExpiryWarningUtc = new ConcurrentDictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _PassGate = new SemaphoreSlim(1, 1);
        private readonly object _LoopLock = new object();
        private CancellationTokenSource? _LoopCancellation = null;
        private Task? _Loop = null;
        private int _CheckIntervalSeconds = 60;
        private TimeProvider _Time = TimeProvider.System;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operations">Runs verification on each login's host.</param>
        /// <param name="database">Database (enumerates logins; writes events).</param>
        /// <param name="settings">Runtime login settings, read on every pass.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RuntimeLoginVerificationService(IRuntimeLoginOperations operations, DatabaseDriver database, RuntimeLoginSettings settings, LoggingModule logging)
        {
            _Operations = operations ?? throw new ArgumentNullException(nameof(operations));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the background loop. Does nothing when it is running.
        /// </summary>
        /// <exception cref="ObjectDisposedException">The service was disposed.</exception>
        public void Start()
        {
            if (_Disposed) throw new ObjectDisposedException(nameof(RuntimeLoginVerificationService));
            lock (_LoopLock)
            {
                if (_Loop != null) return;
                _LoopCancellation = new CancellationTokenSource();
                CancellationToken token = _LoopCancellation.Token;
                _Loop = Task.Run(() => LoopAsync(token));
            }
        }

        /// <summary>
        /// Stop the background loop and wait for the current pass to end.
        /// </summary>
        /// <param name="token">Cancellation token for the wait.</param>
        /// <returns>A task that completes when the loop has stopped.</returns>
        public async Task StopAsync(CancellationToken token = default)
        {
            Task? loop;
            lock (_LoopLock)
            {
                loop = _Loop;
                _LoopCancellation?.Cancel();
                _Loop = null;
            }

            if (loop == null) return;
            try
            {
                await loop.WaitAsync(token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        /// <summary>
        /// Run one pass: verify every active login that is due (or every active login when <paramref name="all"/>), then
        /// raise expiry warnings.
        /// </summary>
        /// <param name="all">Verify every active login regardless of when it was last verified.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of logins verified.</returns>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<int> RunOnceAsync(bool all = false, CancellationToken token = default)
        {
            await _PassGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                int verified = 0;
                DateTime now = _Time.GetUtcNow().UtcDateTime;
                TimeSpan interval = TimeSpan.FromMinutes(_Settings.VerifyIntervalMinutes);
                foreach (RuntimeLogin login in await ActiveLoginsAsync(token).ConfigureAwait(false))
                {
                    token.ThrowIfCancellationRequested();
                    if (!all && _LastAttemptUtc.TryGetValue(login.Id, out DateTime last) && now - last < interval) continue;
                    _LastAttemptUtc[login.Id] = now;

                    RuntimeLogin after;
                    try
                    {
                        after = await _Operations.VerifyAsync(null, login.Id, token).ConfigureAwait(false);
                    }
                    catch (KeyNotFoundException)
                    {
                        continue;
                    }
                    catch (HostedModeRefusedException)
                    {
                        // A login of the Admiral's own host on a hosted Admiral (1.8.0) is never checked there.
                        _Logging.Debug(_Header + "skipped runtime login " + login.Id + ": it is on the Admiral's host and this Admiral is hosted");
                        continue;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException))
                    {
                        _Logging.Warn(_Header + "could not verify runtime login " + login.Id + ": " + ex.GetType().Name + ": " + ex.Message);
                        continue;
                    }

                    verified++;
                    await ReportAsync(login.Status, after, now, token).ConfigureAwait(false);
                }

                return verified;
            }
            finally
            {
                _PassGate.Release();
            }
        }

        /// <summary>
        /// Verify one login now, outside the schedule, as when a mission launched on it failed in a way that may mean it
        /// signed out (UT-01). The probe records the observation and moves the login's captains through the sign-out
        /// gate like a scheduled check; a login newly found signed out records the same event and notification. Runs
        /// whether or not scheduled verification is enabled.
        /// </summary>
        /// <param name="loginId">Runtime login identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login after the probe, or null when it does not exist or is not active.</returns>
        /// <exception cref="ArgumentNullException">loginId is null or empty.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<RuntimeLogin?> VerifyNowAsync(string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            RuntimeLogin? before = await _Database.RuntimeLogins.ReadAsync(loginId, token).ConfigureAwait(false);
            if (before == null || !before.Active) return null;

            DateTime now = _Time.GetUtcNow().UtcDateTime;
            _LastAttemptUtc[loginId] = now;
            RuntimeLogin after;
            try
            {
                after = await _Operations.VerifyAsync(null, loginId, token).ConfigureAwait(false);
            }
            catch (KeyNotFoundException)
            {
                return null;
            }
            catch (HostedModeRefusedException)
            {
                return null;
            }

            await ReportAsync(before.Status, after, now, token).ConfigureAwait(false);
            return after;
        }

        /// <summary>
        /// Re-check the active logins on a Harbor that just linked whose last check could not reach it (Unreachable) or
        /// that were never checked (Unverified). A check that ran while the Harbor was offline, for example the startup
        /// pass of an Admiral that restarted a few seconds before its Harbors reconnected, otherwise keeps those logins and
        /// their captains waiting until the next scheduled pass. Runs whether or not scheduled verification is enabled.
        /// </summary>
        /// <param name="harborId">The Harbor that linked.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of logins re-checked.</returns>
        /// <exception cref="ArgumentNullException">harborId is null or empty.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<int> VerifyHarborLoginsAsync(string harborId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            int verified = 0;
            foreach (RuntimeLogin login in await ActiveLoginsAsync(token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                if (!String.Equals(login.HarborId, harborId, StringComparison.Ordinal)) continue;
                if (login.Status != RuntimeLoginStatusEnum.Unreachable && login.Status != RuntimeLoginStatusEnum.Unverified) continue;
                try
                {
                    if (await VerifyNowAsync(login.Id, token).ConfigureAwait(false) != null) verified++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not re-check runtime login " + login.Id + " after Harbor " + harborId + " linked: " + ex.GetType().Name + ": " + ex.Message);
                }
            }

            if (verified > 0) _Logging.Info(_Header + "re-checked " + verified + " runtime login(s) after Harbor " + harborId + " linked");
            return verified;
        }

        /// <summary>
        /// Run one scheduled pass when <see cref="RuntimeLoginSettings.VerificationEnabled"/> is on: the same work as
        /// <see cref="RunOnceAsync"/>. With the schedule off nothing is probed and the method returns -1.
        /// </summary>
        /// <param name="all">Verify every active login regardless of when it was last attempted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of logins verified, or -1 when scheduled verification is disabled.</returns>
        /// <exception cref="OperationCanceledException">The token was canceled.</exception>
        public async Task<int> RunScheduledPassAsync(bool all = false, CancellationToken token = default)
        {
            if (!_Settings.VerificationEnabled) return -1;
            return await RunOnceAsync(all, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop the loop and release resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Release resources.
        /// </summary>
        /// <param name="disposing">Whether called from <see cref="Dispose()"/>.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_Disposed) return;
            _Disposed = true;
            if (!disposing) return;
            lock (_LoopLock)
            {
                _LoopCancellation?.Cancel();
                _LoopCancellation?.Dispose();
                _LoopCancellation = null;
                _Loop = null;
            }
        }

        private async Task LoopAsync(CancellationToken token)
        {
            bool first = true;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // A disabled schedule is re-read every tick, so turning it back on resumes with a full pass.
                    if (await RunScheduledPassAsync(first, token).ConfigureAwait(false) >= 0) first = false;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "verification pass failed: " + ex.GetType().Name + ": " + ex.Message);
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_CheckIntervalSeconds), _Time, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

        private async Task<List<RuntimeLogin>> ActiveLoginsAsync(CancellationToken token)
        {
            List<RuntimeLogin> logins = new List<RuntimeLogin>();
            RuntimeLoginFilter filter = new RuntimeLoginFilter { Active = true };
            ScopedEnumerationFilter everyTenant = new ScopedEnumerationFilter();
            for (int page = 1; page <= 100; page++)
            {
                EnumerationQuery query = new EnumerationQuery { PageNumber = page, PageSize = 1000, Order = EnumerationOrderEnum.CreatedAscending };
                EnumerationResult<RuntimeLogin> result = await _Database.RuntimeLogins.EnumeratePageAsync(query, filter, everyTenant, token).ConfigureAwait(false);
                logins.AddRange(result.Objects);
                if (result.Objects.Count == 0 || logins.Count >= result.TotalRecords) break;
            }

            return logins;
        }

        private async Task ReportAsync(RuntimeLoginStatusEnum before, RuntimeLogin after, DateTime now, CancellationToken token)
        {
            bool signedOut = after.Status == RuntimeLoginStatusEnum.SignedOut || after.Status == RuntimeLoginStatusEnum.Expired;
            bool wasSignedOut = before == RuntimeLoginStatusEnum.SignedOut || before == RuntimeLoginStatusEnum.Expired;
            if (signedOut && !wasSignedOut)
            {
                string message = "Runtime login '" + after.Name + "' (" + after.Runtime + ") is " + after.Status
                    + ". Its captains are quarantined (" + RuntimeLoginCaptainGate.Reason + ") until it verifies again. Sign in again, then choose Verify.";
                _Logging.Warn(_Header + message);
                await RecordAsync(SignedOutEventType, after, message, token).ConfigureAwait(false);
                await NotifyAsync(after, message).ConfigureAwait(false);
            }

            if (after.LoginExpiresUtc.HasValue && after.Status == RuntimeLoginStatusEnum.SignedIn)
            {
                DateTime expires = after.LoginExpiresUtc.Value;
                bool soon = expires > now && expires - now <= TimeSpan.FromDays(_Settings.ExpiryWarningDays);
                bool warnedToday = _LastExpiryWarningUtc.TryGetValue(after.Id, out DateTime warned) && now - warned < TimeSpan.FromDays(1);
                if (soon && !warnedToday)
                {
                    _LastExpiryWarningUtc[after.Id] = now;
                    string message = "The sign-in of runtime login '" + after.Name + "' (" + after.Runtime + ") expires on "
                        + expires.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC. Sign in again before then.";
                    _Logging.Warn(_Header + message);
                    await RecordAsync(ExpiringEventType, after, message, token).ConfigureAwait(false);
                    await NotifyAsync(after, message).ConfigureAwait(false);
                }
            }
        }

        private async Task RecordAsync(string eventType, RuntimeLogin login, string message, CancellationToken token)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(eventType, message);
                evt.TenantId = login.TenantId;
                evt.UserId = login.UserId;
                evt.EntityType = "runtime_login";
                evt.EntityId = login.Id;
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record " + eventType + " for " + login.Id + ": " + ex.Message);
            }
        }

        private async Task NotifyAsync(RuntimeLogin login, string message)
        {
            Func<RuntimeLogin, string, Task>? handler = OnNotification;
            if (handler == null) return;
            try
            {
                await handler(login, message).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "notification handler failed for " + login.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
