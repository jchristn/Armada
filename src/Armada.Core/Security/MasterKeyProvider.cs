namespace Armada.Core.Security
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// Keeps the master key in the operating system's credential store, or in a file only this account can read. A marker
    /// file beside the key file records the key's fingerprint and where it was put, so that a credential store that is
    /// locked or was emptied is reported and never answered with a new key, which would make every stored copy unreadable.
    /// Thread safe.
    /// </summary>
    public sealed class MasterKeyProvider : IMasterKeyProvider
    {
        #region Public-Members

        /// <summary>
        /// Service name of the entry in the operating system's credential store.
        /// </summary>
        public const string StoreService = "armada-admiral";

        /// <summary>
        /// Service name a Harbor's key has in the credential store.
        /// </summary>
        public const string HarborStoreService = "armada-harbor";

        /// <summary>
        /// Length of the key in bytes.
        /// </summary>
        public const int KeyBytes = 32;

        private const string _NextSuffix = ".next";
        private const string _MarkerSuffix = ".id";

        /// <inheritdoc />
        public string Location
        {
            get { return _Location; }
        }

        #endregion

        #region Private-Members

        private readonly ICredentialStore? _Store;
        private readonly string _Account;
        private readonly string _FilePath;
        private readonly string _MarkerPath;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);
        private volatile byte[]? _Key = null;
        private volatile byte[]? _Next = null;
        private bool _InFile = false;
        private string _Location;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="store">Credential store to keep the key in, or null to use the file only.</param>
        /// <param name="account">Entry name in the store; one for each installation.</param>
        /// <param name="filePath">Key file, also used when the store refuses the key.</param>
        /// <param name="markerPath">File with the key's fingerprint. Null puts it beside the key file.</param>
        /// <exception cref="ArgumentNullException">A name or path is missing.</exception>
        public MasterKeyProvider(ICredentialStore? store, string account, string filePath, string? markerPath = null)
        {
            if (String.IsNullOrWhiteSpace(account)) throw new ArgumentNullException(nameof(account));
            if (String.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));
            _Store = store;
            _Account = account;
            _FilePath = Path.GetFullPath(filePath);
            _MarkerPath = markerPath != null ? Path.GetFullPath(markerPath) : _FilePath + _MarkerSuffix;
            _Location = store != null ? "the operating system's credential store" : _FilePath;
        }

        /// <summary>
        /// The provider an Admiral's settings ask for. The credential store is the default only for the per-user
        /// installation in <c>~/.armada</c>.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The provider. Nothing is read or written until the key is asked for.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public static MasterKeyProvider ForSettings(ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            string dataDirectory = Path.GetFullPath(settings.DataDirectory);
            string file = settings.Vault.MasterKeyFile ?? Path.Combine(dataDirectory, "master.key");
            ICredentialStore? store = ResolveSource(settings) == MasterKeySourceEnum.CredentialStore ? PlatformStore(StoreService) : null;
            // A key mounted from outside is often in a read-only directory, so the Admiral's own file is in its data directory.
            string marker = File.Exists(file + _MarkerSuffix) ? file + _MarkerSuffix : Path.Combine(dataDirectory, "master.key" + _MarkerSuffix);
            return new MasterKeyProvider(store, "master-key:" + dataDirectory, file, marker);
        }

        /// <summary>
        /// The key of the secrets a Harbor holds (AG-8.33). It is another key than the Admiral's, also on the same computer.
        /// </summary>
        /// <param name="directory">The directory of the Harbor's secrets.</param>
        /// <param name="useCredentialStore">Whether this computer's credential store keeps it, when there is one.</param>
        /// <returns>The provider.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="directory"/> is null or empty.</exception>
        public static MasterKeyProvider ForHarbor(string directory, bool useCredentialStore)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            string full = Path.GetFullPath(directory);
            return new MasterKeyProvider(useCredentialStore ? PlatformStore(HarborStoreService) : null, "held-secrets:" + full, Path.Combine(full, "held.key"));
        }

        /// <summary>
        /// Where an Admiral with these settings keeps its key.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The source.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public static MasterKeySourceEnum ResolveSource(ArmadaSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Vault.MasterKeySource != null) return settings.Vault.MasterKeySource.Value;
            if (!String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Constants.DataDirectoryEnvVar))) return MasterKeySourceEnum.File;
            string perUser = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".armada");
            return String.Equals(Path.GetFullPath(settings.DataDirectory), Path.GetFullPath(perUser), StringComparison.Ordinal)
                ? MasterKeySourceEnum.CredentialStore
                : MasterKeySourceEnum.File;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<byte[]> GetKeyAsync(CancellationToken token = default)
        {
            await LoadAsync(token).ConfigureAwait(false);
            return _Next ?? _Key!;
        }

        /// <inheritdoc />
        public async Task<byte[]?> FindKeyAsync(string fingerprint, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(fingerprint)) throw new ArgumentNullException(nameof(fingerprint));
            await LoadAsync(token).ConfigureAwait(false);
            byte[]? next = _Next;
            if (next != null && String.Equals(Fingerprint(next), fingerprint, StringComparison.Ordinal)) return next;
            byte[] key = _Key!;
            return String.Equals(Fingerprint(key), fingerprint, StringComparison.Ordinal) ? key : null;
        }

        /// <inheritdoc />
        public async Task<bool> IsChangingAsync(CancellationToken token = default)
        {
            await LoadAsync(token).ConfigureAwait(false);
            return _Next != null;
        }

        /// <inheritdoc />
        public async Task BeginChangeAsync(CancellationToken token = default)
        {
            await LoadAsync(token).ConfigureAwait(false);
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_Next != null) return;
                if (_InFile) RequireWritable(_FilePath);
                byte[] next = RandomNumberGenerator.GetBytes(KeyBytes);
                await WriteKeyAsync(_FilePath + _NextSuffix, _Account + _NextSuffix, next, token).ConfigureAwait(false);
                // The marker names both keys before anything is written with the new one, so a lost key is always noticed.
                WriteMarker(Fingerprint(_Key!) + "\n" + Fingerprint(next));
                _Next = next;
            }
            finally
            {
                _Lock.Release();
            }
        }

        /// <inheritdoc />
        public async Task FinishChangeAsync(CancellationToken token = default)
        {
            await LoadAsync(token).ConfigureAwait(false);
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_Next == null) return;
                await WriteKeyAsync(_FilePath, _Account, _Next, token).ConfigureAwait(false);
                WriteMarker(Fingerprint(_Next));
                _Key = _Next;
                _Next = null;
                await RemoveNextAsync(token).ConfigureAwait(false);
            }
            finally
            {
                _Lock.Release();
            }
        }

        /// <summary>
        /// Fingerprint of a key: says whether two keys are the same and nothing about the key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>16 hexadecimal digits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
        public static string Fingerprint(byte[] key)
        {
            if (key == null) throw new ArgumentNullException(nameof(key));
            byte[] derived = HKDF.DeriveKey(HashAlgorithmName.SHA256, key, 8, null, System.Text.Encoding.ASCII.GetBytes("armada/master-key-fingerprint"));
            return Convert.ToHexString(derived).ToLowerInvariant();
        }

        #endregion

        #region Private-Methods

        private async Task LoadAsync(CancellationToken token)
        {
            if (_Key != null) return;
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_Key != null) return;
                byte[] key = await ReadAsync(token).ConfigureAwait(false) ?? await CreateAsync(token).ConfigureAwait(false);
                _Next = await ReadNextAsync(key, token).ConfigureAwait(false);
                _Key = key;
            }
            finally
            {
                _Lock.Release();
            }
        }

        private async Task<byte[]?> ReadNextAsync(byte[] key, CancellationToken token)
        {
            string[] marked = (ReadText(_MarkerPath) ?? String.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            string? value = _InFile ? ReadText(_FilePath + _NextSuffix) : await _Store!.GetAsync(_Account + _NextSuffix, token).ConfigureAwait(false);
            string current = Fingerprint(key);
            if (String.IsNullOrWhiteSpace(value))
            {
                if (marked.Length > 1 && !String.Equals(marked[^1], current, StringComparison.Ordinal))
                    throw new MasterKeyUnavailableException("The Admiral was changing its master key when it stopped, and the new key is missing from " + _Location + ". Values may already be encrypted under it, so restore it (see " + _MarkerPath + ").");
                if (marked.Length > 1) WriteMarker(current);
                return null;
            }

            byte[] next = Parse(value);
            string found = Fingerprint(next);
            if (marked.Length > 1 && String.Equals(marked[^1], found, StringComparison.Ordinal) && !String.Equals(found, current, StringComparison.Ordinal)) return next;

            // The change was finished but for this copy, or it stopped before anything was written with the new key.
            WriteMarker(current);
            await RemoveNextAsync(token).ConfigureAwait(false);
            return null;
        }

        private async Task WriteKeyAsync(string path, string account, byte[] key, CancellationToken token)
        {
            string value = Convert.ToBase64String(key);
            if (_InFile)
            {
                try
                {
                    string temp = path + ".tmp-" + Guid.NewGuid().ToString("N");
                    WriteOwnerOnly(temp, value, false);
                    File.Move(temp, path, true);
                    return;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    throw new MasterKeyUnavailableException("The Admiral cannot write its master key to " + path + ": " + ex.Message, ex);
                }
            }

            bool stored = await _Store!.SetAsync(account, value, token).ConfigureAwait(false) && String.Equals(await _Store.GetAsync(account, token).ConfigureAwait(false), value, StringComparison.Ordinal);
            if (!stored) throw new MasterKeyUnavailableException("The Admiral cannot write its master key to " + _Location + ". Unlock the credential store and try again.");
        }

        private async Task RemoveNextAsync(CancellationToken token)
        {
            if (!_InFile)
            {
                await _Store!.DeleteAsync(_Account + _NextSuffix, token).ConfigureAwait(false);
                return;
            }

            try
            {
                File.Delete(_FilePath + _NextSuffix);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Read at the next start, found to be no longer needed, and deleted then.
            }
        }

        private void WriteMarker(string fingerprints)
        {
            try
            {
                string temp = _MarkerPath + ".tmp-" + Guid.NewGuid().ToString("N");
                WriteOwnerOnly(temp, fingerprints, false);
                File.Move(temp, _MarkerPath, true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new MasterKeyUnavailableException("The Admiral cannot write " + _MarkerPath + ": " + ex.Message, ex);
            }
        }

        private static void RequireWritable(string path)
        {
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    stream.ReadByte();
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new MasterKeyUnavailableException("The master key in " + path + " cannot be changed here, because the file is read-only to the Admiral. Whoever mounts the key changes it.", ex);
            }
        }

        private async Task<byte[]?> ReadAsync(CancellationToken token)
        {
            string? expected = ReadText(_MarkerPath)?.Trim();

            // A key file always wins: it is there because the store refused the key, or because the operator put it there.
            string? value = ReadText(_FilePath);
            if (value != null)
            {
                RestrictToOwner(_FilePath);
                _Location = _FilePath;
                _InFile = true;
            }
            else if (_Store != null)
            {
                value = await _Store.GetAsync(_Account, token).ConfigureAwait(false);
            }

            if (String.IsNullOrWhiteSpace(value))
            {
                if (String.IsNullOrEmpty(expected)) return null;
                throw new MasterKeyUnavailableException("The Admiral's master key is missing from " + _Location + ". It was created before (see " + _MarkerPath
                    + "), so a new one is not made: it could not read the tokens stored under the old one. Unlock the credential store or restore the key."
                    + " If the key is lost for good, delete that file and start the Admiral again; stored tokens keep working, and none of them can be revealed.");
            }

            byte[] key = Parse(value!);
            string found = Fingerprint(key);
            if (String.IsNullOrEmpty(expected)) WriteOwnerOnly(_MarkerPath, found, true);
            else if (!expected.Split('\n', StringSplitOptions.TrimEntries).Contains(found, StringComparer.Ordinal))
                throw new MasterKeyUnavailableException("The master key in " + _Location + " is not the one this installation was created with (see " + _MarkerPath + "). Restore the right key.");
            return key;
        }

        private async Task<byte[]> CreateAsync(CancellationToken token)
        {
            byte[] key = RandomNumberGenerator.GetBytes(KeyBytes);
            string value = Convert.ToBase64String(key);
            bool stored = false;
            if (_Store != null)
            {
                stored = await _Store.SetAsync(_Account, value, token).ConfigureAwait(false)
                    && String.Equals(await _Store.GetAsync(_Account, token).ConfigureAwait(false), value, StringComparison.Ordinal);
            }

            if (!stored)
            {
                try
                {
                    WriteOwnerOnly(_FilePath, value, false);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Another process of this installation may have created the key in the same moment.
                    string? other = ReadText(_FilePath);
                    if (String.IsNullOrWhiteSpace(other)) throw new MasterKeyUnavailableException("The Admiral cannot write its master key to " + _FilePath + ": " + ex.Message, ex);
                    key = Parse(other);
                }

                _Location = _FilePath;
                _InFile = true;
            }

            WriteOwnerOnly(_MarkerPath, Fingerprint(key), true);
            return key;
        }

        private byte[] Parse(string value)
        {
            byte[] key;
            try
            {
                key = Convert.FromBase64String(value.Trim());
            }
            catch (FormatException)
            {
                key = Array.Empty<byte>();
            }

            if (key.Length != KeyBytes) throw new MasterKeyUnavailableException("The master key in " + _Location + " is not a base64 value of " + KeyBytes + " bytes.");
            return key;
        }

        private static string? ReadText(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new MasterKeyUnavailableException("The Admiral cannot read " + path + ": " + ex.Message, ex);
            }
        }

        private static void WriteOwnerOnly(string path, string value, bool replace)
        {
            string? directory = Path.GetDirectoryName(path);
            if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            FileStreamOptions options = new FileStreamOptions { Mode = replace ? FileMode.Create : FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (FileStream stream = new FileStream(path, options))
            using (StreamWriter writer = new StreamWriter(stream))
            {
                writer.Write(value);
            }
        }

        private static void RestrictToOwner(string path)
        {
            if (OperatingSystem.IsWindows()) return;
            const UnixFileMode others = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite;
            try
            {
                UnixFileMode mode = File.GetUnixFileMode(path);
                if ((mode & others) != 0) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // A key mounted read-only into a container keeps the mode its mount gave it.
            }
        }

        private static ICredentialStore? PlatformStore(string service)
        {
            MacKeychainCredentialStore mac = new MacKeychainCredentialStore { Service = service };
            if (mac.IsAvailable) return mac;
            WindowsCredentialStore windows = new WindowsCredentialStore { Prefix = service + ":" };
            if (windows.IsAvailable) return windows;
            SecretToolCredentialStore secretTool = new SecretToolCredentialStore { Service = service };
            return secretTool.IsAvailable ? secretTool : null;
        }

        #endregion
    }
}
