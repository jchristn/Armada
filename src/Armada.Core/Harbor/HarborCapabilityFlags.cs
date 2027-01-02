namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Names of the capability flags a Harbor advertises in its handshake for API captain behaviors that run on the
    /// Harbor, and the check an Admiral uses before relying on one. A Harbor that does not advertise a flag runs the
    /// earlier behavior; the Admiral falls back to it and reports "Harbor update recommended" when a flag this build
    /// expects is missing.
    /// </summary>
    public static class HarborCapabilityFlags
    {
        #region Public-Members

        /// <summary>Streams API captain responses (idle and first-response deadlines). Advertised since 1.4.0.</summary>
        public const string InferenceStreaming = HarborProtocol.InferenceStreamingCapability;

        /// <summary>Honors the native submit tool for a stage's structured output (ARMADA_SUBMIT_TOOL, RS-6.3).</summary>
        public const string SubmitTool = "api-submit-tool-v1";

        /// <summary>Limits the scoped MCP tools to the employee's scope (ARMADA_MCP_TOOL_SCOPE, RS-6.13).</summary>
        public const string ToolScope = "api-tool-scope-v1";

        /// <summary>Treats a missing completion line as incomplete (ARMADA_REQUIRES_COMPLETION_LINE, RS-6.6).</summary>
        public const string CompletionLine = "api-completion-line-v1";

        /// <summary>
        /// CLI runtimes clean their final message on the Harbor: OpenCode's JSON final message and stdout error events,
        /// no <c>--dir</c> flag for OpenCode 2, and reasoning stripped from CLI final messages (RS-7.12).
        /// </summary>
        public const string CliFinalMessageHygiene = "cli-final-message-hygiene-v1";

        /// <summary>Recovers tool calls a model wrote as text (RS-7.2).</summary>
        public const string TextToolCallRecovery = "api-text-tool-call-recovery-v1";

        /// <summary>Corrects instead of resending a request that failed on a malformed tool call (RS-7.3, RS-7.17).</summary>
        public const string MalformedCallRetry = "api-malformed-call-retry-v1";

        /// <summary>Stops repeated identical tool calls (RS-7.5).</summary>
        public const string RepetitionGuard = "api-repetition-guard-v1";

        /// <summary>Strips reasoning from the final message and history (RS-7.6).</summary>
        public const string ReasoningHygiene = "api-reasoning-hygiene-v1";

        /// <summary>Scales tool output limits to the context window (RS-7.9).</summary>
        public const string ToolLimitsScaled = "api-tool-limits-scaled-v1";

        /// <summary>Keeps a file's byte order mark and line endings on edits and writes (RS-7.14).</summary>
        public const string EditEncodingPreserve = "api-edit-encoding-preserve-v1";

        /// <summary>Rejects edits and writes whose text carries read_file line-number prefixes (RS-7.15).</summary>
        public const string EditLinePrefixGuard = "api-edit-line-prefix-guard-v1";

        /// <summary>Discovers a model's served context window on the Harbor (RS-7.8).</summary>
        public const string ContextDiscovery = "api-context-discovery-v1";

        /// <summary>Warms the model before the first turn (RS-7.16).</summary>
        public const string ModelWarmup = "api-model-warmup-v1";

        /// <summary>
        /// Applies runtime logins on the Harbor (1.6.0): honors <see cref="HarborLaunchRequest.LoginId"/>,
        /// <see cref="HarborLaunchRequest.LoginMode"/> and <see cref="HarborLaunchRequest.LoginConfigDirectory"/> by resolving
        /// the login directory on the Harbor host and launching the harness against it, and accepts the
        /// <c>runtimeLoginSetSecret</c> message. An Admiral never routes a bound captain to a Harbor without it.
        /// </summary>
        public const string RuntimeLogins = "runtime-logins";

        /// <summary>
        /// Opens a terminal on the Harbor's desktop running a login's sign-in command (1.6.0): accepts the
        /// <c>runtimeLoginOpenTerminal</c> message. Advertised only by a Harbor that has a desktop session and a terminal
        /// launcher, so it is not in <see cref="Advertised"/> (a headless Harbor is current without it). A login's sign-in
        /// guidance reports <c>CanOpenTerminal</c> only when its Harbor advertises this flag.
        /// </summary>
        public const string RuntimeLoginTerminal = "runtime-login-terminal";

        /// <summary>
        /// Handing a run its granted secrets (AG-8.5, AG-8.7): the values the Admiral sent and those this host holds, as variables
        /// or files, removed from everything the Harbor sends back. Without it no secret goes to the Harbor.
        /// </summary>
        public const string SecretDelivery = "secret-delivery-v1";

        /// <summary>
        /// Holds secrets on its own computer and reports them without their values (2.0.0).
        /// </summary>
        public const string HeldSecrets = "held-secrets-v1";

        /// <summary>
        /// Starts a run with the tool servers of its employee (AG-6.28): writes them into the run's own MCP configuration on this
        /// host and fills in their secrets there. Without it the Admiral leaves them out of the run.
        /// </summary>
        public const string ToolServers = "tool-servers-v1";

        /// <summary>
        /// The Harbor asks a package registry with a key that only it can read, and answers without the key (AG-8.22).
        /// </summary>
        public const string RegistryProbe = "registry-probe-v1";

        /// <summary>
        /// The Harbor previews, builds and publishes a release, with a key that only it can read, and begins each push once (AG-8.22).
        /// </summary>
        public const string ReleasePublish = "release-publish-v1";

        /// <summary>
        /// The Harbor looks through commits for the values of secrets before they are pushed, and answers without any value (AG-11.4).
        /// </summary>
        public const string CommitCheck = "commit-check-v1";

        /// <summary>
        /// The Harbor takes <see cref="HarborJobAck"/>, so without heartbeats it also keeps its job messages until the Admiral
        /// confirms them. A Harbor that runs jobs advertises it. It is not in <see cref="All"/> or <see cref="Advertised"/>: with
        /// heartbeats on nothing is missing without it, so an older Harbor is not told to update because of it.
        /// </summary>
        public const string JobAck = "job-ack-v1";

        /// <summary>
        /// Every flag the Harbor app lists as a feature, whether or not this build implements it yet: all flags this class
        /// declares except <see cref="JobAck"/>.
        /// </summary>
        public static IReadOnlyList<string> All { get; } = new List<string>
        {
            InferenceStreaming, SubmitTool, ToolScope, CompletionLine, CliFinalMessageHygiene, TextToolCallRecovery, MalformedCallRetry,
            RepetitionGuard, ReasoningHygiene, ToolLimitsScaled, EditEncodingPreserve, EditLinePrefixGuard, ContextDiscovery, ModelWarmup,
            RuntimeLogins, RuntimeLoginTerminal, SecretDelivery, HeldSecrets, ToolServers, RegistryProbe, ReleasePublish, CommitCheck
        };

        /// <summary>
        /// The flags this build's Harbor advertises when it runs jobs, which is also the set this build's Admiral expects:
        /// a Harbor missing one of them gets "Harbor update recommended". Add a flag here when its behavior ships.
        /// </summary>
        public static IReadOnlyList<string> Advertised { get; } = new List<string>
        {
            SubmitTool, ToolScope, CompletionLine, CliFinalMessageHygiene, TextToolCallRecovery, RepetitionGuard, ToolLimitsScaled, EditEncodingPreserve,
            EditLinePrefixGuard, ContextDiscovery, MalformedCallRetry, ReasoningHygiene, ModelWarmup, RuntimeLogins, SecretDelivery, HeldSecrets, ToolServers, RegistryProbe, ReleasePublish, CommitCheck
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a capability list advertises a flag as available.
        /// </summary>
        /// <param name="capabilities">The Harbor's advertised capabilities; null advertises nothing.</param>
        /// <param name="flag">Flag name.</param>
        /// <returns>True when the flag is present and available.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="flag"/> is null or empty.</exception>
        public static bool Supports(IEnumerable<HarborCapability>? capabilities, string flag)
        {
            if (String.IsNullOrWhiteSpace(flag)) throw new ArgumentNullException(nameof(flag));
            if (capabilities == null) return false;
            foreach (HarborCapability capability in capabilities)
                if (capability != null && capability.Available && String.Equals(capability.Name, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// The expected flags (<see cref="Advertised"/>) a capability list does not advertise, in declaration order.
        /// </summary>
        /// <param name="capabilities">The Harbor's advertised capabilities; null advertises nothing.</param>
        /// <returns>Missing flag names; empty when the Harbor is current.</returns>
        public static List<string> Missing(IEnumerable<HarborCapability>? capabilities)
        {
            List<string> missing = new List<string>();
            foreach (string flag in Advertised)
                if (!Supports(capabilities, flag)) missing.Add(flag);
            return missing;
        }

        /// <summary>
        /// Add every <see cref="Advertised"/> flag a capability list does not already carry.
        /// </summary>
        /// <param name="capabilities">The list a Harbor is about to advertise.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="capabilities"/> is null.</exception>
        public static void AddAdvertised(List<HarborCapability> capabilities)
        {
            if (capabilities == null) throw new ArgumentNullException(nameof(capabilities));
            foreach (string flag in Advertised)
                if (!capabilities.Exists(c => c != null && String.Equals(c.Name, flag, StringComparison.OrdinalIgnoreCase)))
                    capabilities.Add(new HarborCapability { Name = flag, Available = true });
        }

        #endregion
    }
}
