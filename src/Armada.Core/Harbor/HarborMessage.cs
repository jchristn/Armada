namespace Armada.Core.Harbor
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Base type for every message exchanged over the Harbor link. Messages are JSON-polymorphic: the wire
    /// carries a "type" discriminator that selects the concrete message class on deserialization, so both
    /// sides work against typed objects rather than a JSON DOM. Correlation and trace context ride on the
    /// base so any command/response pair and any delegated work can be tied into one distributed trace.
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(HarborHandshake), "handshake")]
    [JsonDerivedType(typeof(HarborHandshakeAck), "handshakeAck")]
    [JsonDerivedType(typeof(HarborLaunchRequest), "launch")]
    [JsonDerivedType(typeof(HarborStdinRequest), "stdin")]
    [JsonDerivedType(typeof(HarborKillRequest), "kill")]
    [JsonDerivedType(typeof(HarborGitRequest), "git")]
    [JsonDerivedType(typeof(HarborStarted), "started")]
    [JsonDerivedType(typeof(HarborOutput), "output")]
    [JsonDerivedType(typeof(HarborExited), "exited")]
    [JsonDerivedType(typeof(HarborActivity), "activity")]
    [JsonDerivedType(typeof(HarborGitResult), "gitResult")]
    [JsonDerivedType(typeof(HarborHeartbeat), "heartbeat")]
    [JsonDerivedType(typeof(HarborHeartbeatAck), "heartbeatAck")]
    [JsonDerivedType(typeof(HarborJobAck), "jobAck")]
    [JsonDerivedType(typeof(HarborError), "error")]
    [JsonDerivedType(typeof(HarborDeferredLaunchRequest), "deferredLaunch")]
    [JsonDerivedType(typeof(HarborDeferredLaunchAck), "deferredLaunchAck")]
    [JsonDerivedType(typeof(HarborDockRequest), "dock")]
    [JsonDerivedType(typeof(HarborDockResult), "dockResult")]
    [JsonDerivedType(typeof(HarborFileRequest), "file")]
    [JsonDerivedType(typeof(HarborFileResult), "fileResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginSetSecretRequest), "runtimeLoginSetSecret")]
    [JsonDerivedType(typeof(HarborRuntimeLoginSetSecretResult), "runtimeLoginSetSecretResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginProbeRequest), "runtimeLoginProbe")]
    [JsonDerivedType(typeof(HarborRuntimeLoginProbeResult), "runtimeLoginProbeResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginDiscoverRequest), "runtimeLoginDiscover")]
    [JsonDerivedType(typeof(HarborRuntimeLoginDiscoverResult), "runtimeLoginDiscoverResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginSignInRequest), "runtimeLoginSignIn")]
    [JsonDerivedType(typeof(HarborRuntimeLoginSignInResult), "runtimeLoginSignInResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginImportRequest), "runtimeLoginImport")]
    [JsonDerivedType(typeof(HarborRuntimeLoginImportResult), "runtimeLoginImportResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginCleanupRequest), "runtimeLoginCleanup")]
    [JsonDerivedType(typeof(HarborRuntimeLoginCleanupResult), "runtimeLoginCleanupResult")]
    [JsonDerivedType(typeof(HarborRuntimeLoginOpenTerminalRequest), "runtimeLoginOpenTerminal")]
    [JsonDerivedType(typeof(HarborRuntimeLoginOpenTerminalResult), "runtimeLoginOpenTerminalResult")]
    [JsonDerivedType(typeof(HarborHeldSecretReport), "heldSecretReport")]
    [JsonDerivedType(typeof(HarborHeldSecretList), "heldSecretList")]
    [JsonDerivedType(typeof(HarborRegistryProbeRequest), "registryProbe")]
    [JsonDerivedType(typeof(HarborRegistryProbeResult), "registryProbeResult")]
    [JsonDerivedType(typeof(HarborReleaseRequest), "release")]
    [JsonDerivedType(typeof(HarborReleaseResult), "releaseResult")]
    [JsonDerivedType(typeof(HarborCommitCheckRequest), "commitCheck")]
    [JsonDerivedType(typeof(HarborCommitCheckResult), "commitCheckResult")]
    public abstract class HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Correlation identifier tying a response to its request, or null for unsolicited events.
        /// </summary>
        public string? CorrelationId { get; set; } = null;

        /// <summary>
        /// W3C trace context (traceparent) so delegated work joins the Admiral's trace. Null when tracing
        /// is not propagated.
        /// </summary>
        public string? TraceParent { get; set; } = null;

        /// <summary>
        /// Position of a job message (started, output, activity, exited, or a job-scoped error) in the Harbor's job outbox,
        /// or null on every other message and from a Harbor that predates the outbox. Sequences start at 1 and increase
        /// within one outbox (see <see cref="HarborHandshake.JobOutboxEpoch"/>), so the Admiral can drop a job message
        /// the Harbor replays after a reconnect when it already received it, and acknowledge what it has received
        /// (<see cref="HarborHandshakeAck.LastJobSequence"/>, <see cref="HarborHeartbeatAck.LastJobSequence"/>,
        /// <see cref="HarborJobAck.LastJobSequence"/>). An Admiral that predates the outbox ignores the field.
        /// </summary>
        public long? OutboxSequence { get; set; } = null;

        #endregion
    }
}
