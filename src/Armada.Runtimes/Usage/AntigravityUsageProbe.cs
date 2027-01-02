namespace Armada.Runtimes.Usage
{
    using System;
    using System.Collections;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Runtimes.Logins;

    /// <summary>
    /// Antigravity account limits through <c>agy usage --json</c> (verified on <c>agy</c> 1.6.7, see PROBE_INTERFACES.md): a
    /// five-hour and a weekly limit for each model group, without a model turn. The command runs on the credential host, from an
    /// argument list, with closed stdin, a time limit, an output cap and process-tree cleanup, and never attaches to or starts
    /// the shared <c>agy</c> server.
    /// <para>
    /// A login with its own directory is read with the arguments and environment its captains launch with, and only when the
    /// directory holds a sign-in and this <c>agy</c> is proven to keep a profile apart from the host account: without that,
    /// <c>agy</c> answers an empty profile with the host account's numbers from the shared keyring. No directory is created for
    /// a login, and neither output nor a path is put in a result. Thread safe.
    /// </para>
    /// </summary>
    public class AntigravityUsageProbe : IUsageProbe
    {
        #region Public-Members

        /// <summary>
        /// Most characters accepted from the command.
        /// </summary>
        public const int MaximumOutputCharacters = 64 * 1024;

        /// <summary>
        /// First <c>agy</c> version with the <c>usage</c> command (its changelog).
        /// </summary>
        public static readonly Version MinimumVersion = new Version(1, 5, 22);

        /// <summary>
        /// First <c>agy</c> version with a shared server and the <c>--no-server</c> flag (its changelog). Older versions refuse
        /// the flag.
        /// </summary>
        public static readonly Version SharedServerVersion = new Version(1, 6, 0);

        #endregion

        #region Private-Members

        internal const string NoQuotaWindows = "NoQuotaWindows";
        private const string _ApiKeyMode = "ApiKeyMode";
        private const string _NotInstalled = "RuntimeNotInstalled";
        private const string _VersionUnsupported = "RuntimeVersionUnsupported";

        private readonly UsageAccountResolver _Accounts;
        private readonly string _Executable;
        private readonly Func<DateTime> _Clock;
        private readonly AntigravityCompatibilityProbe? _Compatibility;
        private readonly RuntimeLoginCommandRunner _Runner = new RuntimeLoginCommandRunner { MaxOutputCharacters = MaximumOutputCharacters + 1 };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="accounts">Host-local account resolver that derives the opaque account key.</param>
        /// <param name="executable">Antigravity executable; defaults to <c>agy</c> on PATH.</param>
        /// <param name="compatibility">Account isolation check; defaults to the one captain launches use on this host.</param>
        /// <param name="clock">Optional UTC clock seam for tests.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="accounts"/> is null.</exception>
        public AntigravityUsageProbe(UsageAccountResolver accounts, string? executable = null, AntigravityCompatibilityProbe? compatibility = null, Func<DateTime>? clock = null)
        {
            _Accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _Executable = String.IsNullOrWhiteSpace(executable) ? "agy" : executable.Trim();
            _Compatibility = compatibility;
            _Clock = clock ?? (() => DateTime.UtcNow);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The text a user is shown for an Unsupported result of this probe. It is fixed Armada text, so a view can show it
        /// without the stored diagnostic excerpt.
        /// </summary>
        /// <param name="errorCode">Error code of the result.</param>
        /// <returns>The reason with the next action, or null for a code this probe does not use.</returns>
        public static string? UnsupportedReason(string? errorCode)
        {
            switch (errorCode)
            {
                case _ApiKeyMode: return "An API-key login has no subscription windows; its usage is reported as token and cost totals";
                case _NotInstalled: return "The agy CLI is not installed or not on PATH on this host";
                case _VersionUnsupported: return "agy on this host has no usable usage command; install agy " + MinimumVersion + " or later (agy update), then capture again";
                case NoQuotaWindows: return "The account's plan reports no five-hour or weekly limit that this version of Armada knows";
                default: return null;
            }
        }

        /// <inheritdoc />
        public async Task<UsageProbeResult> CaptureAsync(UsageProbeHost host, CancellationToken token = default)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            UsageProbeResult result = await ReadAsync(host, token).ConfigureAwait(false);
            return UsageQuotaParsers.AntigravityResult(result, _Clock());
        }

        #endregion

        #region Private-Methods

        private async Task<UsageProbeResult> ReadAsync(UsageProbeHost host, CancellationToken token)
        {
            if (host.LoginId != null && host.LoginMode == RuntimeLoginModeEnum.ApiKey)
                return Unsupported(_ApiKeyMode);

            // A captain without a login, or on the host default login, runs with the host's own profile: nothing is planned.
            bool ownDirectory = host.LoginId != null && host.LoginMode != RuntimeLoginModeEnum.HostDefault;
            RuntimeLoginLaunchPlan plan = new RuntimeLoginLaunchPlan();
            if (ownDirectory)
            {
                UsageProbeResult? missing = PlanLogin(host, out plan);
                if (missing != null) return missing;
            }

            Dictionary<string, string?> environment = new Dictionary<string, string?>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
            foreach (DictionaryEntry entry in Environment.GetEnvironmentVariables()) environment[(string)entry.Key] = entry.Value as string;
            plan.StripInherited(environment);
            plan.ApplyOverrides(environment);
            environment[AntigravityLoginEnvironment.DisableAutoUpdateVariable] = "true";

            HarnessLaunchGuard.Check(_Executable);
            TimeSpan timeout = TimeSpan.FromSeconds(host.TimeoutSeconds);
            RuntimeLoginCommandOutcome versionRun = await _Runner.RunAsync(_Executable, new[] { "--version" }, environment, null, timeout, token).ConfigureAwait(false);
            if (versionRun.NotStarted) return Unsupported(_NotInstalled);
            if (versionRun.TimedOut) return TimedOut();
            Version? version = versionRun.ExitCode == 0 ? AntigravityCompatibilityProbe.TryParseVersion(versionRun.Stdout) : null;
            if (version != null && version < MinimumVersion) return TooOld(host);

            if (ownDirectory && plan.RequiresAccountIsolation)
            {
                string command = _Runner.Resolver.ResolveForLaunch(_Executable).FileName;
                AntigravityCompatibilityReport report = await (_Compatibility ?? RuntimeLoginHost.AntigravityProbe).CheckAsync(command, environment, true, token).ConfigureAwait(false);
                if (!report.CanLaunch)
                    return UsageProbeResult.Failed("AccountIsolationUnavailable", "the installed agy did not prove that it keeps this login apart from the host account, so its limits were not read");
            }

            List<string> arguments = new List<string>(plan.ExtraArguments);
            // An unreadable version is taken for a current one.
            if (version == null || version >= SharedServerVersion) arguments.Add("--no-server");
            arguments.Add("usage");
            arguments.Add("--json");
            RuntimeLoginCommandOutcome outcome = await _Runner.RunAsync(_Executable, arguments, environment, null, timeout, token).ConfigureAwait(false);
            if (outcome.NotStarted) return Unsupported(_NotInstalled);
            if (outcome.TimedOut) return TimedOut();
            if (outcome.ExitCode != 0) return Classify(outcome, host);
            if (outcome.Stdout.Length > MaximumOutputCharacters) return UsageProbeResult.Failed("OversizeOutput", "agy usage wrote more than the accepted output");

            UsageProbeResult result = UsageQuotaParsers.Antigravity(outcome.Stdout, _Clock());
            if (result.Status == UsageSnapshotStatusEnum.Ok) result.AccountKey = AccountKey(host);
            return result;
        }

        // agy names no account, so the login (or this host's own profile) is the identity; the key is an HMAC made here.
        private string? AccountKey(UsageProbeHost host)
        {
            return _Accounts.DeriveAccountKey(host.TenantId, host.Runtime, host.LoginId == null ? "host-profile" : "login:" + host.LoginId, host.LoginId);
        }

        // Null when the login can be read. Runs nothing and writes nothing.
        private static UsageProbeResult? PlanLogin(UsageProbeHost host, out RuntimeLoginLaunchPlan plan)
        {
            plan = new RuntimeLoginLaunchPlan();
            string? directory = RuntimeLoginDirectory.Resolve(host.ConfigDirectory);
            if (directory == null)
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login has no config directory on its host yet; sign in first");
            if (!Directory.Exists(directory))
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login directory was not found on its host (directory not found); sign in again or restore it");
            if (!File.Exists(Path.Combine(directory, AntigravityLoginEnvironment.TokenFileRelativePath)))
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login's directory holds no Antigravity sign-in; sign in with the login's sign-in command");
            try
            {
                plan = RuntimeLoginHost.Planner.Plan(AgentRuntimeEnum.Antigravity, host.LoginId, RuntimeLoginModeEnum.ConfigDirectory, directory);
                return null;
            }
            catch (RuntimeLoginUnavailableException)
            {
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "the login's directory cannot be used on this host; verify the login");
            }
        }

        private UsageProbeResult Classify(RuntimeLoginCommandOutcome outcome, UsageProbeHost host)
        {
            string text = outcome.Stderr + "\n" + outcome.Stdout;
            if (Mentions(text, "sign in") || Mentions(text, "authentication required"))
                return UsageProbeResult.AuthMissing("CredentialUnavailable", "agy is not signed in for this login; sign in again");
            // What agy answers to a subcommand or a flag it does not have.
            if (Mentions(text, "unexpected argument") || Mentions(text, "unknown command") || Mentions(text, "provided but not defined")) return TooOld(host);
            return UsageProbeResult.Failed("CommandFailed", "agy usage exited with code " + outcome.ExitCode);
        }

        private static UsageProbeResult Unsupported(string errorCode)
        {
            return UsageProbeResult.Unsupported(errorCode, UnsupportedReason(errorCode)!);
        }

        // Carries the account key: a capture without one has no latest view until an earlier one succeeded, so a host whose agy
        // was always too old would never be told to update it.
        private UsageProbeResult TooOld(UsageProbeHost host)
        {
            UsageProbeResult result = Unsupported(_VersionUnsupported);
            result.AccountKey = AccountKey(host);
            return result;
        }

        private static UsageProbeResult TimedOut()
        {
            return UsageProbeResult.Failed("ProbeTimeout", "agy did not answer within the probe time limit");
        }

        private static bool Mentions(string text, string phrase)
        {
            return text.Contains(phrase, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
