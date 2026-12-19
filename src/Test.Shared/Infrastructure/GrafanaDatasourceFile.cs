namespace Test.Shared.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>The data source a panel reads.</summary>
    public sealed class GrafanaDatasourceFile
    {
        /// <summary>Uid of a provisioned data source.</summary>
        [JsonPropertyName("uid")]
        public string? Uid { get; set; } = null;
    }
}
