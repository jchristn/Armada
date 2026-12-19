namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a button of Armada's cards sends back.
    /// </summary>
    internal sealed class TeamsClick
    {
        /// <summary>The click.</summary>
        [JsonPropertyName("armadaClick")]
        public string? Click { get; set; } = null;
    }
}
