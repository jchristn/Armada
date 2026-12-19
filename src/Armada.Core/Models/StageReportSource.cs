namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One source of a Research report (AG-6.13).
    /// </summary>
    public class StageReportSource
    {
        /// <summary>
        /// What the source is.
        /// </summary>
        [JsonPropertyName("title")]
        [Required]
        [Description("What the source is, for example a page title or a document name.")]
        public string Title { get; set; } = "";

        /// <summary>
        /// Its link: an http or https address.
        /// </summary>
        [JsonPropertyName("url")]
        [Required]
        [Description("The source's http or https address.")]
        public string Url { get; set; } = "";

        /// <summary>
        /// What the report takes from it, or null.
        /// </summary>
        [JsonPropertyName("note")]
        [Description("What the report takes from this source.")]
        public string? Note { get; set; } = null;
    }
}
