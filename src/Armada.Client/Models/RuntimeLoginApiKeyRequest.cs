namespace Armada.Client.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Body of <c>PUT /api/v1/runtime-logins/{id}/api-key</c>: the new key, written on the login's host and never
    /// returned or kept in request history. Not thread safe.
    /// </summary>
    public class RuntimeLoginApiKeyRequest
    {
        #region Public-Members

        /// <summary>
        /// The API key.
        /// </summary>
        [JsonPropertyName("apiKey")]
        public string ApiKey { get; set; } = "";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RuntimeLoginApiKeyRequest()
        {
        }

        #endregion
    }
}
