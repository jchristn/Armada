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

        /// <summary>
        /// A multipart/form-data body: one file part and optional text fields.
        /// </summary>
        /// <param name="description">Body description.</param>
        /// <param name="filePart">Name of the file part.</param>
        /// <param name="fields">Names of the optional text fields.</param>
        /// <returns>The descriptor.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="filePart"/> is null or empty.</exception>
        public static OpenApiRequestBodyMetadata FileForm(string description, string filePart, params string[] fields)
        {
            ArgumentException.ThrowIfNullOrEmpty(filePart);
            Dictionary<string, OpenApiSchemaMetadata> properties = new Dictionary<string, OpenApiSchemaMetadata>
            {
                [filePart] = new OpenApiSchemaMetadata { Type = "string", Format = "binary" }
            };
            foreach (string field in fields ?? Array.Empty<string>()) properties[field] = OpenApiSchemaMetadata.String();
            return new OpenApiRequestBodyMetadata
            {
                Description = description,
                Required = true,
                Content = new Dictionary<string, OpenApiMediaTypeMetadata>
                {
                    ["multipart/form-data"] = new OpenApiMediaTypeMetadata { Schema = new OpenApiSchemaMetadata { Type = "object", Properties = properties, Required = new List<string> { filePart } } }
                }
            };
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
