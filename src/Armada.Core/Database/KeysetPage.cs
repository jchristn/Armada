namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// One page of a list that only grows, read from a position instead of an offset: the rows after the last one returned, in
    /// the order of a time column with the id as the tie-break. Reading starts at the same index depth however far the walk is,
    /// and rows added meanwhile neither repeat nor hide a row. Skip works by offset.
    /// </summary>
    internal sealed class KeysetPage
    {
        #region Internal-Members

        /// <summary>
        /// ORDER BY, LIMIT and OFFSET clauses. One row more than the page is read, to know whether another page follows.
        /// </summary>
        internal string Tail { get; }

        /// <summary>
        /// Parameters of the position, empty at the start of a walk.
        /// </summary>
        internal List<QueryParameter> Parameters { get; } = new List<QueryParameter>();

        #endregion

        #region Private-Members

        private readonly PagingWindow _Window;
        private readonly string _List;
        private readonly string _Binding;
        private readonly long? _Clock;
        private readonly string _Seek = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Read the paging members of a query for one list.
        /// </summary>
        /// <param name="list">List name, the same for both providers.</param>
        /// <param name="query">Query.</param>
        /// <param name="binding">Hash from <see cref="QueryBinding"/> of the filter, order and scope.</param>
        /// <param name="timeColumn">Non-null time column the list is ordered by.</param>
        /// <param name="ascending">Oldest first.</param>
        /// <param name="idColumn">Unique id column.</param>
        /// <exception cref="PagingException">Thrown when the paging members cannot be used with this list.</exception>
        internal KeysetPage(string list, PagedQuery query, string binding, string timeColumn, bool ascending, string idColumn = "id")
        {
            _Window = PagingWindow.Of(query);
            _List = list;
            _Binding = binding;
            _Clock = query.ClockTicks;
            string direction = ascending ? "ASC" : "DESC";
            Tail = " ORDER BY " + timeColumn + " " + direction + ", " + idColumn + " " + direction + " LIMIT " + (_Window.Size + 1) + " OFFSET " + _Window.Offset;
            ContinuationToken? token = _Window.Token;
            if (token == null) return;
            if (!token.IsKeyset || token.List != list || token.Binding != binding) throw PagingException.MismatchedToken();
            _Seek = "(" + timeColumn + ", " + idColumn + ") " + (ascending ? ">" : "<") + " (@keyset_time, @keyset_id)";
            Parameters.Add(new QueryParameter("@keyset_time", new DateTime(token.SortKey!.Value, DateTimeKind.Utc)));
            Parameters.Add(new QueryParameter("@keyset_id", token.Id));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Add the position to a WHERE clause. The count keeps the clause without it, so totals cover the whole list.
        /// </summary>
        /// <param name="where">WHERE clause of the filter, or empty.</param>
        /// <returns>WHERE clause of the page, or empty.</returns>
        internal string Where(string where)
        {
            if (_Seek.Length == 0) return where;
            return String.IsNullOrEmpty(where) ? " WHERE " + _Seek : where + " AND " + _Seek;
        }

        /// <summary>
        /// Build the result from the rows read.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="rows">Rows read with <see cref="Where"/> and <see cref="Tail"/>.</param>
        /// <param name="total">Rows that match the filter.</param>
        /// <param name="time">Value of the time column.</param>
        /// <param name="id">Value of the id column.</param>
        /// <returns>The page.</returns>
        internal EnumerationResult<T> Result<T>(List<T> rows, long total, Func<T, DateTime> time, Func<T, string> id)
        {
            string? next = null;
            if (rows.Count > _Window.Size)
            {
                rows.RemoveRange(_Window.Size, rows.Count - _Window.Size);
                T last = rows[rows.Count - 1];
                next = new ContinuationToken { List = _List, Binding = _Binding, SortKey = UtcClock.ToUtc(time(last)).Ticks, Id = id(last), Clock = _Clock }.Encode();
            }

            return EnumerationResult<T>.FromWindow(_Window, rows, total, next);
        }

        /// <summary>
        /// Order records held in memory, such as a list merged from several tables, and cut the page from them.
        /// </summary>
        /// <typeparam name="T">Record type.</typeparam>
        /// <param name="all">Every record that matches the filter, in any order.</param>
        /// <param name="ascending">Oldest first.</param>
        /// <param name="time">Time the list is ordered by.</param>
        /// <param name="id">Unique id.</param>
        /// <returns>The page.</returns>
        internal EnumerationResult<T> Cut<T>(IEnumerable<T> all, bool ascending, Func<T, DateTime> time, Func<T, string> id)
        {
            List<T> ordered = ascending
                ? all.OrderBy(row => UtcClock.ToUtc(time(row))).ThenBy(id, StringComparer.Ordinal).ToList()
                : all.OrderByDescending(row => UtcClock.ToUtc(time(row))).ThenByDescending(id, StringComparer.Ordinal).ToList();
            IEnumerable<T> rows = ordered;
            ContinuationToken? token = _Window.Token;
            if (token != null)
            {
                rows = ordered.Where(row =>
                {
                    int order = UtcClock.ToUtc(time(row)).Ticks.CompareTo(token.SortKey!.Value);
                    if (order == 0) order = String.CompareOrdinal(id(row), token.Id);
                    return ascending ? order > 0 : order < 0;
                });
            }

            return Result(rows.Skip(_Window.Offset).Take(_Window.Size + 1).ToList(), ordered.Count, time, id);
        }

        #endregion
    }
}
