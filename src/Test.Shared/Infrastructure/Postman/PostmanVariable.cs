namespace Test.Shared.Infrastructure.Postman
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A collection variable.
    /// </summary>
    public sealed class PostmanVariable
    {
        /// <summary>
        /// Name.
        /// </summary>
        [JsonPropertyName("key")]
        public string Key { get; set; } = "";

        /// <summary>
        /// What it holds before anything ran.
        /// </summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; } = null;
    }
}
