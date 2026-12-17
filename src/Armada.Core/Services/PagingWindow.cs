namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// The page a list query asks for: its size, and where it starts. This is the one place that reads the paging members
    /// (docs/ENUMERATION.md).
    /// </summary>
    internal sealed class PagingWindow
    {
        /// <summary>
        /// Most rows to return, from 1 to the largest page of the list.
        /// </summary>
        internal int Size { get; private set; }

        /// <summary>
        /// Rows to pass over from the start of the list. Zero with a token.
        /// </summary>
        internal int Offset { get; private set; }

        /// <summary>
        /// The decoded token, or null at the start of a walk.
        /// </summary>
        internal ContinuationToken? Token { get; private set; }

        private PagingWindow()
        {
        }

        /// <summary>
        /// Read the paging members of a query.
        /// </summary>
        /// <param name="query">Query.</param>
        /// <returns>The window.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="PagingException">Thrown when Skip is combined with a token or the token cannot be read.</exception>
        internal static PagingWindow Of(PagedQuery query)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            bool hasToken = !String.IsNullOrEmpty(query.ContinuationToken);
            if (hasToken && query.Skip > 0) throw PagingException.Mixed("Skip cannot be combined with ContinuationToken. The token already says where the page starts.");
            return new PagingWindow
            {
                Size = query.Limit,
                Offset = hasToken ? 0 : query.Skip ?? 0,
                Token = hasToken ? ContinuationToken.Decode(query.ContinuationToken!) : null
            };
        }
    }
}
