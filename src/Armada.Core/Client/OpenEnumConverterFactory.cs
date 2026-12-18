namespace Armada.Core.Client
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Reads and writes enums by name, as <see cref="JsonStringEnumConverter"/> does, but a name this build does not know
    /// does not fail the whole response: a client is often older than the server it reads. See
    /// <see cref="OpenEnumNames{TEnum}"/> for what such a name reads as. For client options only; the server refuses an
    /// unknown name. Thread-safe.
    /// </summary>
    public class OpenEnumConverterFactory : JsonConverterFactory
    {
        #region Public-Methods

        /// <inheritdoc />
        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert != null && typeToConvert.IsEnum;
        }

        /// <inheritdoc />
        public override JsonConverter? CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            return (JsonConverter?)Activator.CreateInstance(typeof(OpenEnumConverter<>).MakeGenericType(typeToConvert));
        }

        #endregion
    }
}
