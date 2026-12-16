namespace Armada.Onboarding.Services
{
    using System;
    using System.Globalization;
    using System.Security.Cryptography;

    /// <summary>
    /// PBKDF2-SHA256 password hashes for staff accounts, stored as <c>pbkdf2$iterations$salt$hash</c> (base64).
    /// </summary>
    public static class StaffPasswordHasher
    {
        /// <summary>
        /// Iterations for new hashes.
        /// </summary>
        public const int Iterations = 210000;

        /// <summary>
        /// Hash a password.
        /// </summary>
        /// <param name="password">Password.</param>
        /// <returns>Encoded hash.</returns>
        /// <exception cref="ArgumentNullException">The password is null.</exception>
        public static string Hash(string password)
        {
            ArgumentNullException.ThrowIfNull(password);
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
            return "pbkdf2$" + Iterations.ToString(CultureInfo.InvariantCulture) + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        /// <summary>
        /// Check a password against an encoded hash.
        /// </summary>
        /// <param name="password">Password.</param>
        /// <param name="encoded">Encoded hash.</param>
        /// <returns>True when it matches.</returns>
        public static bool Verify(string? password, string? encoded)
        {
            if (password == null || String.IsNullOrEmpty(encoded)) return false;
            string[] parts = encoded.Split('$');
            if (parts.Length != 4 || parts[0] != "pbkdf2") return false;
            if (!Int32.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int iterations) || iterations < 1) return false;
            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
