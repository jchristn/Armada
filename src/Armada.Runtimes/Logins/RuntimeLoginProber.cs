namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Verifies a runtime login on this host (ML-3.1, ML-3.10): resolves and checks the login's directory, applies the
    /// login's environment from <see cref="RuntimeLoginEnvironmentPlanner"/> (or the Antigravity contract) so the status
    /// command sees exactly what a launch sees, takes the login's shared lease, and runs the harness's
    /// <see cref="IRuntimeLoginProbe"/>. API-key logins report SignedIn when the key file exists and the last launch did not
    /// fail to authenticate, without spending a request. OpenCode and Pi have no identity command and stay Unverified.
    /// Probes never sign in or out and never put a token in their result. Thread safe once configured.
    /// </summary>
    public class RuntimeLoginProber
    {
        #region Public-Members

        /// <summary>
        /// The planner whose platform, settings and per-harness variables apply.
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// The host's login leases.
        /// </summary>
        public RuntimeLoginLeases Leases { get; }

        /// <summary>
        /// Runs status commands.
        /// </summary>
        public RuntimeLoginCommandRunner Runner { get; }

        /// <summary>
        /// Keeps a Claude Code login's scoped macOS Keychain item in step with its directory before the status command reads
        /// it. Default <see cref="ClaudeKeychainBridge.Default"/>; tests use a fake keychain.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public ClaudeKeychainBridge KeychainBridge
        {
            get => _KeychainBridge;
            set => _KeychainBridge = value ?? throw new ArgumentNullException(nameof(KeychainBridge));
        }

        /// <summary>
        /// The keyring availability rule.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RuntimeLoginKeyring Keyring
        {
            get => _Keyring;
            set => _Keyring = value ?? throw new ArgumentNullException(nameof(Keyring));
        }

        /// <summary>
        /// Executable per harness, overriding each probe's default name (for example a full path). Empty by default.
        /// </summary>
        public Dictionary<AgentRuntimeEnum, string> Executables { get; } = new Dictionary<AgentRuntimeEnum, string>();

        /// <summary>
        /// Deadline for one status command in seconds when a request does not give one. Default 20, clamped to 5..120
        /// (RuntimeLogins.ProbeTimeoutSeconds).
        /// </summary>
        public int DefaultTimeoutSeconds
        {
            get => _DefaultTimeoutSeconds;
            set => _DefaultTimeoutSeconds = ClampTimeout(value);
        }

        /// <summary>
        /// Reads a host environment variable (host default locations, keyring detection). Default the process environment.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<string, string?> EnvironmentLookup
        {
            get => _EnvironmentLookup;
            set => _EnvironmentLookup = value ?? throw new ArgumentNullException(nameof(EnvironmentLookup));
        }

        /// <summary>
        /// Supplies the base child environment before the login's variables are applied. Default a copy of this process's.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<Dictionary<string, string?>> EnvironmentSource
        {
            get => _EnvironmentSource;
            set => _EnvironmentSource = value ?? throw new ArgumentNullException(nameof(EnvironmentSource));
        }

        #endregion

        #region Private-Members

        private readonly Dictionary<AgentRuntimeEnum, IRuntimeLoginProbe> _Probes = new Dictionary<AgentRuntimeEnum, IRuntimeLoginProbe>();
        private ClaudeKeychainBridge _KeychainBridge = ClaudeKeychainBridge.Default;
        private RuntimeLoginKeyring _Keyring = new RuntimeLoginKeyring();
        private int _DefaultTimeoutSeconds = 20;
        private Func<string, string?> _EnvironmentLookup = Environment.GetEnvironmentVariable;
        private Func<Dictionary<string, string?>> _EnvironmentSource = ProcessEnvironment;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the built-in probes (Claude Code, Codex, Gemini, Antigravity, Cursor, Mux).
        /// </summary>
        /// <param name="planner">The planner, or null for <see cref="RuntimeLoginHost.Planner"/>.</param>
        /// <param name="leases">The host's leases, or null for <see cref="RuntimeLoginHost.Leases"/>.</param>
        /// <param name="runner">The command runner, or null for a new one.</param>
        public RuntimeLoginProber(RuntimeLoginEnvironmentPlanner? planner = null, RuntimeLoginLeases? leases = null, RuntimeLoginCommandRunner? runner = null)
        {
            Planner = planner ?? RuntimeLoginHost.Planner;
            Leases = leases ?? RuntimeLoginHost.Leases;
            Runner = runner ?? new RuntimeLoginCommandRunner();
            Register(new ClaudeLoginProbe());
            Register(new CodexLoginProbe());
            Register(new GeminiLoginProbe());
            Register(new AntigravityLoginProbe());
            Register(new CursorLoginProbe());
            Register(new MuxLoginProbe());
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add or replace the probe for a harness.
        /// </summary>
        /// <param name="probe">The probe.</param>
        /// <exception cref="ArgumentNullException">probe is null.</exception>
        public void Register(IRuntimeLoginProbe probe)
        {
            if (probe == null) throw new ArgumentNullException(nameof(probe));
            _Probes[probe.Runtime] = probe;
        }

        /// <summary>
        /// The probe for a harness, or null when it has none (OpenCode, Pi).
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The probe, or null.</returns>
        public IRuntimeLoginProbe? ProbeFor(AgentRuntimeEnum runtime)
        {
            return _Probes.TryGetValue(runtime, out IRuntimeLoginProbe? probe) ? probe : null;
        }

        /// <summary>
        /// The executable used for a harness: the configured override or the probe's default name.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The executable, or null when the harness has no probe and no override.</returns>
        public string? ExecutableFor(AgentRuntimeEnum runtime)
        {
            if (Executables.TryGetValue(runtime, out string? configured) && !String.IsNullOrWhiteSpace(configured)) return configured;
            return ProbeFor(runtime)?.DefaultExecutable;
        }

        /// <summary>
        /// Verify a login on this host.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="loginId">The login, or null for a discovery candidate (no lease is taken).</param>
        /// <param name="mode">The login's mode.</param>
        /// <param name="configDirectory">The directory as written on this host, or null for a host default login.</param>
        /// <param name="lastLaunchAuthFailed">Whether the last launch failed to authenticate (API-key logins).</param>
        /// <param name="timeoutSeconds">Deadline in seconds, or 0 for <see cref="DefaultTimeoutSeconds"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was observed.</returns>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<RuntimeLoginProbeResult> ProbeAsync(
            AgentRuntimeEnum runtime,
            string? loginId,
            RuntimeLoginModeEnum mode,
            string? configDirectory,
            bool lastLaunchAuthFailed = false,
            int timeoutSeconds = 0,
            CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            if (!RuntimeLoginService.IsHarnessRuntime(runtime))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, runtime + " does not sign in with a vendor login.");

            string? directory = null;
            if (mode != RuntimeLoginModeEnum.HostDefault)
            {
                if (String.IsNullOrWhiteSpace(configDirectory))
                    return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "This login has no directory on its host yet. Open its sign-in instructions to create one.");
                try
                {
                    directory = Planner.Platform.ResolveDirectory(configDirectory!);
                }
                catch (ArgumentException ex)
                {
                    return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, UserFacingExceptionMessage.For(ex));
                }

                if (!Directory.Exists(Planner.Platform.ToIoPath(directory)))
                    return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "The login directory '" + directory + "' does not exist on this host. Sign in again or restore it.");
                try
                {
                    Planner.Platform.EnsureNoLinks(directory);
                }
                catch (IOException ex)
                {
                    return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, UserFacingExceptionMessage.For(ex));
                }
            }

            IDisposable? lease = null;
            if (!String.IsNullOrWhiteSpace(loginId)) lease = await Leases.AcquireSharedAsync(loginId!, token).ConfigureAwait(false);
            try
            {
                if (mode == RuntimeLoginModeEnum.ApiKey) return ProbeApiKey(directory!, lastLaunchAuthFailed);

                IRuntimeLoginProbe? probe = ProbeFor(runtime);
                if (probe == null)
                    return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Unverified, runtime + " has no command that reports its signed-in account, so Armada uses this login as configured without verifying it.");

                RuntimeLoginProbeContext context = BuildContext(probe, runtime, loginId, mode, directory, timeoutSeconds);
                RuntimeLoginProbeResult result = await RunProbeAsync(probe, context, token).ConfigureAwait(false);
                return _Keyring.Apply(result, context);
            }
            finally
            {
                lease?.Dispose();
            }
        }

        #endregion

        #region Private-Methods

        private RuntimeLoginProbeResult ProbeApiKey(string directory, bool lastLaunchAuthFailed)
        {
            string keyPath = Planner.ApiKeyFilePath(directory);
            bool present;
            try
            {
                Planner.Platform.EnsureNoLinks(keyPath);
                FileInfo info = new FileInfo(Planner.Platform.ToIoPath(keyPath));
                present = info.Exists && info.Length > 0;
            }
            catch (IOException ex)
            {
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, UserFacingExceptionMessage.For(ex));
            }

            if (!present)
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "No API key is stored for this login on its host. Set the key again.");
            if (lastLaunchAuthFailed)
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "The last launch with this API key failed to authenticate. Set a new key.");
            return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "API key stored on this host.");
        }

        private RuntimeLoginProbeContext BuildContext(IRuntimeLoginProbe probe, AgentRuntimeEnum runtime, string? loginId, RuntimeLoginModeEnum mode, string? directory, int timeoutSeconds)
        {
            RuntimeLoginProbeContext context = new RuntimeLoginProbeContext
            {
                LoginId = loginId,
                Runtime = runtime,
                Mode = mode,
                ConfigDirectory = directory,
                HomeDirectory = Planner.Platform.HomeDirectory,
                Platform = Planner.Platform.Platform,
                Executable = ExecutableFor(runtime) ?? probe.DefaultExecutable,
                Timeout = TimeSpan.FromSeconds(timeoutSeconds > 0 ? ClampTimeout(timeoutSeconds) : _DefaultTimeoutSeconds),
                EnvironmentLookup = _EnvironmentLookup
            };

            foreach (KeyValuePair<string, string?> entry in _EnvironmentSource()) context.Environment[entry.Key] = entry.Value;

            if (runtime == AgentRuntimeEnum.Antigravity)
            {
                AntigravityLoginPlan plan = AntigravityLoginEnvironment.Plan(mode, directory, null, _EnvironmentLookup("SSH_CONNECTION"));
                plan.ApplyTo(context.Environment);
                context.Environment[AntigravityLoginEnvironment.DisableAutoUpdateVariable] = "true";
                context.LoginArguments.AddRange(plan.ExtraArguments);
            }
            else if (mode != RuntimeLoginModeEnum.HostDefault)
            {
                RuntimeLoginLaunchPlan plan = Planner.Plan(runtime, loginId, mode, directory);
                plan.StripInherited(context.Environment);
                plan.ApplyOverrides(context.Environment);
                context.LoginArguments.AddRange(plan.ExtraArguments);
            }

            return context;
        }

        private async Task<RuntimeLoginProbeResult> RunProbeAsync(IRuntimeLoginProbe probe, RuntimeLoginProbeContext context, CancellationToken token)
        {
            bool bridge = context.Runtime == AgentRuntimeEnum.ClaudeCode && context.ConfigDirectory != null && _KeychainBridge.Enabled;
            if (!bridge) return await probe.ProbeAsync(context, Runner, token).ConfigureAwait(false);

            ClaudeKeychainLaunch launch;
            try
            {
                launch = await _KeychainBridge.BeginLaunchAsync(context.ConfigDirectory!, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, UserFacingExceptionMessage.For(ex));
            }

            try
            {
                return await probe.ProbeAsync(context, Runner, token).ConfigureAwait(false);
            }
            finally
            {
                await launch.EndAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }

        private static int ClampTimeout(int value)
        {
            if (value < 5) return 5;
            if (value > 120) return 120;
            return value;
        }

        private static Dictionary<string, string?> ProcessEnvironment()
        {
            Dictionary<string, string?> environment = new Dictionary<string, string?>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables())
            {
                string? name = entry.Key as string;
                if (!String.IsNullOrEmpty(name)) environment[name] = entry.Value as string;
            }

            return environment;
        }

        #endregion
    }
}
