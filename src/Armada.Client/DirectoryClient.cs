namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Directory API calls (<c>/api/v1/directory</c>): employees found by duty, skill, tag or words, with how to reach each.
    /// </summary>
    public sealed class DirectoryClient
    {
        #region Private-Members

        private const string Root = "/api/v1/directory";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal DirectoryClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/directory: one page of matches, the ones reached directly first.
        /// </summary>
        /// <param name="query">Filters (Duty, Skill, Tag, Text, From) and paging; null for every visible employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("findEmployees")]
        public Task<EnumerationResult<DirectoryEntry>?> SearchAsync(DirectorySearchRequest? query = null, CancellationToken token = default)
        {
            DirectorySearchRequest q = query ?? new DirectorySearchRequest();
            List<KeyValuePair<string, string?>> pairs = new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("duty", q.Duty?.ToString()),
                new KeyValuePair<string, string?>("skill", q.Skill),
                new KeyValuePair<string, string?>("tag", q.Tag),
                new KeyValuePair<string, string?>("text", q.Text),
                new KeyValuePair<string, string?>("from", q.From)
            };
            pairs.AddRange(PagingArguments.Of(q));
            return _Transport.GetAsync<EnumerationResult<DirectoryEntry>>(Root + ArmadaQueryString.FromPairs(pairs), null, token);
        }

        #endregion
    }
}
