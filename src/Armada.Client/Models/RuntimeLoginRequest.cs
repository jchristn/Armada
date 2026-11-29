namespace Armada.Client.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Body of <c>POST /api/v1/runtime-logins</c> and <c>PUT /api/v1/runtime-logins/{id}</c>. On create, omitted fields
    /// take the server defaults (runtime ClaudeCode, mode ConfigDirectory, active true). On update, a null field keeps the
    /// stored value; an empty string clears ConfigDirectory, HarborId and Notes, and MaxConcurrentMissions 0 clears the
    /// cap. The API key is write-only: it is sent once and never returned. Not thread safe.
    /// </summary>
    public class RuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// Display name, unique per tenant, host and runtime. Required on create; 1 to 64 characters.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Harness the login belongs to: required on create (the Admiral answers 400 without it), or null to keep it on
        /// update.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Harbor that hosts the login (hbr_ prefix), or null for the Admiral host on create.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Authentication mode: HostDefault, ConfigDirectory or ApiKey.
        /// </summary>
        public RuntimeLoginModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// CLI config directory on the login's host, for example <c>~/.armada/logins/personal</c>. Null on create lets the
        /// host pick a managed directory.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Write-only API key for ApiKey logins. Never returned; responses carry only HasApiKey and ApiKeyPreview.
        /// </summary>
        [JsonPropertyName("apiKey")]
        public string? ApiKey { get; set; } = null;

        /// <summary>
        /// Most missions at once across every captain on the login, 1 to 64; 0 on update clears the cap; null is
        /// unlimited on create.
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Operator notes.
        /// </summary>
        public string? Notes { get; set; } = null;

        /// <summary>
        /// Whether the login accepts new missions.
        /// </summary>
        public bool? Active { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RuntimeLoginRequest()
        {
        }

        #endregion
    }
}
