namespace Armada.Core.Harbor
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request to store an API-key login's key on the Harbor host, inside the login's directory with
    /// owner-only access (wire type <c>runtimeLoginSetSecret</c>, added in 1.6.0 additively, protocol 1.0). Sent only to a
    /// Harbor that advertises <see cref="HarborCapabilityFlags.RuntimeLogins"/>. The Harbor answers with a
    /// <see cref="HarborRuntimeLoginSetSecretResult"/> that carries only the key's preview. The key is never logged by
    /// either side, and <see cref="ToString"/> never includes it.
    /// </summary>
    public class HarborRuntimeLoginSetSecretRequest : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier the result answers.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// The runtime login (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = string.Empty;

        /// <summary>
        /// The login's runtime: an <see cref="AgentRuntimeEnum"/> member name; read it through <see cref="RuntimeType"/>.
        /// </summary>
        public string Runtime { get; set; } = string.Empty;

        /// <summary>
        /// <see cref="Runtime"/> as a defined <see cref="AgentRuntimeEnum"/> name, or null. Not serialized.
        /// </summary>
        [JsonIgnore]
        public AgentRuntimeEnum? RuntimeType
        {
            get { return EnumNames.ParseOrNull<AgentRuntimeEnum>(Runtime, true); }
        }

        /// <summary>
        /// The login's config directory as the Harbor host wrote it; resolved and created (owner-only) on the Harbor.
        /// </summary>
        public string ConfigDirectory { get; set; } = string.Empty;

        /// <summary>
        /// The API key to store, or null to remove the stored key. Write-only: never echoed, logged or persisted by the Admiral.
        /// </summary>
        public string? ApiKey { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// A description without the key.
        /// </summary>
        /// <returns>Text naming the request and login.</returns>
        public override string ToString()
        {
            return "runtimeLoginSetSecret " + RequestId + " for " + LoginId + " (" + Runtime + ")";
        }

        #endregion
    }
}
