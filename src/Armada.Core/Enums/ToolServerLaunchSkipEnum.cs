namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Why a granted tool server was left out of a run's MCP configuration (AG-6.10).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ToolServerLaunchSkipEnum
    {
        /// <summary>
        /// The run's harness cannot take extra MCP servers per run.
        /// </summary>
        HarnessCannot,

        /// <summary>
        /// The server may not run on the host the run is on.
        /// </summary>
        WrongHost,

        /// <summary>
        /// The run is a shadow run and the server's effect class is Writes or Outward.
        /// </summary>
        ShadowRun,

        /// <summary>
        /// The server needs a secret, and secrets reach a tool server only from Phase 8 (AG-8.4).
        /// </summary>
        NeedsSecret
    }
}
