namespace Test.Shared.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>Where a panel of a Grafana dashboard lies.</summary>
    public sealed class GrafanaGridFile
    {
        /// <summary>Height.</summary>
        [JsonPropertyName("h")]
        public int H { get; set; } = 0;

        /// <summary>Width, of 24.</summary>
        [JsonPropertyName("w")]
        public int W { get; set; } = 0;

        /// <summary>Column.</summary>
        [JsonPropertyName("x")]
        public int X { get; set; } = 0;

        /// <summary>Row.</summary>
        [JsonPropertyName("y")]
        public int Y { get; set; } = 0;
    }
}
