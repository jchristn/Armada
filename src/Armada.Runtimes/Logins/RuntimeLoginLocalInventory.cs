namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The logins of this host for the Harbor app's Logins view and tray warning (ML-10.2): discovery on this host (each
    /// installed harness's default location and the directories under the managed root, each probed), joined with the
    /// Admiral's records of the logins it tracks on this Harbor; a tracked login that discovery did not find is probed here
    /// by itself. Nothing is created, moved or signed in. Thread safe once configured.
    /// </summary>
    public class RuntimeLoginLocalInventory
    {
        #region Public-Members

        /// <summary>
        /// The host operations (discovery and prober).
        /// </summary>
        public RuntimeLoginHostOperations Operations { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="operations">The host operations.</param>
        /// <exception cref="ArgumentNullException">operations is null.</exception>
        public RuntimeLoginLocalInventory(RuntimeLoginHostOperations operations)
        {
            Operations = operations ?? throw new ArgumentNullException(nameof(operations));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Discover and probe this host's logins and join the Admiral's records.
        /// </summary>
        /// <param name="managedRoot">The managed root as configured, or null for the platform's.</param>
        /// <param name="tracked">The Admiral's logins hosted on this Harbor, or null when the Admiral's view is unavailable.</param>
        /// <param name="timeoutSeconds">Deadline per status command, or 0 for the prober's default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The entries, ordered by harness, host default first.</returns>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<List<RuntimeLoginLocalEntry>> ScanAsync(string? managedRoot, List<RuntimeLogin>? tracked, int timeoutSeconds = 0, CancellationToken token = default)
        {
            List<RuntimeLoginCandidate> candidates = await Operations.Discovery.DiscoverAsync(managedRoot, timeoutSeconds, token).ConfigureAwait(false);
            List<RuntimeLoginLocalEntry> entries = Merge(candidates, tracked ?? new List<RuntimeLogin>(), Operations.Planner.Platform);
            foreach (RuntimeLoginLocalEntry entry in entries)
            {
                token.ThrowIfCancellationRequested();
                if (entry.LocalStatus.HasValue || !entry.IsTracked) continue;
                await ProbeAsync(entry, timeoutSeconds, token).ConfigureAwait(false);
            }

            return entries;
        }

        /// <summary>
        /// Probe one entry on this host and record what was observed on it.
        /// </summary>
        /// <param name="entry">The entry.</param>
        /// <param name="timeoutSeconds">Deadline, or 0 for the prober's default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">entry is null.</exception>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task ProbeAsync(RuntimeLoginLocalEntry entry, int timeoutSeconds = 0, CancellationToken token = default)
        {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
            RuntimeLoginProbeResult result = await Operations.Prober.ProbeAsync(entry.Runtime, entry.LoginId, entry.Mode, entry.ConfigDirectory, false, timeoutSeconds, token).ConfigureAwait(false);
            entry.LocalStatus = result.Status;
            entry.LocalStatusDetail = result.StatusDetail;
            if (!String.IsNullOrWhiteSpace(result.AccountEmail)) entry.AccountEmail = result.AccountEmail;
            if (!String.IsNullOrWhiteSpace(result.AccountPlan)) entry.AccountPlan = result.AccountPlan;
            entry.ProbedUtc = DateTime.UtcNow;
        }

        /// <summary>
        /// Join discovery candidates with the Admiral's records. A record matches a candidate of the same harness when both
        /// are host default logins, or when both name the same directory under this host's case rules.
        /// </summary>
        /// <param name="candidates">Discovery candidates on this host.</param>
        /// <param name="tracked">The Admiral's logins hosted on this Harbor.</param>
        /// <param name="platform">This host's platform.</param>
        /// <returns>The entries, ordered by harness, host default first, then by label.</returns>
        /// <exception cref="ArgumentNullException">A value is null.</exception>
        public static List<RuntimeLoginLocalEntry> Merge(List<RuntimeLoginCandidate> candidates, List<RuntimeLogin> tracked, IRuntimeLoginPlatform platform)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (tracked == null) throw new ArgumentNullException(nameof(tracked));
            if (platform == null) throw new ArgumentNullException(nameof(platform));

            List<RuntimeLoginLocalEntry> entries = new List<RuntimeLoginLocalEntry>();
            foreach (RuntimeLoginCandidate candidate in candidates)
            {
                if (candidate == null) continue;
                entries.Add(new RuntimeLoginLocalEntry
                {
                    Runtime = candidate.Runtime,
                    Mode = candidate.Mode,
                    ConfigDirectory = candidate.Mode == RuntimeLoginModeEnum.HostDefault ? null : candidate.ConfigDirectory,
                    LocalStatus = candidate.Status,
                    AccountEmail = candidate.AccountEmail,
                    AccountPlan = candidate.AccountPlan,
                    ProbedUtc = candidate.ProbedUtc
                });
            }

            foreach (RuntimeLogin login in tracked)
            {
                if (login == null) continue;
                string? directory = login.Mode == RuntimeLoginModeEnum.HostDefault ? null : Resolve(platform, login.ConfigDirectory);
                RuntimeLoginLocalEntry? match = null;
                foreach (RuntimeLoginLocalEntry entry in entries)
                {
                    if (entry.IsTracked || entry.Runtime != login.Runtime) continue;
                    bool hostDefault = entry.Mode == RuntimeLoginModeEnum.HostDefault;
                    if (hostDefault != (login.Mode == RuntimeLoginModeEnum.HostDefault)) continue;
                    if (hostDefault || (directory != null && platform.PathsEqual(entry.ConfigDirectory, directory)))
                    {
                        match = entry;
                        break;
                    }
                }

                if (match == null)
                {
                    match = new RuntimeLoginLocalEntry { Runtime = login.Runtime, ConfigDirectory = directory ?? login.ConfigDirectory };
                    entries.Add(match);
                }

                match.Mode = login.Mode;
                match.LoginId = login.Id;
                match.Name = login.Name;
                match.Active = login.Active;
                match.AdmiralStatus = login.Status;
                match.AdmiralStatusDetail = login.StatusDetail;
                if (String.IsNullOrWhiteSpace(match.AccountEmail)) match.AccountEmail = login.AccountEmail;
                if (String.IsNullOrWhiteSpace(match.AccountPlan)) match.AccountPlan = login.AccountPlan;
            }

            entries.Sort(Compare);
            return entries;
        }

        /// <summary>
        /// The tray warning for logins that must be signed in again, or null when none must. Only logins Armada uses count
        /// (see <see cref="RuntimeLoginLocalEntry.WarnsWhenSignedOut"/>).
        /// </summary>
        /// <param name="entries">The entries.</param>
        /// <returns>One line, or null.</returns>
        /// <exception cref="ArgumentNullException">entries is null.</exception>
        public static string? SignedOutWarning(List<RuntimeLoginLocalEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            List<RuntimeLoginLocalEntry> signedOut = entries.FindAll(e => e != null && e.NeedsSignIn && e.WarnsWhenSignedOut);
            if (signedOut.Count == 0) return null;
            if (signedOut.Count == 1) return RuntimeName(signedOut[0].Runtime) + " login " + signedOut[0].Label + " is signed out";
            return signedOut.Count + " logins are signed out";
        }

        /// <summary>
        /// The product name of a runtime that arrives as text, or the text itself for one this version does not know.
        /// </summary>
        /// <param name="runtime">The runtime, or null.</param>
        /// <returns>The name.</returns>
        public static string RuntimeNameOf(string? runtime)
        {
            return Enum.TryParse(runtime, out AgentRuntimeEnum known) && Enum.IsDefined(known) ? RuntimeName(known) : runtime ?? String.Empty;
        }

        /// <summary>
        /// The product name of a harness, as operators know it.
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <returns>The name.</returns>
        public static string RuntimeName(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode: return "Claude Code";
                case AgentRuntimeEnum.OpenCode: return "OpenCode";
                case AgentRuntimeEnum.ApiEndpoint: return "API Endpoint";
                case AgentRuntimeEnum.Pi: return "pi";
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.Custom:
                case AgentRuntimeEnum.Antigravity:
                default:
                    return runtime.ToString();
            }
        }

        #endregion

        #region Private-Methods

        private static string? Resolve(IRuntimeLoginPlatform platform, string? directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) return null;
            try
            {
                return platform.ResolveDirectory(directory!);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static int Compare(RuntimeLoginLocalEntry a, RuntimeLoginLocalEntry b)
        {
            int byRuntime = String.Compare(RuntimeName(a.Runtime), RuntimeName(b.Runtime), StringComparison.Ordinal);
            if (byRuntime != 0) return byRuntime;
            bool aDefault = a.Mode == RuntimeLoginModeEnum.HostDefault;
            bool bDefault = b.Mode == RuntimeLoginModeEnum.HostDefault;
            if (aDefault != bDefault) return aDefault ? -1 : 1;
            return String.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
