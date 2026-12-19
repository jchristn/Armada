namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// The secrets that live only on a Harbor's computer (AG-8.1, AG-8.33). Values are encrypted under a key in that computer's
    /// credential store, or in an owner-only file where it has none, and never leave the computer. The Harbor app and
    /// <c>armada-harbor --set-secret</c> share the file, so every change is made under a lock file. Thread safe.
    /// </summary>
    public sealed class HostSecretStore
    {
        #region Public-Members

        /// <summary>
        /// Purpose of the encrypted values.
        /// </summary>
        public const string Purpose = "held-secret";

        /// <summary>
        /// Most reveals kept while the Admiral cannot be reached. Further reveals are refused until it can.
        /// </summary>
        public const int MaxPendingReveals = 1000;

        /// <summary>
        /// The file.
        /// </summary>
        public string Path { get; }

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly ISecretProtector _Protector;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="directory">The directory the file is in.</param>
        /// <param name="protector">Encrypts the values.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public HostSecretStore(string directory, ISecretProtector protector)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            _Protector = protector ?? throw new ArgumentNullException(nameof(protector));
            Path = System.IO.Path.Combine(System.IO.Path.GetFullPath(directory), "held.json");
        }

        /// <summary>
        /// The store of the Harbor whose settings are in a directory.
        /// </summary>
        /// <param name="harborDirectory">The Harbor's own directory.</param>
        /// <param name="useCredentialStore">Whether the key goes to this computer's credential store. False keeps it in an
        /// owner-only file, for a Harbor with a directory of its own.</param>
        /// <returns>The store.</returns>
        /// <exception cref="ArgumentNullException">The directory is missing.</exception>
        public static HostSecretStore ForHarbor(string harborDirectory, bool useCredentialStore)
        {
            if (String.IsNullOrWhiteSpace(harborDirectory)) throw new ArgumentNullException(nameof(harborDirectory));
            string directory = System.IO.Path.Combine(System.IO.Path.GetFullPath(harborDirectory), "secrets");
            return new HostSecretStore(directory, new SecretProtector(MasterKeyProvider.ForHarbor(directory, useCredentialStore)));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The secrets, by name.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The records, with ciphertext values.</returns>
        /// <exception cref="IOException">The file cannot be read.</exception>
        public async Task<List<HostSecretRecord>> ListAsync(CancellationToken token = default)
        {
            return (await LoadAsync(token).ConfigureAwait(false)).Secrets.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// What to tell the Admiral.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report, without values.</returns>
        /// <exception cref="IOException">The file cannot be read.</exception>
        public async Task<HarborHeldSecretReport> ReportAsync(CancellationToken token = default)
        {
            HostSecretFile file = await LoadAsync(token).ConfigureAwait(false);
            return new HarborHeldSecretReport
            {
                Secrets = file.Secrets.Where(s => s.Protected != null).Select(s => new HarborHeldSecretState { SecretId = s.SecretId, ValueSetUtc = s.ValueSetUtc ?? DateTime.UnixEpoch, ExpiresUtc = s.ExpiresUtc }).ToList(),
                Reveals = file.Reveals
            };
        }

        /// <summary>
        /// Take the Admiral's list: names follow it, deleted secrets lose their value here, and one that is only absent keeps its
        /// value and is not handed out.
        /// </summary>
        /// <param name="list">The list.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The list is missing.</exception>
        /// <exception cref="IOException">The file cannot be read or written.</exception>
        public Task ApplyAsync(HarborHeldSecretList list, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(list);
            return ChangeAsync(file =>
            {
                file.Secrets.RemoveAll(s => list.DeletedIds.Contains(s.SecretId));
                file.Reveals.RemoveAll(r => list.RecordedRevealIds.Contains(r.RevealId));
                foreach (HostSecretRecord record in file.Secrets) record.Listed = false;
                foreach (HarborHeldSecretInfo info in list.Secrets)
                {
                    HostSecretRecord? record = file.Secrets.Find(s => s.SecretId == info.SecretId);
                    if (record == null)
                    {
                        record = new HostSecretRecord { SecretId = info.SecretId };
                        file.Secrets.Add(record);
                    }

                    record.Name = info.Name;
                    record.Kind = info.Kind;
                    record.Description = info.Description;
                    record.Listed = true;
                }

                file.Secrets.RemoveAll(s => !s.Listed && s.Protected == null);
                return true;
            }, token);
        }

        /// <summary>
        /// Add one secret that was just created at the Admiral from this computer, before the Admiral's list arrives.
        /// </summary>
        /// <param name="info">The secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        /// <exception cref="IOException">The file cannot be read or written.</exception>
        public Task AddAsync(HarborHeldSecretInfo info, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(info);
            return ChangeAsync(file =>
            {
                if (file.Secrets.Exists(s => s.SecretId == info.SecretId)) return false;
                file.Secrets.Add(new HostSecretRecord { SecretId = info.SecretId, Name = info.Name, Kind = info.Kind, Description = info.Description });
                return true;
            }, token);
        }

        /// <summary>
        /// Enter or replace a value.
        /// </summary>
        /// <param name="idOrName">Identifier or name.</param>
        /// <param name="value">Value.</param>
        /// <param name="expiresUtc">When it expires, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when this Harbor knows no such secret.</returns>
        /// <exception cref="ArgumentException">The value is too short or too long.</exception>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read or written.</exception>
        /// <exception cref="IOException">The file cannot be read or written.</exception>
        public async Task<bool> SetAsync(string idOrName, string value, DateTime? expiresUtc, CancellationToken token = default)
        {
            SecretRules.CheckWrittenValue(value);
            HostSecretRecord? known = await FindAsync(idOrName, token).ConfigureAwait(false);
            if (known == null || !known.Listed) return false;
            string sealedValue = await _Protector.ProtectAsync(Purpose, known.SecretId, value, token).ConfigureAwait(false);
            return await ChangeAsync(file =>
            {
                HostSecretRecord? record = file.Secrets.Find(s => s.SecretId == known.SecretId);
                if (record == null) return false;
                // The Admiral records a value when its time is later than the one it knows, also after this computer's clock moved back.
                DateTime now = DateTime.UtcNow;
                record.ValueSetUtc = record.ValueSetUtc != null && record.ValueSetUtc.Value >= now ? record.ValueSetUtc.Value.AddSeconds(1) : now;
                record.Protected = sealedValue;
                record.ExpiresUtc = expiresUtc;
                record.LastUsedUtc = null;
                return true;
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a value from this computer. The Admiral keeps the name until it is deleted there.
        /// </summary>
        /// <param name="secretId">Identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when there was none.</returns>
        /// <exception cref="IOException">The file cannot be read or written.</exception>
        public Task<bool> RemoveAsync(string secretId, CancellationToken token = default)
        {
            return ChangeAsync(file =>
            {
                HostSecretRecord? record = file.Secrets.Find(s => s.SecretId == secretId);
                if (record?.Protected == null) return false;
                record.Protected = null;
                record.ValueSetUtc = null;
                record.ExpiresUtc = null;
                if (!record.Listed) file.Secrets.Remove(record);
                return true;
            }, token);
        }

        /// <summary>
        /// The value for a run, or null when there is none here that the Admiral lists.
        /// </summary>
        /// <param name="secretId">Identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value or null.</returns>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read.</exception>
        /// <exception cref="IOException">The file cannot be read.</exception>
        public async Task<string?> UseAsync(string secretId, CancellationToken token = default)
        {
            HostSecretRecord? record = await FindAsync(secretId, token).ConfigureAwait(false);
            if (record == null || !record.Listed) return null;
            string? value = await OpenAsync(record, token).ConfigureAwait(false);
            if (value == null) return null;
            await ChangeAsync(file =>
            {
                HostSecretRecord? used = file.Secrets.Find(s => s.SecretId == record.SecretId);
                if (used != null) used.LastUsedUtc = DateTime.UtcNow;
                return used != null;
            }, token).ConfigureAwait(false);
            return value;
        }

        /// <summary>
        /// The value for the person at this computer, who unlocked it. The reveal is written down for the Admiral before the value
        /// is returned.
        /// </summary>
        /// <param name="secretId">Identifier.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or null when there is none.</returns>
        /// <exception cref="ArgumentException">No reason was given.</exception>
        /// <exception cref="InvalidOperationException">Too many reveals wait for the Admiral.</exception>
        /// <exception cref="MasterKeyUnavailableException">The key cannot be read.</exception>
        /// <exception cref="IOException">The file cannot be read or written.</exception>
        public async Task<string?> RevealAsync(string secretId, string reason, CancellationToken token = default)
        {
            string trimmed = (reason ?? String.Empty).Trim();
            if (trimmed.Length == 0) throw new ArgumentException("Give a reason.", nameof(reason));
            HostSecretRecord? record = await FindAsync(secretId, token).ConfigureAwait(false);
            string? value = record == null ? null : await OpenAsync(record, token).ConfigureAwait(false);
            if (value == null) return null;
            bool written = await ChangeAsync(file =>
            {
                if (file.Reveals.Count >= MaxPendingReveals) return false;
                file.Reveals.Add(new HarborHeldSecretReveal
                {
                    RevealId = Constants.IdGenerator.GenerateKSortable(Constants.RevealIdPrefix, 24),
                    SecretId = record!.SecretId,
                    Reason = trimmed.Length > RevealRequest.MaxReasonLength ? trimmed.Substring(0, RevealRequest.MaxReasonLength) : trimmed,
                    RevealedUtc = DateTime.UtcNow
                });
                return true;
            }, token).ConfigureAwait(false);
            if (!written) throw new InvalidOperationException("Too many reveals wait to be reported. Connect this Harbor to the Admiral first.");
            return value;
        }

        /// <summary>
        /// Whether a listed secret has a value here.
        /// </summary>
        /// <param name="secretId">Identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has.</returns>
        /// <exception cref="IOException">The file cannot be read.</exception>
        public async Task<bool> HasAsync(string secretId, CancellationToken token = default)
        {
            HostSecretRecord? record = await FindAsync(secretId, token).ConfigureAwait(false);
            return record != null && record.Listed && record.Protected != null;
        }

        #endregion

        #region Private-Methods

        private async Task<string?> OpenAsync(HostSecretRecord record, CancellationToken token)
        {
            return record.Protected == null ? null : await _Protector.RevealAsync(Purpose, record.SecretId, record.Protected, token).ConfigureAwait(false);
        }

        private async Task<HostSecretRecord?> FindAsync(string idOrName, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) throw new ArgumentNullException(nameof(idOrName));
            string key = idOrName.Trim();
            HostSecretFile file = await LoadAsync(token).ConfigureAwait(false);
            return file.Secrets.Find(s => s.SecretId == key) ?? file.Secrets.Find(s => s.Listed && String.Equals(s.Name, key, StringComparison.OrdinalIgnoreCase));
        }

        private async Task<HostSecretFile> LoadAsync(CancellationToken token)
        {
            if (!File.Exists(Path)) return new HostSecretFile();
            string text = await File.ReadAllTextAsync(Path, token).ConfigureAwait(false);
            try
            {
                return JsonSerializer.Deserialize<HostSecretFile>(text, _Json) ?? throw new IOException("The file " + Path + " is empty.");
            }
            catch (JsonException ex)
            {
                // Never replaced by an empty file: the values in it exist nowhere else.
                throw new IOException("The file " + Path + " is damaged, and Armada leaves it as it is. Restore it from a backup.", ex);
            }
        }

        private async Task<bool> ChangeAsync(Func<HostSecretFile, bool> change, CancellationToken token)
        {
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                CreateDirectory();
                using (FileStream held = await LockFileAsync(token).ConfigureAwait(false))
                {
                    HostSecretFile file = await LoadAsync(token).ConfigureAwait(false);
                    string before = JsonSerializer.Serialize(file, _Json);
                    if (!change(file)) return false;
                    string after = JsonSerializer.Serialize(file, _Json);
                    if (after != before) Write(after);
                    return true;
                }
            }
            finally
            {
                _Lock.Release();
            }
        }

        private void Write(string text)
        {
            string temp = Path + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                FileStreamOptions options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
                if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
                using (FileStream stream = new FileStream(temp, options))
                {
                    stream.Write(System.Text.Encoding.UTF8.GetBytes(text));
                    stream.Flush(true);
                }

                File.Move(temp, Path, true);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        private void CreateDirectory()
        {
            string directory = System.IO.Path.GetDirectoryName(Path)!;
            if (Directory.Exists(directory)) return;
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(directory);
            else Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        private async Task<FileStream> LockFileAsync(CancellationToken token)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    return new FileStream(Path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException) when (attempt < 100)
                {
                    await Task.Delay(50, token).ConfigureAwait(false);
                }
            }
        }

        #endregion
    }
}
