namespace Armada.Onboarding.Jobs
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Runs the background jobs: provisioning retries, the purge after the deletion grace period, dunning, account notices, expired
    /// session cleanup, and the nightly reconciliation. Safe with several replicas: each job runs only on the replica
    /// holding its lease row in the database, and the rows the jobs change are claimed with conditional updates.
    /// </summary>
    public class JobRunner : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// This replica's lease holder id.
        /// </summary>
        public string ReplicaId { get; } = Environment.MachineName + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);

        #endregion

        #region Private-Members

        private readonly string _Header = "[JobRunner] ";
        private readonly OnboardingContext _Context;
        private readonly ProvisioningService _Provisioning;
        private readonly DataService _Data;
        private readonly BillingService _Billing;
        private readonly AccountNoticeService _Notices;
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();
        private Task? _Loop = null;
        private string? _LastReconcileDay = null;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="provisioning">Provisioning.</param>
        /// <param name="data">Data (purge).</param>
        /// <param name="billing">Billing (dunning, reconciliation).</param>
        /// <param name="notices">Account notices.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public JobRunner(OnboardingContext context, ProvisioningService provisioning, DataService data, BillingService billing, AccountNoticeService notices)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Provisioning = provisioning ?? throw new ArgumentNullException(nameof(provisioning));
            _Data = data ?? throw new ArgumentNullException(nameof(data));
            _Billing = billing ?? throw new ArgumentNullException(nameof(billing));
            _Notices = notices ?? throw new ArgumentNullException(nameof(notices));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the loop.
        /// </summary>
        public void Start()
        {
            if (_Loop != null) return;
            _Loop = Task.Run(() => LoopAsync(_Stop.Token));
        }

        /// <summary>
        /// Run every due job once (the loop body; tests call it directly).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task RunOnceAsync(CancellationToken token = default)
        {
            TimeSpan leaseLength = TimeSpan.FromSeconds(Math.Max(30, _Context.Settings.JobIntervalSeconds * 3));
            await RunJobAsync("provisioning", leaseLength, () => _Provisioning.RetryPendingAsync(token), token).ConfigureAwait(false);
            await RunJobAsync("purge", leaseLength, () => _Data.RunPurgeAsync(token), token).ConfigureAwait(false);
            await RunJobAsync("dunning", leaseLength, () => _Billing.RunDunningAsync(token), token).ConfigureAwait(false);
            await RunJobAsync("account-notices", leaseLength, () => _Notices.SendDueAsync(token), token).ConfigureAwait(false);
            await RunJobAsync("sessions", leaseLength, () => _Context.Database.Sessions.DeleteExpiredAsync(_Context.Now, token), token).ConfigureAwait(false);

            DateTime now = _Context.Now;
            string day = now.ToString("yyyyMMdd");
            if (now.Hour >= _Context.Settings.ReconciliationHourUtc && !String.Equals(_LastReconcileDay, day, StringComparison.Ordinal))
            {
                _LastReconcileDay = day;
                await RunJobAsync("reconcile-" + day, TimeSpan.FromDays(2), async () => { await _Billing.ReconcileAsync(token).ConfigureAwait(false); return 1; }, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Stop the loop and wait for it.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _Stop.Cancel();
            try
            {
                _Loop?.Wait(TimeSpan.FromSeconds(10));
            }
            catch (AggregateException)
            {
            }

            _Stop.Dispose();
            GC.SuppressFinalize(this);
        }

        #endregion

        #region Private-Methods

        private async Task LoopAsync(CancellationToken token)
        {
            _Context.Logging.Info(_Header + "background jobs started as " + ReplicaId);
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await RunOnceAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception e)
                {
                    _Context.Logging.Warn(_Header + "job pass failed: " + e.Message);
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(_Context.Settings.JobIntervalSeconds), token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task RunJobAsync(string name, TimeSpan leaseLength, Func<Task<int>> job, CancellationToken token)
        {
            DateTime now = _Context.Now;
            if (!await _Context.Database.JobLeases.TryAcquireAsync(name, ReplicaId, now, now + leaseLength, token).ConfigureAwait(false)) return;
            try
            {
                int count = await job().ConfigureAwait(false);
                if (count > 0) _Context.Logging.Debug(_Header + name + ": " + count);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _Context.Logging.Warn(_Header + name + " failed: " + e.Message);
            }
        }

        #endregion
    }
}
