namespace Armada.Core.Services.Secrets
{
    /// <summary>
    /// One value a tool server is started with: a variable of its process, or a header of its requests. Never logged or stored.
    /// </summary>
    public sealed class ToolServerSecret
    {
        /// <summary>
        /// The tool server (tls_).
        /// </summary>
        public string ToolServerId { get; init; } = "";

        /// <summary>
        /// The variable or the header.
        /// </summary>
        public string Name { get; init; } = "";

        /// <summary>
        /// Whether it is a header.
        /// </summary>
        public bool IsHeader { get; init; } = false;

        /// <summary>
        /// The value.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public string Value { get; init; } = "";
    }
}
