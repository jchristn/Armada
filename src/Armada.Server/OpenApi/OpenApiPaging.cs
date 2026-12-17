namespace Armada.Server.OpenApi
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// The paging parameters every list route reads, described in one place.
    /// </summary>
    public static class OpenApiPaging
    {
        #region Public-Members

        /// <summary>
        /// Query parameter that limits the records of a page.
        /// </summary>
        public const string MaxResults = "maxResults";

        /// <summary>
        /// Query parameter that passes over records.
        /// </summary>
        public const string Skip = "skip";

        /// <summary>
        /// Query parameter that continues a list.
        /// </summary>
        public const string ContinuationToken = "continuationToken";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Declare the paging parameters of a list.
        /// </summary>
        /// <param name="api">Route metadata.</param>
        /// <param name="defaultPageSize">Records in a page when the caller names no number.</param>
        /// <param name="maxPageSize">Most records in a page.</param>
        /// <returns>The same metadata.</returns>
        /// <exception cref="ArgumentNullException">Thrown when api is null.</exception>
        public static OpenApiRouteMetadata WithPaging(this OpenApiRouteMetadata api, int defaultPageSize = CollectionLimits.DefaultPageSize, int maxPageSize = CollectionLimits.MaxPageSize)
        {
            ArgumentNullException.ThrowIfNull(api);
            foreach (KeyValuePair<string, string> parameter in Describe(defaultPageSize, maxPageSize))
            {
                api.WithParameter(OpenApiParameterMetadata.Query(parameter.Key, parameter.Value, false,
                    parameter.Key == ContinuationToken ? OpenApiSchemaMetadata.String() : OpenApiSchemaMetadata.Integer()));
            }

            return api;
        }

        /// <summary>
        /// The paging parameters and their descriptions, in order.
        /// </summary>
        /// <param name="defaultPageSize">Records in a page when the caller names no number.</param>
        /// <param name="maxPageSize">Most records in a page.</param>
        /// <returns>Name and description of each parameter.</returns>
        public static List<KeyValuePair<string, string>> Describe(int defaultPageSize = CollectionLimits.DefaultPageSize, int maxPageSize = CollectionLimits.MaxPageSize)
        {
            string range = ", 1 to " + maxPageSize + " (default " + defaultPageSize + ")";
            return new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>(MaxResults, "Most records to return" + range),
                new KeyValuePair<string, string>(Skip, "Records to pass over from the start of the list (default 0). Not with continuationToken"),
                new KeyValuePair<string, string>(ContinuationToken, "ContinuationToken of the previous page, to read the page after it. Keep every filter and the order the same")
            };
        }

        #endregion
    }
}
