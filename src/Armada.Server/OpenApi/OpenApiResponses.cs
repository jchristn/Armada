namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Descriptors of bodies that are not JSON.
    /// </summary>
    public static class OpenApiResponses
    {
        /// <summary>
        /// A text body of a given media type.
        /// </summary>
        /// <param name="description">Response description.</param>
        /// <param name="mediaType">Media type, for example text/html.</param>
        /// <returns>The descriptor.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="mediaType"/> is null or empty.</exception>
        public static OpenApiResponseMetadata Content(string description, string mediaType)
        {
            ArgumentException.ThrowIfNullOrEmpty(mediaType);
            return new OpenApiResponseMetadata
            {
                Description = description,
                Content = new Dictionary<string, OpenApiMediaTypeMetadata> { [mediaType] = new OpenApiMediaTypeMetadata { Schema = OpenApiSchemaMetadata.String() } }
            };
        }

        /// <summary>
        /// A file of a given media type.
        /// </summary>
        /// <param name="description">Response description.</param>
        /// <param name="mediaType">Media type, for example application/zip.</param>
        /// <returns>The descriptor.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="mediaType"/> is null or empty.</exception>
        public static OpenApiResponseMetadata File(string description, string mediaType)
        {
            return new OpenApiResponseMetadata { Description = description, Content = Binary(mediaType) };
        }

        /// <summary>
        /// A request body that is a file of a given media type.
        /// </summary>
        /// <param name="description">Body description.</param>
        /// <param name="mediaType">Media type, for example application/zip.</param>
        /// <returns>The descriptor.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="mediaType"/> is null or empty.</exception>
        public static OpenApiRequestBodyMetadata FileBody(string description, string mediaType)
        {
            return new OpenApiRequestBodyMetadata { Description = description, Required = true, Content = Binary(mediaType) };
        }

        private static Dictionary<string, OpenApiMediaTypeMetadata> Binary(string mediaType)
        {
            ArgumentException.ThrowIfNullOrEmpty(mediaType);
            return new Dictionary<string, OpenApiMediaTypeMetadata>
            {
                [mediaType] = new OpenApiMediaTypeMetadata { Schema = new OpenApiSchemaMetadata { Type = "string", Format = "binary" } }
            };
        }
    }
}
