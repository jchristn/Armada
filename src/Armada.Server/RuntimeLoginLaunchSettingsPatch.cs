namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// The members of a <c>RuntimeLogins.Launch</c> settings update that the caller actually sent. Omitted members keep
    /// their current values; a sent list or map replaces the current one.
    /// </summary>
    public sealed class RuntimeLoginLaunchSettingsPatch
    {
        #region Public-Members

        /// <summary>Inherited credential variables to strip, when sent.</summary>
        public List<string>? InheritedCredentialVariables { get; set; }

        /// <summary>API key file name, when sent.</summary>
        public string? ApiKeyFileName { get; set; }

        /// <summary>Largest API key file read, when sent.</summary>
        public int? MaxApiKeyFileBytes { get; set; }

        /// <summary>Key variable per harness, when sent. Keys are runtime names in any letter case.</summary>
        public Dictionary<AgentRuntimeEnum, string>? ApiKeyVariables { get; set; }

        /// <summary>Gemini file storage switch, when sent.</summary>
        public bool? GeminiForceFileStorage { get; set; }

        #endregion

        #region Public-Methods

        /// <summary>Apply every sent member to <paramref name="target"/>.</summary>
        /// <param name="target">Launch settings to change in place (a copy owned by the caller).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a sent value is invalid.</exception>
        public void ApplyTo(RuntimeLoginLaunchSettings target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            if (InheritedCredentialVariables != null) target.InheritedCredentialVariables = InheritedCredentialVariables;
            if (ApiKeyFileName != null) target.ApiKeyFileName = ApiKeyFileName;
            if (MaxApiKeyFileBytes.HasValue) target.MaxApiKeyFileBytes = MaxApiKeyFileBytes.Value;
            if (ApiKeyVariables != null) target.ApiKeyVariables = ApiKeyVariables;
            if (GeminiForceFileStorage.HasValue) target.GeminiForceFileStorage = GeminiForceFileStorage.Value;
        }

        #endregion
    }
}
