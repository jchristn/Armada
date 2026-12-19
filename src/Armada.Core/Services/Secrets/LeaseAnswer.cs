namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a program or a token endpoint answers when it mints a credential. Names follow the usual ones, so that the common
    /// command lines work without a wrapper.
    /// </summary>
    internal sealed class LeaseAnswer
    {
        [JsonPropertyName("value")]
        public string? Value { get; set; } = null;

        [JsonPropertyName("token")]
        public string? Token { get; set; } = null;

        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; } = null;

        [JsonPropertyName("expires_in")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long? ExpiresIn { get; set; } = null;

        [JsonPropertyName("expires_at")]
        public DateTimeOffset? ExpiresAt { get; set; } = null;

        [JsonPropertyName("expiresUtc")]
        public DateTimeOffset? ExpiresUtc { get; set; } = null;

        [JsonIgnore]
        internal string? Credential
        {
            get { return Value ?? Token ?? AccessToken; }
        }

        internal DateTime? ExpiryFrom(DateTime nowUtc)
        {
            if (ExpiresUtc != null) return ExpiresUtc.Value.UtcDateTime;
            if (ExpiresAt != null) return ExpiresAt.Value.UtcDateTime;
            return ExpiresIn == null ? null : nowUtc.AddSeconds(Math.Clamp(ExpiresIn.Value, 0, Int32.MaxValue));
        }
    }
}
