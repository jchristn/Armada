namespace Armada.Onboarding.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// SHA-256 (lowercase hex) of tokens and codes, so only hashes are stored.
    /// </summary>
    public static class SecretHasher
    {
        /// <summary>
        /// Hash text.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>Lowercase hex SHA-256.</returns>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public static string Sha256(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        }

        /// <summary>
        /// Compare two strings in constant time.
        /// </summary>
        /// <param name="a">First.</param>
        /// <param name="b">Second.</param>
        /// <returns>True when equal.</returns>
        public static bool FixedEquals(string? a, string? b)
        {
            if (a == null || b == null) return false;
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(a), Encoding.UTF8.GetBytes(b));
        }
    }
}
