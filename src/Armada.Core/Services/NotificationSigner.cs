namespace Armada.Core.Services
{
    using System;
    using System.Globalization;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Signs a request the way trigger webhooks are verified (AG-5.7, AG-5.11): <c>X-Armada-Signature: t=&lt;unix seconds&gt;,v1=&lt;hex&gt;</c>,
    /// where the hex is the lowercase HMAC-SHA256 of <c>&lt;t&gt;.&lt;body&gt;</c> under the signing secret's UTF-8 bytes.
    /// </summary>
    public static class NotificationSigner
    {
        #region Public-Members

        /// <summary>
        /// Header that carries the signature.
        /// </summary>
        public const string SignatureHeader = "X-Armada-Signature";

        /// <summary>
        /// Header that carries the event name.
        /// </summary>
        public const string EventHeader = "X-Armada-Event";

        /// <summary>
        /// Header that carries the delivery id, the same in every attempt.
        /// </summary>
        public const string DeliveryHeader = "X-Armada-Delivery";

        /// <summary>
        /// Prefix of a signing secret Armada makes.
        /// </summary>
        public const string SecretPrefix = "whsec_";

        #endregion

        #region Public-Methods

        /// <summary>
        /// A new signing secret: the prefix and 32 random bytes in hex.
        /// </summary>
        /// <returns>The secret.</returns>
        public static string NewSecret()
        {
            return SecretPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        }

        /// <summary>
        /// The signature header value of a body at a time.
        /// </summary>
        /// <param name="secret">Signing secret.</param>
        /// <param name="unixSeconds">Time, Unix seconds.</param>
        /// <param name="body">Body.</param>
        /// <returns>The header value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when secret or body is null.</exception>
        public static string Sign(string secret, long unixSeconds, string body)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(body);
            return Sign(secret, unixSeconds, Encoding.UTF8.GetBytes(body));
        }

        /// <summary>
        /// The signature header value of a body's bytes at a time. A2A pushes sign with it too.
        /// </summary>
        /// <param name="secret">Signing secret.</param>
        /// <param name="unixSeconds">Time, Unix seconds.</param>
        /// <param name="body">Body.</param>
        /// <returns>The header value.</returns>
        /// <exception cref="ArgumentNullException">Thrown when secret is null.</exception>
        public static string Sign(string secret, long unixSeconds, ReadOnlySpan<byte> body)
        {
            ArgumentNullException.ThrowIfNull(secret);
            string t = unixSeconds.ToString(CultureInfo.InvariantCulture);
            byte[] prefix = Encoding.UTF8.GetBytes(t + ".");
            byte[] signed = new byte[prefix.Length + body.Length];
            prefix.CopyTo(signed, 0);
            body.CopyTo(signed.AsSpan(prefix.Length));
            return "t=" + t + ",v1=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed)).ToLowerInvariant();
        }

        /// <summary>
        /// Whether a signature header is right for a body, and no older or newer than a tolerance.
        /// </summary>
        /// <param name="secret">Signing secret.</param>
        /// <param name="header">Header value.</param>
        /// <param name="body">Body.</param>
        /// <param name="nowUnixSeconds">Now, Unix seconds.</param>
        /// <param name="toleranceSeconds">Tolerance, seconds.</param>
        /// <returns>True when it verifies.</returns>
        public static bool Verify(string secret, string? header, string body, long nowUnixSeconds, long toleranceSeconds = 300)
        {
            if (String.IsNullOrEmpty(secret) || String.IsNullOrEmpty(header) || body == null) return false;
            string? t = null;
            string? v1 = null;
            foreach (string part in header.Split(','))
            {
                string[] pair = part.Trim().Split('=', 2);
                if (pair.Length != 2) continue;
                if (pair[0] == "t") t = pair[1];
                else if (pair[0] == "v1") v1 = pair[1];
            }

            if (t == null || v1 == null || !Int64.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out long sent)) return false;
            if (Math.Abs(nowUnixSeconds - sent) > toleranceSeconds) return false;
            byte[] expected = Encoding.ASCII.GetBytes(Hex(secret, t + "." + body));
            byte[] given = Encoding.ASCII.GetBytes(v1.ToLowerInvariant());
            return CryptographicOperations.FixedTimeEquals(expected, given);
        }

        #endregion

        #region Private-Methods

        private static string Hex(string secret, string text)
        {
            using HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        }

        #endregion
    }
}
