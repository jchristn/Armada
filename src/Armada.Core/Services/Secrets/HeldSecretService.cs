namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The Admiral's side of secrets that live on a Harbor's computer (AG-8.1, AG-8.33): it tells the Harbor which ones belong
    /// there, and records when one got a value and when a person revealed one there. It never receives a value. Thread safe.
    /// </summary>
    public sealed class HeldSecretService
    {
        #region Public-Members

        /// <summary>
        /// Client recorded on a reveal made at a Harbor's computer.
        /// </summary>
        public const string RevealClient = "Harbor";

        /// <summary>
        /// Sends a list to a connected Harbor. Null sends nothing, and the Harbor gets the list when it next reports.
        /// </summary>
        public Func<string, HarborHeldSecretList, CancellationToken, Task>? Send { get; set; } = null;

        /// <summary>
        /// Announces a reveal made at a Harbor's computer.
        /// </summary>
        public Action<Reveal>? OnRevealed { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[HeldSecretService] ";
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Store;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="store">The vault.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public HeldSecretService(DatabaseDriver database, ISecretStore store, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Store = store ?? throw new ArgumentNullException(nameof(store));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record a Harbor's report. Only secrets of that Harbor, in its own tenant, are touched.
        /// </summary>
        /// <param name="harborId">The Harbor the report came from, as its link was authenticated.</param>
        /// <param name="report">The report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The list to answer with, or null when the Harbor is not registered to a tenant.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public async Task<HarborHeldSecretList?> ReportedAsync(string harborId, HarborHeldSecretReport report, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(harborId);
            ArgumentNullException.ThrowIfNull(report);
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(harbor?.TenantId)) return null;
            List<Secret> secrets = await _Database.VaultSecrets.EnumerateByHarborAsync(harbor.TenantId, harborId, token).ConfigureAwait(false);
            HarborHeldSecretList list = ListOf(secrets);
            DateTime latest = DateTime.UtcNow.AddMinutes(5);
            foreach (HarborHeldSecretState state in report.Secrets.Take(CollectionLimits.MaxRequestItems * 10))
            {
                Secret? secret = secrets.Find(s => s.Id == state.SecretId && s.Location == Secret.LocationHarbor);
                // A computer whose clock is ahead must not make every later value look older.
                DateTime setUtc = state.ValueSetUtc.ToUniversalTime() > latest ? latest : state.ValueSetUtc.ToUniversalTime();
                if (secret != null && await _Store.RecordHeldAsync(secret, setUtc, state.ExpiresUtc?.ToUniversalTime(), harbor.UserId, token).ConfigureAwait(false))
                    _Logging.Info(_Header + "secret " + secret.Id + " got a value on Harbor " + harborId);
            }

            foreach (HarborHeldSecretReveal reported in report.Reveals.Take(HostSecretStore.MaxPendingReveals))
            {
                if (reported.RevealId == null || reported.RevealId.Length > 64 || !reported.RevealId.StartsWith(Constants.RevealIdPrefix, StringComparison.Ordinal)) continue;
                await RecordRevealAsync(harbor, secrets.Find(s => s.Id == reported.SecretId), reported, token).ConfigureAwait(false);
                list.RecordedRevealIds.Add(reported.RevealId);
            }

            return list;
        }

        /// <summary>
        /// Tell a Harbor that one of its secrets was created, renamed or deleted.
        /// </summary>
        /// <param name="secret">The secret as it is or was.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        public async Task ChangedAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (Send == null || secret.HarborId == null || secret.Location != Secret.LocationHarbor) return;
            try
            {
                List<Secret> secrets = await _Database.VaultSecrets.EnumerateByHarborAsync(secret.TenantId, secret.HarborId, token).ConfigureAwait(false);
                HarborHeldSecretList list = ListOf(secrets);
                if (!secrets.Exists(s => s.Id == secret.Id)) list.DeletedIds.Add(secret.Id);
                await Send(secret.HarborId, list, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Debug(_Header + "Harbor " + secret.HarborId + " was not told about secret " + secret.Id + ": " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        private async Task RecordRevealAsync(Harbor harbor, Secret? secret, HarborHeldSecretReveal reported, CancellationToken token)
        {
            if (secret == null)
            {
                _Logging.Warn(_Header + "Harbor " + harbor.Id + " reported a reveal of " + reported.SecretId + ", which is not one of its secrets");
                return;
            }

            if (await _Database.Reveals.ExistsAsync(reported.RevealId, token).ConfigureAwait(false)) return;
            string reason = (reported.Reason ?? String.Empty).Trim();
            Reveal reveal = await _Database.Reveals.CreateAsync(new Reveal
            {
                Id = reported.RevealId,
                TenantId = harbor.TenantId!,
                RevealedByUserId = harbor.UserId ?? "",
                SubjectKind = Reveal.SecretKind,
                SubjectId = secret.Id,
                Reason = reason.Length > RevealRequest.MaxReasonLength ? reason.Substring(0, RevealRequest.MaxReasonLength) : reason,
                HarborId = harbor.Id,
                Client = RevealClient,
                CreatedUtc = reported.RevealedUtc.ToUniversalTime()
            }, token).ConfigureAwait(false);
            await _Database.VaultSecrets.MarkRevealedAsync(secret.Id, reveal.CreatedUtc, token).ConfigureAwait(false);
            _Logging.Info(_Header + "secret " + secret.Id + " was revealed at the computer of Harbor " + harbor.Id + " (" + reveal.Id + ")");
            OnRevealed?.Invoke(reveal);
        }

        private static HarborHeldSecretList ListOf(List<Secret> secrets)
        {
            return new HarborHeldSecretList
            {
                Secrets = secrets.Where(s => s.Location == Secret.LocationHarbor).Select(s => new HarborHeldSecretInfo { SecretId = s.Id, Name = s.Name, Kind = s.Kind, Description = s.Description }).ToList()
            };
        }

        #endregion
    }
}
