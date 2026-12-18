namespace Armada.Core.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text;
    using Armada.Core.Enums;

    /// <summary>
    /// Makes credential values and their hashes. A value is a prefix that names its kind, for a secret scanner, and 256
    /// random bits. The prefix decides nothing: the stored row does.
    /// </summary>
    public static class CredentialTokens
    {
        private const int _RandomBytes = 32;
        private const string _CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        /// <summary>
        /// What every harness token starts with.
        /// </summary>
        public const string HarnessPrefix = "armada_harness_";

        /// <summary>
        /// Start of every peer credential (AG-4.12).
        /// </summary>
        public const string PeerPrefix = "armada_peer_";

        /// <summary>
        /// Create a random value.
        /// </summary>
        /// <param name="kind">Kind of credential.</param>
        /// <returns>The value.</returns>
        public static string Create(CredentialKindEnum kind)
        {
            return "armada_" + kind.ToString().ToLowerInvariant() + "_" + Random();
        }

        /// <summary>
        /// Create the random credential of a peer (AG-4.12).
        /// </summary>
        /// <returns>The value.</returns>
        public static string CreatePeer()
        {
            return PeerPrefix + Random();
        }

        /// <summary>
        /// Whether a token is a session's, by its shape alone.
        /// </summary>
        /// <param name="token">Token, or null.</param>
        /// <returns>True for a session.</returns>
        public static bool IsSession(string? token)
        {
            return token != null && token.StartsWith("armada_session_", StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether a token value is a harness token.
        /// </summary>
        /// <param name="token">The value, or null.</param>
        /// <returns>True for a harness token.</returns>
        public static bool IsHarness(string? token)
        {
            return token != null && token.StartsWith(HarnessPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Create the secret of an elevation.
        /// </summary>
        /// <returns>The value.</returns>
        public static string CreateElevation()
        {
            return "armada_elevation_" + Random();
        }

        /// <summary>
        /// Create a one-time code a person can type: 25 letters and digits (125 bits) in groups of five.
        /// </summary>
        /// <returns>The code.</returns>
        public static string CreateCode()
        {
            StringBuilder code = new StringBuilder();
            for (int i = 0; i < 25; i++)
            {
                if (i > 0 && i % 5 == 0) code.Append('-');
                code.Append(_CodeAlphabet[RandomNumberGenerator.GetInt32(_CodeAlphabet.Length)]);
            }

            return code.ToString();
        }

        /// <summary>
        /// Create a password for the first administrator.
        /// </summary>
        /// <returns>20 letters and digits (100 bits).</returns>
        public static string CreatePassword()
        {
            return CreateCode().Replace("-", String.Empty, StringComparison.Ordinal).Substring(0, 20);
        }

        /// <summary>
        /// Hash a value for storage and lookup. The values are random and long, so one round of SHA-256 is enough.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>SHA-256 in lower case hexadecimal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is empty.</exception>
        public static string Hash(string value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        }

        /// <summary>
        /// Hash a one-time code as a person may have typed it: case, spaces and dashes do not matter.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <returns>SHA-256 in lower case hexadecimal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="code"/> is empty.</exception>
        public static string HashCode(string code)
        {
            if (String.IsNullOrWhiteSpace(code)) throw new ArgumentNullException(nameof(code));
            string plain = code.Replace("-", String.Empty, StringComparison.Ordinal).Replace(" ", String.Empty, StringComparison.Ordinal).Trim().ToUpperInvariant();
            return Hash(plain.Length == 0 ? code : plain);
        }

        private static string Random()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(_RandomBytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
