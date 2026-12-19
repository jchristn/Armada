namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The filters one list takes, for its GET form, its POST form or both. The API document, the MCP enumerate schema and the
    /// WebSocket reference read them here, and a request that names anything else is refused (<see cref="UnknownFilterNotice"/>).
    /// </summary>
    public sealed class ListDeclaration
    {
        #region Public-Members

        /// <summary>
        /// The paging fields every paged list takes.
        /// </summary>
        public static IReadOnlyList<string> PagingNames { get; } = new string[] { "maxResults", "skip", "continuationToken" };

        /// <summary>
        /// Template of the GET form, or null.
        /// </summary>
        public string? GetRoute { get; }

        /// <summary>
        /// Template of the POST form, or null.
        /// </summary>
        public string? PostRoute { get; }

        /// <summary>
        /// Type of the POST form's body, whose defaults count as not sent.
        /// </summary>
        public Type QueryType { get; }

        /// <summary>
        /// The filters, in the order the reference lists them.
        /// </summary>
        public IReadOnlyList<ListFilter> Filters { get; }

        /// <summary>
        /// What the POST form reads from its querystring.
        /// </summary>
        public ListPostQuerystringEnum PostQuerystring { get; private set; } = ListPostQuerystringEnum.Filters;

        /// <summary>
        /// The enum the status filter names a value of, or null when the query type already says it or the list has no status.
        /// </summary>
        public Type? StatusType { get; private set; } = null;

        /// <summary>
        /// Whether the list takes the paging fields: true when its query type is a <see cref="PagedQuery"/>.
        /// </summary>
        public bool Paged
        {
            get { return typeof(PagedQuery).IsAssignableFrom(QueryType); }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="getRoute">Template of the GET form, or null.</param>
        /// <param name="postRoute">Template of the POST form, or null.</param>
        /// <param name="queryType">Type of the body.</param>
        /// <param name="filters">Filters in the short form of <see cref="ListFilter.Parse"/>.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryType or filters is null.</exception>
        /// <exception cref="ArgumentException">Thrown when both routes are null, or a name repeats.</exception>
        public ListDeclaration(string? getRoute, string? postRoute, Type queryType, IEnumerable<string> filters)
        {
            if (getRoute == null && postRoute == null) throw new ArgumentException("A list needs a GET or a POST route.");
            GetRoute = getRoute;
            PostRoute = postRoute;
            QueryType = queryType ?? throw new ArgumentNullException(nameof(queryType));
            if (filters == null) throw new ArgumentNullException(nameof(filters));
            List<ListFilter> parsed = filters.Select(ListFilter.Parse).ToList();
            string? repeated = parsed.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).FirstOrDefault();
            if (repeated != null) throw new ArgumentException("The filter " + repeated + " is declared twice for " + (getRoute ?? postRoute) + ".");
            Filters = parsed;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set what the POST form reads from its querystring.
        /// </summary>
        /// <param name="mode">Mode.</param>
        /// <returns>This declaration.</returns>
        public ListDeclaration PostReads(ListPostQuerystringEnum mode)
        {
            PostQuerystring = mode;
            return this;
        }

        /// <summary>
        /// Say which statuses the records of the list have.
        /// </summary>
        /// <typeparam name="T">The enum.</typeparam>
        /// <returns>This declaration.</returns>
        public ListDeclaration Statuses<T>() where T : struct, Enum
        {
            StatusType = typeof(T);
            return this;
        }

        /// <summary>
        /// The route of one form, as "METHOD template".
        /// </summary>
        /// <param name="method">GET or POST.</param>
        /// <returns>Label.</returns>
        public string Label(string method)
        {
            bool get = String.Equals(method, "GET", StringComparison.OrdinalIgnoreCase);
            return (get ? "GET " + GetRoute : "POST " + PostRoute);
        }

        /// <summary>
        /// The names the querystring of one form may carry, paging first.
        /// </summary>
        /// <param name="method">GET or POST.</param>
        /// <returns>Names.</returns>
        public List<string> QueryNames(string method)
        {
            bool post = String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase);
            List<string> names = new List<string>();
            if (post && PostQuerystring == ListPostQuerystringEnum.Nothing) return names;
            if (Paged) names.AddRange(PagingNames);
            if (post && PostQuerystring == ListPostQuerystringEnum.Paging) return names;
            names.AddRange(Filters.Where(f => f.InQuery()).Select(f => f.Name));
            return names;
        }

        /// <summary>
        /// The names the JSON body of the POST form may carry, paging first.
        /// </summary>
        /// <returns>Names.</returns>
        public List<string> BodyNames()
        {
            List<string> names = new List<string>();
            if (Paged) names.AddRange(PagingNames);
            names.AddRange(Filters.Where(f => f.InBody()).Select(f => f.Name));
            return names;
        }

        #endregion
    }
}
