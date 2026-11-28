namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Claude Code: <c>claude auth status</c> with the login's CLAUDE_CONFIG_DIR, CLAUDE_SECURESTORAGE_CONFIG_DIR and
    /// ANTHROPIC_CONFIG_DIR (JSON by default; exit 1 with <c>"loggedIn": false</c> when signed out, verified on 2.1.332).
    /// The CLI reads its own credential store, including the scoped macOS Keychain item, so Armada never reads it here.
    /// <c>loggedIn: false</c> with a past <c>loginExpiresAt</c> is reported as Expired. Thread safe.
    /// </summary>
    public sealed class ClaudeLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.ClaudeCode;

        /// <inheritdoc />
        public string DefaultExecutable => "claude";

        /// <inheritdoc />
        public bool Verified => true;

        #endregion

        #region Private-Members

        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            List<string> args = new List<string>(context.LoginArguments) { "auth", "status" };
            RuntimeLoginCommandOutcome outcome = await runner.RunAsync(context.Executable, args, context.Environment, null, context.Timeout, token).ConfigureAwait(false);
            RuntimeLoginProbeResult? unfinished = RuntimeLoginProbeOutcomes.Unfinished(outcome, context);
            if (unfinished != null) return unfinished;
            return Parse(outcome, context, DateTime.UtcNow);
        }

        /// <summary>
        /// Map recorded <c>claude auth status</c> output to a result.
        /// </summary>
        /// <param name="outcome">The command outcome.</param>
        /// <param name="context">The probe context.</param>
        /// <param name="nowUtc">Current time, for expiry.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">outcome or context is null.</exception>
        public static RuntimeLoginProbeResult Parse(RuntimeLoginCommandOutcome outcome, RuntimeLoginProbeContext context, DateTime nowUtc)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (context == null) throw new ArgumentNullException(nameof(context));
            ClaudeAuthStatus? status = Deserialize(outcome.Stdout) ?? Deserialize(outcome.Stderr);
            if (status == null || status.LoggedIn == null) return RuntimeLoginProbeOutcomes.Unrecognized(context, outcome.ExitCode);

            if (status.LoggedIn.Value)
            {
                RuntimeLoginProbeResult signedIn = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn,
                    "Signed in" + (String.IsNullOrWhiteSpace(status.AuthMethod) ? "" : " (" + status.AuthMethod!.Trim() + ")") + ".");
                signedIn.AccountEmail = Clean(status.Email);
                signedIn.AccountOrganization = Clean(status.OrgName);
                signedIn.AccountPlan = Clean(status.SubscriptionType);
                signedIn.LoginExpiresUtc = status.LoginExpiresAt;
                return signedIn;
            }

            if (status.LoginExpiresAt.HasValue && status.LoginExpiresAt.Value <= nowUtc)
            {
                RuntimeLoginProbeResult expired = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Expired, "The Claude Code sign-in expired. Sign in again.");
                expired.LoginExpiresUtc = status.LoginExpiresAt;
                return expired;
            }

            return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "Claude Code is not signed in for this login. Sign in again.");
        }

        #endregion

        #region Private-Methods

        private static ClaudeAuthStatus? Deserialize(string? text)
        {
            if (String.IsNullOrWhiteSpace(text)) return null;
            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            if (start < 0 || end <= start) return null;
            try
            {
                return JsonSerializer.Deserialize<ClaudeAuthStatus>(text.Substring(start, end - start + 1), _Options);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string? Clean(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
