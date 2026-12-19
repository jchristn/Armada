namespace Armada.Core.Services.Triggers
{
    using System;
    using System.Globalization;
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// The two signatures a trigger's endpoint checks (AG-5.7, docs/TRIGGERS.md). Armada's own header is
    /// <c>X-Armada-Signature: t=&lt;unix seconds&gt;,v1=&lt;hex&gt;</c>, an HMAC-SHA256 under the signing secret of
    /// <c>&lt;t&gt;.&lt;body&gt;</c>, accepted within 300 seconds of the Admiral's clock. GitHub's is
    /// <c>X-Hub-Signature-256: sha256=&lt;hex&gt;</c>, an HMAC-SHA256 of the body alone. Comparisons take constant time.
    /// </summary>
    public static class TriggerSignature
    {
        #region Public-Members

        /// <summary>
        /// The header of a webhook trigger.
        /// </summary>
        public const string ArmadaHeader = "X-Armada-Signature";

        /// <summary>
        /// GitHub's signature header.
        /// </summary>
        public const string GitHubHeader = "X-Hub-Signature-256";

        /// <summary>
        /// GitHub's event header.
        /// </summary>
        public const string GitHubEventHeader = "X-GitHub-Event";

        /// <summary>
        /// GitHub's delivery id header.
        /// </summary>
        public const string GitHubDeliveryHeader = "X-GitHub-Delivery";

        /// <summary>
        /// How far the signed time may be from the Admiral's clock, either way.
        /// </summary>
        public static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(300);

        #endregion

        #region Public-Methods

        /// <summary>
        /// The X-Armada-Signature value for a body, as a sender computes it.
        /// </summary>
        /// <param name="secret">Signing secret.</param>
        /// <param name="unixSeconds">The time it is signed at, in seconds since 1970 (UTC).</param>
        /// <param name="body">The exact bytes posted.</param>
        /// <returns>The header value.</returns>
        /// <exception cref="ArgumentNullException">The secret or body is null.</exception>
        public static string SignArmada(string secret, long unixSeconds, byte[] body)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(body);
            return "t=" + unixSeconds.ToString(CultureInfo.InvariantCulture) + ",v1=" + Hex(ArmadaMac(secret, unixSeconds, body));
        }

        /// <summary>
        /// The X-Hub-Signature-256 value for a body, as GitHub computes it.
        /// </summary>
        /// <param name="secret">Webhook secret.</param>
        /// <param name="body">The exact bytes posted.</param>
        /// <returns>The header value.</returns>
        /// <exception cref="ArgumentNullException">The secret or body is null.</exception>
        public static string SignGitHub(string secret, byte[] body)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(body);
            return "sha256=" + Hex(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body));
        }

        /// <summary>
        /// Check an X-Armada-Signature header.
        /// </summary>
        /// <param name="header">The header value, or null.</param>
        /// <param name="body">The exact bytes posted.</param>
        /// <param name="secret">Signing secret.</param>
        /// <param name="nowUtc">The Admiral's clock.</param>
        /// <param name="reason">Why it failed, or null.</param>
        /// <returns>True when it is well formed, within the tolerance and right.</returns>
        public static bool VerifyArmada(string? header, byte[] body, string secret, DateTime nowUtc, out string? reason)
        {
            reason = null;
            if (String.IsNullOrWhiteSpace(header)) { reason = "No " + ArmadaHeader + " header."; return false; }
            long? signedAt = null;
            string? v1 = null;
            foreach (string part in header.Split(','))
            {
                string item = part.Trim();
                if (item.StartsWith("t=", StringComparison.Ordinal) && Int64.TryParse(item.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out long t)) signedAt = t;
                else if (item.StartsWith("v1=", StringComparison.Ordinal)) v1 = item.Substring(3);
            }

            if (!signedAt.HasValue || String.IsNullOrEmpty(v1)) { reason = ArmadaHeader + " must be t=<unix seconds>,v1=<hex>."; return false; }
            long now = new DateTimeOffset(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
            if (Math.Abs(now - signedAt.Value) > (long)Tolerance.TotalSeconds) { reason = "The signed time is more than 300 seconds from the Admiral's clock."; return false; }
            if (!Matches(v1, ArmadaMac(secret, signedAt.Value, body))) { reason = "The signature does not match."; return false; }
            return true;
        }

        /// <summary>
        /// Check an X-Hub-Signature-256 header.
        /// </summary>
        /// <param name="header">The header value, or null.</param>
        /// <param name="body">The exact bytes posted.</param>
        /// <param name="secret">Webhook secret.</param>
        /// <param name="reason">Why it failed, or null.</param>
        /// <returns>True when it is well formed and right.</returns>
        public static bool VerifyGitHub(string? header, byte[] body, string secret, out string? reason)
        {
            reason = null;
            if (String.IsNullOrWhiteSpace(header)) { reason = "No " + GitHubHeader + " header."; return false; }
            string value = header.Trim();
            if (!value.StartsWith("sha256=", StringComparison.Ordinal)) { reason = GitHubHeader + " must be sha256=<hex>."; return false; }
            if (!Matches(value.Substring(7), HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body))) { reason = "The signature does not match."; return false; }
            return true;
        }

        #endregion

        #region Private-Methods

        private static byte[] ArmadaMac(string secret, long unixSeconds, byte[] body)
        {
            byte[] prefix = Encoding.UTF8.GetBytes(unixSeconds.ToString(CultureInfo.InvariantCulture) + ".");
            byte[] signed = new byte[prefix.Length + body.Length];
            Buffer.BlockCopy(prefix, 0, signed, 0, prefix.Length);
            Buffer.BlockCopy(body, 0, signed, prefix.Length, body.Length);
            return HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), signed);
        }

        private static bool Matches(string hex, byte[] expected)
        {
            byte[] given;
            try
            {
                given = Convert.FromHexString(hex.Trim());
            }
            catch (FormatException)
            {
                return false;
            }

            return given.Length == expected.Length && CryptographicOperations.FixedTimeEquals(given, expected);
        }

        private static string Hex(byte[] bytes)
        {
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        #endregion
    }
}
