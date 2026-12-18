namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a mission stopped without a result or lost its landing (R17-2.2). Each cause has its own recovery allowance (R17-2.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RecoveryCauseEnum
    {
        /// <summary>
        /// The model did not answer in time: a first-response timeout, a stall with no output, or a transient provider timeout.
        /// </summary>
        [EnumMember(Value = "ModelTimeout")]
        ModelTimeout,

        /// <summary>
        /// The agent process exited or crashed without a result.
        /// </summary>
        [EnumMember(Value = "ProcessExit")]
        ProcessExit,

        /// <summary>
        /// The Admiral restarted while the stage ran or while its landing was in flight. Never the work's fault (R17-2.5).
        /// </summary>
        [EnumMember(Value = "AdmiralRestart")]
        AdmiralRestart,

        /// <summary>
        /// The host running the stage (a Harbor) went away.
        /// </summary>
        [EnumMember(Value = "HostLost")]
        HostLost,

        /// <summary>
        /// The stage finished without changes, a commit or its completion line.
        /// </summary>
        [EnumMember(Value = "NoOp")]
        NoOp,

        /// <summary>
        /// The agent behind a remote employee could not be reached, or its changed Agent Card is not accepted (AG-4.13).
        /// </summary>
        [EnumMember(Value = "RemoteUnavailable")]
        RemoteUnavailable
    }
}
