namespace Test.Shared.Infrastructure.Postman
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The method and the address of a request.
    /// </summary>
    public sealed class PostmanRequest
    {
        /// <summary>
        /// HTTP method.
        /// </summary>
        [JsonPropertyName("method")]
        public string Method { get; set; } = "GET";

        /// <summary>
        /// Address.
        /// </summary>
        [JsonPropertyName("url")]
        public PostmanUrl Url { get; set; } = new PostmanUrl();
    }
}
