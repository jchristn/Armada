namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Mux has no account sign-in; a login is its <c>endpoints.json</c>. The probe reports SignedIn when the file exists in
    /// the login's directory (a host default login uses MUX_CONFIG_DIR or <c>~/.mux</c>) without calling any endpoint, and
    /// SignedOut when it does not. Thread safe.
    /// </summary>
    public sealed class MuxLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.Mux;

        /// <inheritdoc />
        public string DefaultExecutable => "mux";

        /// <inheritdoc />
        public bool Verified => true;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            token.ThrowIfCancellationRequested();
            string? configured = context.EnvironmentLookup("MUX_CONFIG_DIR");
            string directory = context.ConfigDirectory ?? (String.IsNullOrWhiteSpace(configured) ? Path.Combine(context.HomeDirectory, ".mux") : configured.Trim());
            if (File.Exists(Path.Combine(directory, "endpoints.json")))
                return Task.FromResult(RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "Mux endpoints file present."));
            return Task.FromResult(RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "This login has no Mux endpoints.json. Import one."));
        }

        #endregion
    }
}
