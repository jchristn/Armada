namespace Armada.Onboarding
{
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// JSON options shared by the onboarding service: PascalCase names (as the Admiral), enums as strings, case-insensitive reads.
    /// </summary>
    public static class OnboardingJson
    {
        /// <summary>
        /// Options for API bodies and stored JSON.
        /// </summary>
        public static JsonSerializerOptions Options { get; } = Create(false);

        /// <summary>
        /// Indented options for the settings file.
        /// </summary>
        public static JsonSerializerOptions Indented { get; } = Create(true);

        /// <summary>
        /// Serialize a value.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>JSON text.</returns>
        public static string Serialize(object? value)
        {
            return JsonSerializer.Serialize(value, Options);
        }

        /// <summary>
        /// Deserialize a value; null for empty text.
        /// </summary>
        /// <typeparam name="T">Type.</typeparam>
        /// <param name="json">JSON text.</param>
        /// <returns>Instance or default.</returns>
        /// <exception cref="JsonException">The text is not valid JSON for the type.</exception>
        public static T? Deserialize<T>(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return default;
            return JsonSerializer.Deserialize<T>(json, Options);
        }

        private static JsonSerializerOptions Create(bool indented)
        {
            JsonSerializerOptions options = new JsonSerializerOptions();
            options.PropertyNameCaseInsensitive = true;
            options.WriteIndented = indented;
            options.NumberHandling = JsonNumberHandling.AllowReadingFromString;
            options.Converters.Add(new JsonStringEnumConverter());
            return options;
        }
    }
}
