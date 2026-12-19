namespace Armada.Core.Services.Secrets
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Keeps the secrets of the settings in the default tenant's vault (AG-8.3). A value found in the settings file is written
    /// to the vault, read back and compared, and only then replaced in the file by the secret's name. Interrupted at any point,
    /// the value is in the file, in the vault or in both, and the next start finishes. No value is ever logged. Thread safe.
    /// </summary>
    public sealed class SettingsSecretService
    {
        #region Public-Members

        /// <summary>
        /// Called with the settings key (for example <c>remoteControl.password</c>) after its value changed in the vault. Null calls nothing.
        /// </summary>
        public Func<string, Task>? OnValueChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[SettingsSecretService] ";
        private readonly ArmadaSettings _Settings;
        private readonly ISecretStore _Store;
        private readonly ISecretProvider _Provider;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);
        private readonly AsyncLocal<bool> _Writing = new AsyncLocal<bool>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="store">The vault.</param>
        /// <param name="provider">Resolves a secret whose value is not in the vault.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SettingsSecretService(ArmadaSettings settings, ISecretStore store, ISecretProvider provider, LoggingModule logging)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Store = store ?? throw new ArgumentNullException(nameof(store));
            _Provider = provider ?? throw new ArgumentNullException(nameof(provider));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// At start: move every value the settings file holds in the clear into the vault, save the file once without them, and
        /// read the rest from the vault. A value that cannot be moved stays where it is and keeps working.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many values left the settings file.</returns>
        public async Task<int> StartAsync(CancellationToken token = default)
        {
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                _Writing.Value = true;
                int moved = 0;
                bool save = false;
                foreach (SettingsSecretSlot slot in SettingsSecretSlot.All)
                {
                    bool clear = slot.ReadValue(_Settings) != null;
                    string? before = slot.ReadReference(_Settings);
                    try
                    {
                        await SyncAsync(slot, token).ConfigureAwait(false);
                        if (clear) moved++;
                    }
                    catch (Exception ex) when (IsExpected(ex))
                    {
                        _Logging.Warn(_Header + slot.Path + (clear ? " stays in the settings file: " : " is not available: ") + ex.Message);
                    }

                    save |= clear || !String.Equals(before, slot.ReadReference(_Settings), StringComparison.Ordinal);
                }

                if (!save || !await SaveAsync().ConfigureAwait(false)) return 0;
                if (moved > 0) _Logging.Info(_Header + moved + " secret(s) moved from the settings file into the vault");
                return moved;
            }
            finally
            {
                _Writing.Value = false;
                _Lock.Release();
            }
        }

        /// <summary>
        /// After the settings changed in memory and before they are saved: write a new value to the vault, take a removed one out
        /// of it, and read a secret the settings name for the first time.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentException">The settings name a secret the vault does not have.</exception>
        /// <exception cref="MasterKeyUnavailableException">The vault cannot be written.</exception>
        public async Task StoreChangedAsync(CancellationToken token = default)
        {
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                _Writing.Value = true;
                foreach (SettingsSecretSlot slot in SettingsSecretSlot.All) await SyncAsync(slot, token).ConfigureAwait(false);
            }
            finally
            {
                _Writing.Value = false;
                _Lock.Release();
            }
        }

        /// <summary>
        /// After a secret changed in the vault: take its new value, name or absence into the settings.
        /// </summary>
        /// <param name="secret">The secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        public async Task OnSecretChangedAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (_Writing.Value || secret.TenantId != Constants.DefaultTenantId) return;
            foreach (SettingsSecretSlot slot in SettingsSecretSlot.All)
            {
                SettingsSecretCopy? copy = slot.ReadCopy(_Settings);
                string? reference = slot.ReadReference(_Settings);
                bool used = copy != null ? copy.SecretId == secret.Id : reference != null ? reference == secret.Name || reference == secret.Id : secret.Name == slot.SecretName;
                if (!used) continue;
                await _Lock.WaitAsync(token).ConfigureAwait(false);
                try
                {
                    string? value = secret.HasValue ? await ResolveAsync(secret, token).ConfigureAwait(false) : null;
                    slot.WriteReference(_Settings, value == null ? null : reference == secret.Id ? secret.Id : secret.Name);
                    slot.WriteValue(_Settings, value);
                    slot.WriteCopy(_Settings, value == null ? null : new SettingsSecretCopy { SecretId = secret.Id, Reference = slot.ReadReference(_Settings)!, Value = value });
                    if (!String.Equals(reference, slot.ReadReference(_Settings), StringComparison.Ordinal)) await SaveAsync().ConfigureAwait(false);
                }
                catch (Exception ex) when (IsExpected(ex))
                {
                    _Logging.Warn(_Header + slot.Path + " was not refreshed: " + ex.Message);
                    continue;
                }
                finally
                {
                    _Lock.Release();
                }

                _Logging.Info(_Header + slot.Path + " follows secret " + secret.Name);
                if (OnValueChanged != null) await OnValueChanged(slot.Path).ConfigureAwait(false);
            }
        }

        #endregion

        #region Private-Methods

        private async Task SyncAsync(SettingsSecretSlot slot, CancellationToken token)
        {
            string? value = slot.ReadValue(_Settings);
            string? reference = slot.ReadReference(_Settings);
            SettingsSecretCopy? copy = slot.ReadCopy(_Settings);
            if (value != null && !String.Equals(value, copy?.Value, StringComparison.Ordinal))
            {
                await WriteAsync(slot, value, reference, token).ConfigureAwait(false);
                return;
            }

            if (value == null && copy != null)
            {
                // Taken away. The secret Armada made for it goes too; one a person made for something else stays.
                slot.WriteReference(_Settings, null);
                slot.WriteCopy(_Settings, null);
                Secret? own = await _Store.ReadAsync(Constants.DefaultTenantId, copy.SecretId, token).ConfigureAwait(false);
                if (own != null && own.Name == slot.SecretName) await _Store.DeleteAsync(own.TenantId, own.Id, token).ConfigureAwait(false);
                return;
            }

            if (copy != null && String.Equals(copy.Reference, reference, StringComparison.Ordinal)) return;
            Secret? secret = await _Store.ReadAsync(Constants.DefaultTenantId, reference ?? slot.SecretName, token).ConfigureAwait(false);
            if (secret == null)
            {
                if (reference == null) return;
                throw new ArgumentException(slot.ReferencePath + " names the secret " + reference + ", which is not in the vault of the default tenant.");
            }

            string resolved = await ResolveAsync(secret, token).ConfigureAwait(false);
            slot.WriteReference(_Settings, reference ?? secret.Name);
            slot.WriteValue(_Settings, resolved);
            slot.WriteCopy(_Settings, new SettingsSecretCopy { SecretId = secret.Id, Reference = reference ?? secret.Name, Value = resolved });
        }

        private async Task WriteAsync(SettingsSecretSlot slot, string value, string? reference, CancellationToken token)
        {
            Secret? secret = reference == null ? null : await _Store.ReadAsync(Constants.DefaultTenantId, reference, token).ConfigureAwait(false);
            if (secret == null || secret.Location != Secret.LocationAdmiral) secret = await _Store.ReadAsync(Constants.DefaultTenantId, slot.SecretName, token).ConfigureAwait(false);
            if (secret != null && secret.Location != Secret.LocationAdmiral)
                throw new ArgumentException("the secret " + secret.Name + " is not stored in the Admiral. Delete it, or name another with " + slot.ReferencePath + ".");
            if (secret == null)
                secret = await _Store.CreateAsync(Constants.DefaultTenantId, slot.SecretName, SecretKindEnum.Token, value, slot.Description, null, token).ConfigureAwait(false);
            else if (!String.Equals(await _Store.ReadValueAsync(secret, token).ConfigureAwait(false), value, StringComparison.Ordinal))
            {
                await _Store.UpdateAsync(secret, null, null, value, null, token).ConfigureAwait(false);
                _Logging.Info(_Header + slot.Path + " in the settings replaced the value of secret " + secret.Name);
            }

            // Read back from the database before the settings file lets go of the value.
            Secret? stored = await _Store.ReadAsync(secret.TenantId, secret.Id, token).ConfigureAwait(false);
            if (stored == null || !String.Equals(await _Store.ReadValueAsync(stored, token).ConfigureAwait(false), value, StringComparison.Ordinal))
                throw new InvalidOperationException("the vault did not return the value it was given");
            string name = reference == stored.Id ? stored.Id : stored.Name;
            slot.WriteReference(_Settings, name);
            slot.WriteCopy(_Settings, new SettingsSecretCopy { SecretId = stored.Id, Reference = name, Value = value });
        }

        private async Task<string> ResolveAsync(Secret secret, CancellationToken token)
        {
            if (secret.Location == Secret.LocationAdmiral)
                return await _Store.ReadValueAsync(secret, token).ConfigureAwait(false) ?? throw new InvalidOperationException("secret " + secret.Name + " cannot be opened with this master key. Write its value again.");
            if (secret.Location == Secret.LocationLease) throw new InvalidOperationException("secret " + secret.Name + " is minted for each run, so a setting cannot use it.");
            SecretResolution resolution = await _Provider.ResolveAsync(secret.ToReference(), new SecretResolutionContext { TenantId = secret.TenantId }, token).ConfigureAwait(false);
            return resolution.Value ?? throw new InvalidOperationException(resolution.Message ?? "secret " + secret.Name + " has no value here.");
        }

        private async Task<bool> SaveAsync()
        {
            if (String.IsNullOrEmpty(_Settings.SettingsFilePath)) return true;
            try
            {
                await _Settings.SaveAsync().ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                string held = String.Join(", ", SettingsSecretSlot.All.Where(slot => slot.ReadCopy(_Settings) != null).Select(slot => slot.Path));
                _Logging.Warn(_Header + "the settings file " + _Settings.EffectiveSettingsFilePath + " cannot be written, so it may still hold secrets in the clear. The vault has " + held
                    + ". Take them out of the file or its template and name them with the keys that end in Secret. " + ex.Message);
                return false;
            }
        }

        private static bool IsExpected(Exception ex)
        {
            return ex is MasterKeyUnavailableException || ex is ArgumentException || ex is InvalidOperationException || ex is DuplicateEntityException || ex is System.Data.Common.DbException;
        }

        #endregion
    }
}
