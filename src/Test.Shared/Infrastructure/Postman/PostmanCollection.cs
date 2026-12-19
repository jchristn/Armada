namespace Test.Shared.Infrastructure.Postman
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The parts of a Postman collection that the tests read.
    /// </summary>
    public sealed class PostmanCollection
    {
        /// <summary>
        /// Its folders.
        /// </summary>
        [JsonPropertyName("item")]
        public List<PostmanItem> Items { get; set; } = new List<PostmanItem>();

        /// <summary>
        /// Its variables.
        /// </summary>
        [JsonPropertyName("variable")]
        public List<PostmanVariable> Variables { get; set; } = new List<PostmanVariable>();
    }
}
