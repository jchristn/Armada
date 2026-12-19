namespace Armada.Tui.Screens.Workspaces
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How the terminal shows the content of an artifact.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ArtifactViewEnum
    {
        /// <summary>
        /// Formatted Markdown, without HTML.
        /// </summary>
        Markdown,

        /// <summary>
        /// Indented JSON.
        /// </summary>
        Json,

        /// <summary>
        /// Rows and columns.
        /// </summary>
        Table,

        /// <summary>
        /// Plain text.
        /// </summary>
        Text,

        /// <summary>
        /// A file only another program opens.
        /// </summary>
        None
    }
}
