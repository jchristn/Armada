namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The client a person acted from.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AttentionClientEnum
    {
        /// <summary>Not known.</summary>
        Unknown,

        /// <summary>The dashboard.</summary>
        Dashboard,

        /// <summary>The mobile app.</summary>
        Mobile,

        /// <summary>The terminal UI.</summary>
        Tui,

        /// <summary>The command line.</summary>
        Cli,

        /// <summary>The VS Code extension.</summary>
        VsCode,

        /// <summary>The Harbor app.</summary>
        Harbor,

        /// <summary>A program built on an SDK or on the API itself.</summary>
        Api,

        /// <summary>A coding agent, over MCP.</summary>
        Mcp
    }
}
