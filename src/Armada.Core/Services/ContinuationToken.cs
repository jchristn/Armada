namespace Armada.Core.Services
{
    using System;
    using System.Security.Cryptography;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where the next page of a list starts, as an opaque string the caller sends back. A keyset token holds the sort time and
    /// id of the last row returned; an offset token holds how many rows to pass over. Both hold the list and a hash of the
    /// filter, order and caller scope they were issued for. The server keeps nothing.
    /// The checksum finds damage and edits; it is not a signature, and nothing relies on it being one. A forged token can only
    /// choose where reading starts among rows the caller may read, because the tenant and user always come from the caller.
    /// </summary>
    internal sealed class ContinuationToken
    {
        internal const int CurrentVersion = 1;

        private const int _ChecksumBytes = 12;
        private const int _MaxLength = 2048;
        private static readonly long _EarliestClock = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc).Ticks;

        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

        /// <summary>
        /// Format version.
        /// </summary>
        [JsonPropertyName("v")]
        public int Version { get; set; } = CurrentVersion;

        /// <summary>
        /// List the token was issued for.
        /// </summary>
        [JsonPropertyName("l")]
        public string List { get; set; } = String.Empty;

        /// <summary>
        /// Hash of the filter, order and scope (<see cref="Armada.Core.Models.QueryBinding"/>).
        /// </summary>
        [JsonPropertyName("b")]
        public string Binding { get; set; } = String.Empty;

        /// <summary>
        /// Rows to pass over, for a list served by offset.
        /// </summary>
        [JsonPropertyName("o")]
        public int? Offset { get; set; } = null;

        /// <summary>
        /// UTC ticks of the last row's sort time, or its sequence number, for a list served by keyset.
        /// </summary>
        [JsonPropertyName("k")]
        public long? SortKey { get; set; } = null;

        /// <summary>
        /// Id of the last row, for a list served by keyset.
        /// </summary>
        [JsonPropertyName("i")]
        public string? Id { get; set; } = null;

        /// <summary>
        /// UTC ticks of the time the walk started, for a list whose default range ends "now". It keeps that range in place.
        /// </summary>
        [JsonPropertyName("c")]
        public long? Clock { get; set; } = null;

        /// <summary>
        /// True for a keyset token.
        /// </summary>
        [JsonIgnore]
        public bool IsKeyset => SortKey.HasValue;

        internal string Encode()
        {
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(this, _Json);
            byte[] all = new byte[payload.Length + _ChecksumBytes];
            payload.CopyTo(all, 0);
            Array.Copy(SHA256.HashData(payload), 0, all, payload.Length, _ChecksumBytes);
            return Convert.ToBase64String(all).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        internal static ContinuationToken Decode(string text)
        {
            if (String.IsNullOrEmpty(text) || text.Length > _MaxLength) throw PagingException.InvalidToken();
            try
            {
                string base64 = text.Replace('-', '+').Replace('_', '/');
                byte[] all = Convert.FromBase64String(base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '='));
                if (all.Length <= _ChecksumBytes) throw PagingException.InvalidToken();
                ReadOnlySpan<byte> payload = all.AsSpan(0, all.Length - _ChecksumBytes);
                if (!SHA256.HashData(payload).AsSpan(0, _ChecksumBytes).SequenceEqual(all.AsSpan(all.Length - _ChecksumBytes))) throw PagingException.InvalidToken();
                ContinuationToken? token = JsonSerializer.Deserialize<ContinuationToken>(payload, _Json);
                if (token == null || token.Version != CurrentVersion || !token.HasPosition()) throw PagingException.InvalidToken();
                return token;
            }
            catch (FormatException)
            {
                throw PagingException.InvalidToken();
            }
            catch (JsonException)
            {
                throw PagingException.InvalidToken();
            }
        }

        private bool HasPosition()
        {
            if (Clock.HasValue && (Clock.Value < _EarliestClock || Clock.Value > DateTime.MaxValue.Ticks)) return false;
            if (Offset.HasValue) return Offset.Value >= 0 && !SortKey.HasValue;
            return SortKey.HasValue && SortKey.Value >= 0 && SortKey.Value <= DateTime.MaxValue.Ticks && !String.IsNullOrEmpty(Id);
        }
    }
}
