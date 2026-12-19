namespace Test.Shared.Infrastructure.Postman
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The address of a request.
    /// </summary>
    public sealed class PostmanUrl
    {
        /// <summary>
        /// As it is written, with its variables.
        /// </summary>
        [JsonPropertyName("raw")]
        public string Raw { get; set; } = "";
    }
}
