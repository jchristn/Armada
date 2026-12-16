namespace Armada.Onboarding.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database;

    /// <summary>
    /// AES-256-GCM encryption of secrets kept at rest (a pending sign-up's password, Admiral session tokens).
    /// Thread-safe.
    /// </summary>
    public class SecretProtector
    {
        private readonly byte[] _Key;

        /// <summary>
        /// Instantiate with a 32-byte key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <exception cref="ArgumentException">The key is not 32 bytes.</exception>
        public SecretProtector(byte[] key)
        {
            if (key == null || key.Length != 32) throw new ArgumentException("The encryption key must be 32 bytes.", nameof(key));
            _Key = (byte[])key.Clone();
        }

        /// <summary>
        /// Build from the configured base64 key, or from a key generated once and kept in the onboarding database (so
        /// every replica shares it). Configure a key to keep it out of database backups.
        /// </summary>
        /// <param name="base64Key">Configured key, or null.</param>
        /// <param name="database">Database holding the generated key.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Protector.</returns>
        /// <exception cref="ArgumentException">The configured key is not base64 for 32 bytes.</exception>
        public static async Task<SecretProtector> CreateAsync(string? base64Key, OnboardingDatabase database, DateTime now, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            string text = base64Key ?? "";
            if (String.IsNullOrWhiteSpace(text))
            {
                text = await database.ServiceKeys.GetOrCreateAsync("encryption_key", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), now, token).ConfigureAwait(false);
            }

            byte[] key;
            try
            {
                key = Convert.FromBase64String(text.Trim());
            }
            catch (FormatException e)
            {
                throw new ArgumentException("EncryptionKey must be base64 for 32 random bytes.", nameof(base64Key), e);
            }

            return new SecretProtector(key);
        }

        /// <summary>
        /// Encrypt text.
        /// </summary>
        /// <param name="plainText">Text.</param>
        /// <returns>Base64 of nonce, tag and cipher text.</returns>
        /// <exception cref="ArgumentNullException">The text is null.</exception>
        public string Protect(string plainText)
        {
            ArgumentNullException.ThrowIfNull(plainText);
            byte[] plain = Encoding.UTF8.GetBytes(plainText);
            byte[] nonce = RandomNumberGenerator.GetBytes(12);
            byte[] tag = new byte[16];
            byte[] cipher = new byte[plain.Length];
            using (AesGcm aes = new AesGcm(_Key, 16))
            {
                aes.Encrypt(nonce, plain, cipher, tag);
            }

            byte[] output = new byte[12 + 16 + cipher.Length];
            Buffer.BlockCopy(nonce, 0, output, 0, 12);
            Buffer.BlockCopy(tag, 0, output, 12, 16);
            Buffer.BlockCopy(cipher, 0, output, 28, cipher.Length);
            return Convert.ToBase64String(output);
        }

        /// <summary>
        /// Decrypt text produced by <see cref="Protect"/>.
        /// </summary>
        /// <param name="protectedText">Protected text.</param>
        /// <returns>Plain text, or null when it cannot be decrypted (other key, damaged).</returns>
        public string? Unprotect(string? protectedText)
        {
            if (String.IsNullOrEmpty(protectedText)) return null;
            try
            {
                byte[] input = Convert.FromBase64String(protectedText);
                if (input.Length < 28) return null;
                byte[] plain = new byte[input.Length - 28];
                using (AesGcm aes = new AesGcm(_Key, 16))
                {
                    aes.Decrypt(input.AsSpan(0, 12), input.AsSpan(28), input.AsSpan(12, 16), plain);
                }

                return Encoding.UTF8.GetString(plain);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (CryptographicException)
            {
                return null;
            }
        }
    }
}
