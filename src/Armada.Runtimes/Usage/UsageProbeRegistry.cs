namespace Armada.Runtimes.Usage
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using SyslogLogging;

    /// <summary>
    /// The production read-only runtime registry on Admiral and Harbor credential hosts. Claude Code reads
    /// OAuth usage, Codex reads app-server limits, Gemini reads Code Assist quota, and Antigravity runs <c>agy usage</c>. Claude and Gemini may
    /// use the bounded interactive fallback when permitted. ApiEndpoint harvests only existing responses;
    /// other runtimes without a verified source remain Unsupported. No built-in probe sends a model prompt.
    /// </summary>
    public class UsageProbeRegistry
    {
        #region Public-Members

        /// <summary>
        /// This host's login leases. Claude usage reads of a runtime login hold a shared lease. Null takes no lease and
        /// disables idle renewal. Must be the same instance launches on this host use.
        /// </summary>
        public RuntimeLoginLeases? Leases { get; set; } = null;

        /// <summary>
        /// Idle Claude sign-in renewer for runtime logins, or null to never renew. See <see cref="EnableRuntimeLogins"/>.
        /// </summary>
        public Armada.Runtimes.Logins.ClaudeLoginRenewer? ClaudeRenewer { get; set; } = null;

        /// <summary>
        /// Keychain Claude usage reads, or null for the process-wide bridge's Keychain (macOS) or none (elsewhere).
        /// </summary>
        public Armada.Runtimes.Logins.IClaudeKeychain? ClaudeKeychain { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly LoggingModule _Logging;
        private readonly UsageAccountResolver _Accounts;
        private readonly string? _CodexExecutable;
        private readonly string? _AntigravityExecutable;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="accounts">Host-local account resolver.</param>
        /// <param name="codexExecutable">Optional Codex executable override; defaults to <c>codex</c> on PATH.</param>
        /// <param name="antigravityExecutable">Optional Antigravity executable override; defaults to <c>agy</c> on PATH.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logging"/> or <paramref name="accounts"/> is null.</exception>
        public UsageProbeRegistry(LoggingModule logging, UsageAccountResolver accounts, string? codexExecutable = null, string? antigravityExecutable = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _CodexExecutable = codexExecutable;
            _AntigravityExecutable = antigravityExecutable;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The probe for a runtime. Never null: a runtime without a verified source gets an Unsupported probe.
        /// </summary>
        /// <param name="runtime">Captain runtime.</param>
        /// <returns>The probe.</returns>
        public IUsageProbe Resolve(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    return new ClaudeUsageProbe(_Accounts, null, null, ClaudeKeychain, Leases == null ? null : ClaudeRenewer, Leases);
                case AgentRuntimeEnum.Codex:
                    return new CodexUsageProbe(_Accounts, _CodexExecutable);
                case AgentRuntimeEnum.Gemini:
                    return new GeminiUsageProbe(_Accounts);
                case AgentRuntimeEnum.OpenCode:
                    return new OpenCodeUsageProbe();
                case AgentRuntimeEnum.Antigravity:
                    return new AntigravityUsageProbe(_Accounts, _AntigravityExecutable);
                case AgentRuntimeEnum.ApiEndpoint:
                    return new UnsupportedUsageProbe("PassiveOnly", "ApiEndpoint limits are harvested passively from rate-limit headers on existing inference calls; no active request is ever scheduled");
                case AgentRuntimeEnum.Custom:
                    return new UnsupportedUsageProbe("CustomCommandRequired", "the Custom runtime captures account usage only through a configured Custom usage command");
                default:
                    UsageCaptureCapability capability = AgentRuntimeCapabilities.UsageCapture(runtime);
                    return new UnsupportedUsageProbe("Unsupported" + runtime, capability.Reason ?? ("the " + runtime + " runtime has no verified account usage source"));
            }
        }

        /// <summary>
        /// Turn on runtime login support with this host's lease manager: Claude usage reads of a login hold a shared lease,
        /// and an idle sign-in that is due is renewed first under the exclusive lease, through the process-wide Keychain bridge.
        /// </summary>
        /// <param name="leases">This host's login leases, the same instance its launches use.</param>
        /// <returns>The renewer, so its timeout and response cap can be configured.</returns>
        /// <exception cref="ArgumentNullException">leases is null.</exception>
        public Armada.Runtimes.Logins.ClaudeLoginRenewer EnableRuntimeLogins(RuntimeLoginLeases leases)
        {
            Leases = leases ?? throw new ArgumentNullException(nameof(leases));
            ClaudeRenewer = new Armada.Runtimes.Logins.ClaudeLoginRenewer(leases, Armada.Runtimes.Logins.ClaudeKeychainBridge.Default);
            return ClaudeRenewer;
        }

        #endregion
    }
}
