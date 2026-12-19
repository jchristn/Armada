namespace Test.Shared.Infrastructure.Postman
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A folder, or a request with its scripts.
    /// </summary>
    public sealed class PostmanItem
    {
        /// <summary>
        /// Name.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        /// <summary>
        /// What the folder holds; null for a request.
        /// </summary>
        [JsonPropertyName("item")]
        public List<PostmanItem>? Items { get; set; } = null;

        /// <summary>
        /// The request, as it is written.
        /// </summary>
        [JsonPropertyName("request")]
        public object? Request { get; set; } = null;

        /// <summary>
        /// Its scripts, as they are written.
        /// </summary>
        [JsonPropertyName("event")]
        public object? Events { get; set; } = null;
    }
}
