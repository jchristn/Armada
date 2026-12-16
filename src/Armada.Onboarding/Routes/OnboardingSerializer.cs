namespace Armada.Onboarding.Routes
{
    using System.Text.Json;
    using WatsonWebserver.Core;

    /// <summary>
    /// JSON for every route: PascalCase, enums as strings, nulls written.
    /// </summary>
    public class OnboardingSerializer : ISerializationHelper
    {
        /// <summary>
        /// Deserialize.
        /// </summary>
        /// <typeparam name="T">Type.</typeparam>
        /// <param name="json">JSON.</param>
        /// <returns>Instance.</returns>
        /// <exception cref="System.Text.Json.JsonException">The JSON is not valid.</exception>
        public T DeserializeJson<T>(string json)
        {
            return OnboardingJson.Deserialize<T>(json)!;
        }

        /// <summary>
        /// Serialize.
        /// </summary>
        /// <param name="obj">Object.</param>
        /// <param name="pretty">Indent.</param>
        /// <returns>JSON.</returns>
        public string SerializeJson(object obj, bool pretty = true)
        {
            if (obj == null) return "null";
            return pretty ? JsonSerializer.Serialize(obj, OnboardingJson.Indented) : OnboardingJson.Serialize(obj);
        }
    }
}
