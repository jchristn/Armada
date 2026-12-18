namespace Armada.Core.Models
{
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An earlier item a triaged one repeats (AG-6.13).
    /// </summary>
    public class StageTriageDuplicate
    {
        /// <summary>
        /// The earlier item: an issue number, a link or an id.
        /// </summary>
        [JsonPropertyName("reference")]
        [Required]
        [Description("The earlier item: an issue number, a link or an id.")]
        public string Reference { get; set; } = "";

        /// <summary>
        /// Why it is the same, or null.
        /// </summary>
        [JsonPropertyName("note")]
        [Description("Why it is the same item.")]
        public string? Note { get; set; } = null;
    }
}
