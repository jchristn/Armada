namespace Armada.Core.Models
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Reflection;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;

    /// <summary>
    /// A short hash of everything that decides which rows a list holds and in which order: each member of the query except its
    /// paging members, and the scope the caller's identity adds. A continuation token carries it, so a token works only with the
    /// query it was issued for.
    /// </summary>
    internal static class QueryBinding
    {
        private const int _HashBytes = 12;

        private static readonly string[] _PagingMembers = new string[]
        {
            nameof(PagedQuery.MaxResults), nameof(PagedQuery.Skip),
            nameof(PagedQuery.ContinuationToken), nameof(PagedQuery.Offset),
            nameof(PagedQuery.Limit), nameof(PagedQuery.ClockUtc)
        };

        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> _Members = new ConcurrentDictionary<Type, PropertyInfo[]>();

        /// <summary>
        /// Hash a query and its scope.
        /// </summary>
        /// <param name="query">Query.</param>
        /// <param name="scope">What the caller adds outside the query, for example the tenant, the user or the parent id.</param>
        /// <returns>Base64 hash.</returns>
        internal static string Of(PagedQuery query, string?[]? scope = null)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            StringBuilder text = new StringBuilder(query.ListScope);
            foreach (string? part in scope ?? Array.Empty<string?>()) text.Append(JsonSerializer.Serialize(part)).Append('\n');
            foreach (PropertyInfo member in _Members.GetOrAdd(query.GetType(), Read))
            {
                object? value = member.GetValue(query);
                if (value != null) text.Append(member.Name).Append('=').Append(JsonSerializer.Serialize(value, value.GetType())).Append('\n');
            }

            return Hash(text.ToString());
        }

        /// <summary>
        /// Hash a scope alone, for a list without filters.
        /// </summary>
        /// <param name="scope">What names the list, for example the tenant and the parent id.</param>
        /// <returns>Base64 hash.</returns>
        internal static string OfScope(params string?[] scope)
        {
            return Hash(JsonSerializer.Serialize(scope));
        }

        private static string Hash(string text)
        {
            return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, _HashBytes);
        }

        private static PropertyInfo[] Read(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(member => member.CanRead && member.GetIndexParameters().Length == 0 && !_PagingMembers.Contains(member.Name, StringComparer.Ordinal))
                .OrderBy(member => member.Name, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
