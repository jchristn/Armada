namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Response of the write-only API key route: whether a key is stored on the login's host and its four-character
    /// preview. Never the key. Not thread safe.
    /// </summary>
    public class RuntimeLoginApiKeyResult
    {
        /// <summary>
        /// Login identifier (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Whether an API key is stored on the login's host.
        /// </summary>
        public bool HasApiKey { get; set; } = false;

        /// <summary>
        /// Last four characters of the key, or null.
        /// </summary>
        public string? ApiKeyPreview { get; set; } = null;

        /// <summary>
        /// When the key was last set (UTC), or null.
        /// </summary>
        public DateTime? ApiKeyUpdatedUtc { get; set; } = null;
    }
}
