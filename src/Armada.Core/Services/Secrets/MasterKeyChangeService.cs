namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using SyslogLogging;

    /// <summary>
    /// Changes the master key (AG-8.1): a new key is stored beside the old one, every stored value is encrypted again under it,
    /// and only then does the old key go. The Admiral keeps working meanwhile. Interrupted, both keys stay and the next start
    /// finishes. Thread safe.
    /// </summary>
    public sealed class MasterKeyChangeService
    {
        #region Private-Members

        private const string _Header = "[MasterKeyChangeService] ";
        private const int _PageSize = 200;
        private const int _MaxPasses = 20;
        private readonly DatabaseDriver _Database;
        private readonly IMasterKeyProvider _Keys;
        private readonly SecretProtector _Protector;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="keys">The installation's keys: the instance every other service encrypts with.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public MasterKeyChangeService(DatabaseDriver database, IMasterKeyProvider keys, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Protector = new SecretProtector(_Keys);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Change the key, or finish a change that was interrupted.
        /// </summary>
        /// <param name="token">Cancellation token. A cancelled change is finished by the next call or the next start.</param>
        /// <returns>What was encrypted again.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read or written. Every value stays readable.</exception>
        /// <exception cref="InvalidOperationException">Values were written faster than they were converted. Both keys are kept; try again.</exception>
        public async Task<MasterKeyChange> ChangeAsync(CancellationToken token = default)
        {
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await _Keys.BeginChangeAsync(token).ConfigureAwait(false);
                return await ConvertAsync(token).ConfigureAwait(false);
            }
            finally
            {
                _Lock.Release();
            }
        }

        /// <summary>
        /// At start: finish a change that was interrupted.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was encrypted again, or null when no change was open.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read or written.</exception>
        public async Task<MasterKeyChange?> ResumeAsync(CancellationToken token = default)
        {
            return await _Keys.IsChangingAsync(token).ConfigureAwait(false) ? await ChangeAsync(token).ConfigureAwait(false) : null;
        }

        #endregion

        #region Private-Methods

        private async Task<MasterKeyChange> ConvertAsync(CancellationToken token)
        {
            string current = MasterKeyProvider.Fingerprint(await _Keys.GetKeyAsync(token).ConfigureAwait(false));
            MasterKeyChange change = new MasterKeyChange();
            for (int pass = 0; pass < _MaxPasses; pass++)
            {
                change.Unreadable = 0;
                int converted = await ConvertSecretsAsync(current, change, token).ConfigureAwait(false) + await ConvertTokensAsync(current, change, token).ConfigureAwait(false);
                if (converted > 0) continue;

                // A whole pass found nothing under the old key, and everything written since the change began is under the new one.
                await _Keys.FinishChangeAsync(token).ConfigureAwait(false);
                change.Location = _Keys.Location;
                _Logging.Info(_Header + "the master key changed: " + change.Secrets + " secret(s) and " + change.Tokens + " token(s) encrypted again, " + change.Unreadable + " unreadable before and after");
                return change;
            }

            throw new InvalidOperationException("The master key change did not finish, because values kept changing. Both keys are kept. Run it again.");
        }

        private async Task<int> ConvertSecretsAsync(string current, MasterKeyChange change, CancellationToken token)
        {
            int seen = 0;
            string? after = null;
            while (true)
            {
                List<Secret> page = await _Database.VaultSecrets.EnumerateAfterAsync(after, _PageSize, token).ConfigureAwait(false);
                foreach (Secret secret in page)
                {
                    if (secret.EncryptedValue == null || IsUnder(secret.EncryptedValue, current)) continue;
                    string? value = await _Protector.RevealAsync(SecretStore.Purpose, secret.Id, secret.EncryptedValue, token).ConfigureAwait(false);
                    if (value == null)
                    {
                        change.Unreadable++;
                        continue;
                    }

                    seen++;
                    if (await _Database.VaultSecrets.ReplaceEncryptedAsync(secret.Id, secret.EncryptedValue, await _Protector.ProtectAsync(SecretStore.Purpose, secret.Id, value, token).ConfigureAwait(false), token).ConfigureAwait(false)) change.Secrets++;
                }

                if (page.Count < _PageSize) return seen;
                after = page[^1].Id;
            }
        }

        private async Task<int> ConvertTokensAsync(string current, MasterKeyChange change, CancellationToken token)
        {
            int seen = 0;
            string? after = null;
            while (true)
            {
                List<Credential> page = await _Database.Credentials.EnumerateAfterAsync(after, _PageSize, token).ConfigureAwait(false);
                foreach (Credential credential in page)
                {
                    if (credential.EncryptedToken == null || IsUnder(credential.EncryptedToken, current)) continue;
                    string? value = await _Protector.RevealAsync(CredentialHashStep.Purpose, credential.Id, credential.EncryptedToken, token).ConfigureAwait(false);
                    if (value == null)
                    {
                        change.Unreadable++;
                        continue;
                    }

                    seen++;
                    if (await _Database.Credentials.ReplaceEncryptedTokenAsync(credential.Id, credential.EncryptedToken, await _Protector.ProtectAsync(CredentialHashStep.Purpose, credential.Id, value, token).ConfigureAwait(false), token).ConfigureAwait(false)) change.Tokens++;
                }

                if (page.Count < _PageSize) return seen;
                after = page[^1].Id;
            }
        }

        private static bool IsUnder(string stored, string fingerprint)
        {
            string[] parts = stored.Split('.');
            return parts.Length == 3 && String.Equals(parts[1], fingerprint, StringComparison.Ordinal);
        }

        #endregion
    }
}
