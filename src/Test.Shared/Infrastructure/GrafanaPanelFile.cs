namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>One Grafana panel with its query targets.</summary>
    public sealed class GrafanaPanelFile
    {
        /// <summary>Panel title.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = "";

        /// <summary>Panel description shown as the info tooltip.</summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Kind of panel, such as <c>timeseries</c>, or <c>row</c> for a heading.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "";

        /// <summary>Place in the grid.</summary>
        [JsonPropertyName("gridPos")]
        public GrafanaGridFile GridPos { get; set; } = new GrafanaGridFile();

        /// <summary>Data source, or null for the default one.</summary>
        [JsonPropertyName("datasource")]
        public GrafanaDatasourceFile? Datasource { get; set; } = null;

        /// <summary>Query targets.</summary>
        [JsonPropertyName("targets")]
        public List<GrafanaTargetFile> Targets { get; set; } = new List<GrafanaTargetFile>();
    }
}
