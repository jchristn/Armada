namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using Armada.Core.Models;
    using WatsonWebserver.Core;

    /// <summary>
    /// Reads the paging and filter query of a <c>POST .../enumerate</c> route: the JSON body (optional) with querystring
    /// values applied on top, the same way the existing enumerate routes read it.
    /// </summary>
    internal static class EnumerationRequestReader
    {
        #region Public-Methods

        /// <summary>
        /// Read the query.
        /// </summary>
        /// <param name="req">Request.</param>
        /// <param name="options">Serializer options for the body.</param>
        /// <returns>The query (page 1 of 10 when nothing was sent).</returns>
        /// <exception cref="ArgumentNullException">Thrown when req or options is null.</exception>
        public static EnumerationQuery Read(ApiRequest req, JsonSerializerOptions options)
        {
            return Read<EnumerationQuery>(req, options);
        }

        /// <summary>
        /// Read a list query with filters of its own from the body, then the paging of the querystring.
        /// </summary>
        /// <typeparam name="T">Query type.</typeparam>
        /// <param name="req">Request.</param>
        /// <param name="options">JSON options.</param>
        /// <returns>The query, never null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static T Read<T>(ApiRequest req, JsonSerializerOptions options) where T : EnumerationQuery, new()
        {
            if (req == null) throw new ArgumentNullException(nameof(req));
            if (options == null) throw new ArgumentNullException(nameof(options));
            string body = req.Http.Request.DataAsString;
            T query = String.IsNullOrWhiteSpace(body)
                ? new T()
                : JsonSerializer.Deserialize<T>(body, options) ?? new T();
            query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
            return query;
        }

        #endregion
    }
}
