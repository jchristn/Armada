namespace Armada.Server.A2A
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The metadata of a refused task's status: Armada's error code (AG-0.29). An error carries it in <see cref="A2AErrorInfo"/>.
    /// </summary>
    public sealed class A2AErrorData
    {
        /// <summary>
        /// Armada's error code, such as NotFound, Frozen or AuthorityRequired.
        /// </summary>
        [JsonPropertyName("armadaCode")]
        public string ArmadaCode { get; set; } = "";
    }
}
