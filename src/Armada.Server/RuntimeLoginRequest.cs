namespace Armada.Server
{
    using System;
    using System.Linq;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Body of <c>POST /api/v1/runtime-logins</c> and <c>PUT /api/v1/runtime-logins/{id}</c>, the MCP create and update
    /// tools. On create, omitted fields take the defaults shown. On update, an omitted (null) field keeps the stored
    /// value; an empty string clears <see cref="ConfigDirectory"/>, <see cref="HarborId"/> (back to the Admiral host) and
    /// <see cref="Notes"/>, and <see cref="MaxConcurrentMissions"/> 0 clears the cap. The API key is write-only: it is
    /// forwarded to the login's host, never stored by the Admiral and never returned. Not thread safe.
    /// </summary>
    public class RuntimeLoginRequest
    {
        /// <summary>
        /// Display name, unique per tenant, host and runtime. Required on create; 1 to 64 characters.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Harness the login belongs to. Required on create (UT-14): a login for the wrong harness cannot sign in, so there
        /// is no default.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Harbor that hosts the login (hbr_ prefix), or null or empty for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// How the login authenticates: HostDefault, ConfigDirectory (default on create) or ApiKey.
        /// </summary>
        public RuntimeLoginModeEnum? Mode { get; set; } = null;

        /// <summary>
        /// CLI config directory on the login's host, in the host's form (for example <c>~/.armada/logins/personal</c>).
        /// Null on create lets the host pick a managed directory under <c>RuntimeLogins.ManagedRoot</c>.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Write-only API key for ApiKey logins. Never returned; responses carry only HasApiKey and ApiKeyPreview.
        /// </summary>
        [JsonPropertyName("apiKey")]
        public string? ApiKey { get; set; } = null;

        /// <summary>
        /// Most missions running at once across every captain on the login, 1 to 64; 0 on update clears the cap. Null on
        /// create is unlimited.
        /// </summary>
        public int? MaxConcurrentMissions { get; set; } = null;

        /// <summary>
        /// Free-form operator notes.
        /// </summary>
        public string? Notes { get; set; } = null;

        /// <summary>
        /// Whether the login accepts new missions. Default true on create.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Build a new login from this request.
        /// </summary>
        /// <param name="tenantId">Owning tenant.</param>
        /// <param name="userId">Creating user.</param>
        /// <returns>The login to create.</returns>
        /// <exception cref="ArgumentException">Thrown when the name or runtime is missing or a value is out of range.</exception>
        public RuntimeLogin ToLogin(string? tenantId, string? userId)
        {
            if (String.IsNullOrWhiteSpace(Name)) throw new ArgumentException("Name is required.", nameof(Name));
            if (!Runtime.HasValue)
                throw new ArgumentException("Runtime is required: one of " + String.Join(", ", Enum.GetValues<AgentRuntimeEnum>().Where(RuntimeLoginService.IsHarnessRuntime)) + ".", nameof(Runtime));
            RuntimeLogin login = new RuntimeLogin();
            login.TenantId = tenantId;
            login.UserId = userId;
            login.Name = Name;
            login.Runtime = Runtime.Value;
            login.HarborId = String.IsNullOrWhiteSpace(HarborId) ? null : HarborId;
            login.Mode = Mode ?? RuntimeLoginModeEnum.ConfigDirectory;
            login.ConfigDirectory = String.IsNullOrWhiteSpace(ConfigDirectory) ? null : ConfigDirectory;
            login.ApiKeyInput = ApiKey;
            login.MaxConcurrentMissions = SafeCap(MaxConcurrentMissions);
            login.Notes = String.IsNullOrWhiteSpace(Notes) ? null : Notes;
            login.Active = Active ?? true;
            return login;
        }

        /// <summary>
        /// Apply this request to a stored login for an update: null fields keep the stored value.
        /// </summary>
        /// <param name="existing">Stored login; modified in place.</param>
        /// <returns>The same login, for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="existing"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is out of range.</exception>
        public RuntimeLogin ApplyTo(RuntimeLogin existing)
        {
            ArgumentNullException.ThrowIfNull(existing);
            if (Name != null)
            {
                if (String.IsNullOrWhiteSpace(Name)) throw new ArgumentException("Name cannot be empty.", nameof(Name));
                existing.Name = Name;
            }
            if (Runtime.HasValue) existing.Runtime = Runtime.Value;
            if (HarborId != null) existing.HarborId = String.IsNullOrWhiteSpace(HarborId) ? null : HarborId;
            if (Mode.HasValue) existing.Mode = Mode.Value;
            if (ConfigDirectory != null) existing.ConfigDirectory = String.IsNullOrWhiteSpace(ConfigDirectory) ? null : ConfigDirectory;
            if (ApiKey != null) existing.ApiKeyInput = ApiKey;
            if (MaxConcurrentMissions.HasValue) existing.MaxConcurrentMissions = MaxConcurrentMissions.Value == 0 ? null : SafeCap(MaxConcurrentMissions);
            if (Notes != null) existing.Notes = String.IsNullOrWhiteSpace(Notes) ? null : Notes;
            if (Active.HasValue) existing.Active = Active.Value;
            return existing;
        }

        private static int? SafeCap(int? value)
        {
            if (value == null) return null;
            if (value < 1 || value > 64) throw new ArgumentException("MaxConcurrentMissions must be 1 to 64 (0 on update clears the cap).", nameof(MaxConcurrentMissions));
            return value;
        }
    }
}
