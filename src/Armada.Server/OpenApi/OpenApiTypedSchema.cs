namespace Armada.Server.OpenApi
{
    using System;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// The schema a route declares with <see cref="OpenApiJson"/>: it carries the .NET type of the body, from which the
    /// served document generates the component schema. Its description is the readable type name, which the API surface
    /// file records.
    /// </summary>
    public sealed class OpenApiTypedSchema : OpenApiSchemaMetadata
    {
        /// <summary>
        /// Type of the body.
        /// </summary>
        public Type BodyType { get; }

        /// <summary>
        /// The other type the body may have, or null.
        /// </summary>
        public Type? AlternativeType { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="bodyType">Type of the body.</param>
        /// <param name="alternativeType">The other type the body may have, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="bodyType"/> is null.</exception>
        public OpenApiTypedSchema(Type bodyType, Type? alternativeType = null)
        {
            BodyType = bodyType ?? throw new ArgumentNullException(nameof(bodyType));
            AlternativeType = alternativeType;
            Type = "object";
            Description = OpenApiJson.FriendlyName(bodyType) + (alternativeType == null ? "" : " or " + OpenApiJson.FriendlyName(alternativeType));
        }
    }
}
