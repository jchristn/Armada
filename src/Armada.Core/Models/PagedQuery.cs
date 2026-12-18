namespace Armada.Core.Models
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// The paging members every list query has: MaxResults, then Skip or ContinuationToken (docs/ENUMERATION.md).
    /// A query type sets its own default and maximum page size here, and nothing else checks them.
    /// </summary>
    public class PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Most records to return, or null for the default page size of the list. Min 1, max 1000 unless the list states a lower
        /// maximum; a value outside that range is moved to the nearest bound.
        /// </summary>
        public int? MaxResults
        {
            get => _MaxResults;
            set => _MaxResults = value.HasValue ? Math.Clamp(value.Value, CollectionLimits.MinPageSize, _MaxPageSize) : null;
        }

        /// <summary>
        /// Records to pass over from the start of the list, or null for none. Not combined with ContinuationToken.
        /// </summary>
        public int? Skip
        {
            get => _Skip;
            set => _Skip = value.HasValue ? Math.Max(0, value.Value) : null;
        }

        /// <summary>
        /// The ContinuationToken of the previous result, to read the page after it, or null to start at the beginning. Every
        /// other member except MaxResults must stay as it was.
        /// </summary>
        public string? ContinuationToken { get; set; } = null;

        /// <summary>
        /// Most records this query returns, MaxResults or the default page size of the list.
        /// </summary>
        [JsonIgnore]
        public int Limit => _MaxResults ?? _DefaultPageSize;

        /// <summary>
        /// Records to pass over, from Skip or the token.
        /// </summary>
        /// <exception cref="PagingException">Thrown when Skip is combined with a token, or the token is damaged or belongs to another query.</exception>
        [JsonIgnore]
        public int Offset
        {
            get
            {
                PagingWindow window = PagingWindow.Of(this);
                if (window.Token == null) return window.Offset;
                if (window.Token.IsKeyset || window.Token.Binding != QueryBinding.Of(this)) throw PagingException.MismatchedToken();
                return window.Token.Offset!.Value;
            }
        }

        /// <summary>
        /// The time a range that ends "now" is counted from. The first page reads the clock and its token keeps the value, so
        /// every page of one walk covers the same range.
        /// </summary>
        /// <exception cref="PagingException">Thrown when Skip is combined with a token, or the token is damaged or was issued for a list without such a range.</exception>
        [JsonIgnore]
        public DateTime ClockUtc
        {
            get
            {
                if (!_ClockUtc.HasValue)
                {
                    ContinuationToken? token = PagingWindow.Of(this).Token;
                    if (token != null && !token.Clock.HasValue) throw PagingException.MismatchedToken();
                    _ClockUtc = token != null ? new DateTime(token.Clock!.Value, DateTimeKind.Utc) : DateTime.UtcNow;
                }

                return _ClockUtc.Value;
            }
        }

        #endregion

        #region Internal-Members

        /// <summary>
        /// Page size when the caller names none.
        /// </summary>
        internal int DefaultPageSize => _DefaultPageSize;

        /// <summary>
        /// Largest page of this list.
        /// </summary>
        internal int MaxPageSize => _MaxPageSize;

        /// <summary>
        /// The list this query was answered from: the record type of the innermost page. A service that maps a page to
        /// another type and builds its own result keeps the token of the list underneath.
        /// </summary>
        internal string? ListName { get; set; } = null;

        /// <summary>
        /// What <see cref="BindTo"/> was given.
        /// </summary>
        internal string ListScope { get; private set; } = String.Empty;

        /// <summary>
        /// Ticks of <see cref="ClockUtc"/>, or null when nothing read it.
        /// </summary>
        internal long? ClockTicks => _ClockUtc?.Ticks;

        #endregion

        #region Private-Members

        private int _DefaultPageSize;
        private int _MaxPageSize;
        private int? _MaxResults = null;
        private int? _Skip = null;
        private DateTime? _ClockUtc = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with the default page size (10) and the largest one (1000).
        /// </summary>
        public PagedQuery() : this(CollectionLimits.DefaultPageSize)
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="defaultPageSize">Page size when the caller names none.</param>
        /// <param name="maxPageSize">Largest page, at most 1000.</param>
        public PagedQuery(int defaultPageSize, int maxPageSize = CollectionLimits.MaxPageSize)
        {
            _MaxPageSize = Math.Clamp(maxPageSize, CollectionLimits.MinPageSize, CollectionLimits.MaxPageSize);
            SetDefaultPageSize(defaultPageSize);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Set the page size used when the caller names none. Call it before the caller's own paging members are applied.
        /// </summary>
        /// <param name="pageSize">Page size.</param>
        public void SetDefaultPageSize(int pageSize)
        {
            _DefaultPageSize = Math.Clamp(pageSize, CollectionLimits.MinPageSize, _MaxPageSize);
        }

        /// <summary>
        /// Lower the largest page of this list. A size already given is lowered with it.
        /// </summary>
        /// <param name="pageSize">Largest page.</param>
        public void SetMaxPageSize(int pageSize)
        {
            _MaxPageSize = Math.Clamp(pageSize, CollectionLimits.MinPageSize, CollectionLimits.MaxPageSize);
            _DefaultPageSize = Math.Min(_DefaultPageSize, _MaxPageSize);
            MaxResults = _MaxResults;
        }

        /// <summary>
        /// Take the paging members of another query, so a service that builds its own query pages the way the caller asked.
        /// The lower of the two maximums stays.
        /// </summary>
        /// <param name="source">Query to copy from.</param>
        /// <param name="maxPageSize">Largest page size allowed here; a larger request is lowered to it.</param>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public void CopyPagingFrom(PagedQuery source, int maxPageSize = CollectionLimits.MaxPageSize)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            int ownMaximum = Math.Min(_MaxPageSize, source._MaxPageSize);
            _MaxPageSize = source._MaxPageSize;
            _DefaultPageSize = source._DefaultPageSize;
            _MaxResults = source._MaxResults;
            _Skip = source._Skip;
            _ClockUtc = source._ClockUtc;
            ContinuationToken = source.ContinuationToken;
            SetMaxPageSize(Math.Min(maxPageSize, ownMaximum));
        }

        /// <summary>
        /// Name what the list belongs to outside the query, for example the run whose results it holds, so that a token of one
        /// is refused for another.
        /// </summary>
        /// <param name="scope">Ids and filters that decide which rows the list holds, and nothing that follows the clock.</param>
        public void BindTo(params object?[] scope)
        {
            ListScope = JsonSerializer.Serialize(scope);
        }

        /// <summary>
        /// Move to the page after a result, to read a whole list.
        /// </summary>
        /// <typeparam name="T">Record type.</typeparam>
        /// <param name="page">Result of this query.</param>
        /// <returns>False when no record follows.</returns>
        /// <exception cref="ArgumentNullException">Thrown when page is null.</exception>
        public bool MoveNext<T>(EnumerationResult<T> page)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            return MoveNext(page.ContinuationToken);
        }

        /// <summary>
        /// Move to the page a continuation token names, to read a whole list.
        /// </summary>
        /// <param name="continuationToken">Token of the last reply, or null when no record follows.</param>
        /// <returns>False when no record follows.</returns>
        public bool MoveNext(string? continuationToken)
        {
            if (String.IsNullOrEmpty(continuationToken)) return false;
            _MaxResults ??= _DefaultPageSize;
            _Skip = null;
            ContinuationToken = continuationToken;
            return true;
        }

        /// <summary>
        /// Apply the paging values of a querystring: maxResults, skip and continuationToken. A value that
        /// is missing leaves the member as it was.
        /// </summary>
        /// <param name="queryGetter">Function that retrieves a querystring value by key.</param>
        /// <exception cref="ArgumentNullException">Thrown when queryGetter is null.</exception>
        /// <exception cref="PagingException">Thrown when a number is not a whole number.</exception>
        public void ApplyPagingQuerystring(Func<string, string?> queryGetter)
        {
            if (queryGetter == null) throw new ArgumentNullException(nameof(queryGetter));
            MaxResults = Number(queryGetter, "maxResults") ?? MaxResults;
            Skip = Number(queryGetter, "skip") ?? Skip;
            string? continuationToken = queryGetter("continuationToken");
            if (!String.IsNullOrEmpty(continuationToken)) ContinuationToken = continuationToken;
        }

        #endregion

        #region Private-Methods

        private static int? Number(Func<string, string?> queryGetter, string name)
        {
            string? text = queryGetter(name);
            if (String.IsNullOrWhiteSpace(text)) return null;
            return Int32.TryParse(text, out int value) ? value : throw PagingException.InvalidValue(name);
        }

        #endregion
    }
}
