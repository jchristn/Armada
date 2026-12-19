namespace Armada.Core.Security
{
    using System;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// AES-256-GCM under a key derived from the master key for each purpose, with the purpose and the record id as
    /// associated data. The stored form is <c>v1.{key fingerprint}.{base64 of nonce, tag and ciphertext}</c>. Thread safe.
    /// </summary>
    public sealed class SecretProtector : ISecretProtector
    {
        private const string _Version = "v1";
        private const int _NonceBytes = 12;
        private const int _TagBytes = 16;
        private readonly IMasterKeyProvider _Keys;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="keys">Master key provider.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="keys"/> is null.</exception>
        public SecretProtector(IMasterKeyProvider keys)
        {
            _Keys = keys ?? throw new ArgumentNullException(nameof(keys));
        }

        /// <summary>
        /// The keys values are encrypted with.
        /// </summary>
        public IMasterKeyProvider Keys
        {
            get { return _Keys; }
        }

        /// <inheritdoc />
        public async Task<string> ProtectAsync(string purpose, string recordId, string value, CancellationToken token = default)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            byte[] associated = Associated(purpose, recordId);
            byte[] master = await _Keys.GetKeyAsync(token).ConfigureAwait(false);
            byte[] plain = Encoding.UTF8.GetBytes(value);
            byte[] sealedBytes = new byte[_NonceBytes + _TagBytes + plain.Length];
            RandomNumberGenerator.Fill(sealedBytes.AsSpan(0, _NonceBytes));
            using (AesGcm aes = new AesGcm(Derive(master, purpose), _TagBytes))
            {
                aes.Encrypt(sealedBytes.AsSpan(0, _NonceBytes), plain, sealedBytes.AsSpan(_NonceBytes + _TagBytes), sealedBytes.AsSpan(_NonceBytes, _TagBytes), associated);
            }

            return _Version + "." + MasterKeyProvider.Fingerprint(master) + "." + Convert.ToBase64String(sealedBytes);
        }

        /// <inheritdoc />
        public async Task<string?> RevealAsync(string purpose, string recordId, string stored, CancellationToken token = default)
        {
            byte[] associated = Associated(purpose, recordId);
            string[] parts = (stored ?? String.Empty).Split('.');
            if (parts.Length != 3 || !String.Equals(parts[0], _Version, StringComparison.Ordinal)) return null;
            byte[]? master = await _Keys.FindKeyAsync(parts[1], token).ConfigureAwait(false);
            if (master == null) return null;
            byte[] sealedBytes = new byte[parts[2].Length];
            if (!Convert.TryFromBase64String(parts[2], sealedBytes, out int length) || length < _NonceBytes + _TagBytes) return null;
            byte[] plain = new byte[length - _NonceBytes - _TagBytes];
            try
            {
                using (AesGcm aes = new AesGcm(Derive(master, purpose), _TagBytes))
                {
                    aes.Decrypt(sealedBytes.AsSpan(0, _NonceBytes), sealedBytes.AsSpan(_NonceBytes + _TagBytes, plain.Length), sealedBytes.AsSpan(_NonceBytes, _TagBytes), plain, associated);
                }
            }
            catch (AuthenticationTagMismatchException)
            {
                return null;
            }

            return Encoding.UTF8.GetString(plain);
        }

        /// <inheritdoc />
        public async Task<byte[]> DeriveKeyAsync(string purpose, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(purpose)) throw new ArgumentNullException(nameof(purpose));
            return Derive(await _Keys.GetKeyAsync(token).ConfigureAwait(false), purpose);
        }

        private static byte[] Derive(byte[] master, string purpose)
        {
            return HKDF.DeriveKey(HashAlgorithmName.SHA256, master, 32, null, Encoding.UTF8.GetBytes("armada/" + purpose));
        }

        private static byte[] Associated(string purpose, string recordId)
        {
            if (String.IsNullOrEmpty(purpose)) throw new ArgumentNullException(nameof(purpose));
            if (String.IsNullOrEmpty(recordId)) throw new ArgumentNullException(nameof(recordId));
            return Encoding.UTF8.GetBytes(purpose + "\n" + recordId);
        }
    }
}
