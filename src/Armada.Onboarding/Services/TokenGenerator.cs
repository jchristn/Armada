namespace Armada.Onboarding.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Random URL-safe tokens and readable sign-up codes. Thread-safe.
    /// </summary>
    public static class TokenGenerator
    {
        private const string _CodeAlphabet = "ABCDEFGHJKMNPQRSTVWXYZ23456789";

        /// <summary>
        /// A URL-safe base64 token of the given entropy.
        /// </summary>
        /// <param name="bytes">Random bytes, minimum 16.</param>
        /// <returns>Token.</returns>
        public static string NewToken(int bytes = 32)
        {
            byte[] data = RandomNumberGenerator.GetBytes(Math.Max(16, bytes));
            return Convert.ToBase64String(data).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        /// <summary>
        /// A sign-up code: 20 characters from an unambiguous alphabet in groups of four, for example
        /// <c>ABCD-EFGH-JKMN-PQRS-TVWX</c> (about 98 bits).
        /// </summary>
        /// <returns>Code.</returns>
        public static string NewSignupCode()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 20; i++)
            {
                if (i > 0 && i % 4 == 0) sb.Append('-');
                sb.Append(_CodeAlphabet[RandomNumberGenerator.GetInt32(_CodeAlphabet.Length)]);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Normalize a code as typed: uppercase, without dashes or whitespace.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <returns>Normalized code (empty for null).</returns>
        public static string NormalizeCode(string? code)
        {
            if (String.IsNullOrWhiteSpace(code)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in code)
            {
                if (c == '-' || Char.IsWhiteSpace(c)) continue;
                sb.Append(Char.ToUpperInvariant(c));
            }

            return sb.ToString();
        }
    }
}
