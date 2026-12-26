namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// Calls the TUI needs beyond the dashboard's <c>api/client.ts</c> (the shared i18n catalog and the OpenAPI
    /// document), plus private helpers shared by the area files.
    /// </summary>
    public sealed class SupportClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal SupportClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Fetch the languages the server ships (<c>/dashboard/i18n/index.json</c>), without their translations. Unauthenticated.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A catalog that has no translations yet, or null when the server returned an empty body.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, such as from a server older than the split catalog.</exception>
        public Task<I18nCatalog?> GetI18nIndexAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<I18nCatalog>("/dashboard/i18n/index.json", null, token);
        }

        /// <summary>
        /// Fetch the translations of one language (<c>/dashboard/i18n/{code}.json</c>). Unauthenticated.
        /// </summary>
        /// <param name="code">Locale code as the index lists it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The translations, or null when the server returned an empty body.</returns>
        /// <exception cref="ArgumentNullException">Thrown when code is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<I18nLocalePack?> GetI18nPackAsync(string code, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(code)) throw new ArgumentNullException(nameof(code));
            return _Transport.GetAsync<I18nLocalePack>("/dashboard/i18n/" + Uri.EscapeDataString(code) + ".json", null, token);
        }

        /// <summary>
        /// Fetch every language at once (<c>/dashboard/i18n/armada.json</c>), as servers from before the split catalog serve
        /// them. Large: prefer the index and one language. Unauthenticated.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The catalog, or null when the server returned an empty body.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<I18nCatalog?> GetI18nCatalogAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<I18nCatalog>("/dashboard/i18n/armada.json", null, token);
        }

        /// <summary>
        /// Fetch the server's OpenAPI document as raw JSON (the API Explorer's source).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The document.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<ArmadaRawJson?> GetOpenApiDocumentAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<ArmadaRawJson>("/openapi.json", null, token);
        }

        #endregion
    }
}
