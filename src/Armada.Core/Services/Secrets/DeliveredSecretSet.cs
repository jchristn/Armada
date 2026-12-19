namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Buffers;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// The forms of every value that is being watched for, ready to search (AG-8.7). Immutable and thread safe.
    /// </summary>
    internal sealed class DeliveredSecretSet
    {
        #region Internal-Members

        /// <summary>
        /// What stands where a value was.
        /// </summary>
        internal const string Mark = "[REDACTED]";

        internal static readonly DeliveredSecretSet Empty = new DeliveredSecretSet(Array.Empty<string>());

        internal bool IsEmpty => _Sorted.Length == 0;

        #endregion

        #region Private-Members

        private readonly string[] _Sorted;
        private readonly SearchValues<string>? _Search;
        private readonly int _Longest;

        #endregion

        #region Constructors-and-Factories

        internal DeliveredSecretSet(IEnumerable<string> forms)
        {
            _Sorted = forms.Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal).ToArray();
            _Longest = _Sorted.Length == 0 ? 0 : _Sorted.Max(f => f.Length);
            _Search = _Sorted.Length == 0 ? null : SearchValues.Create(_Sorted, StringComparison.Ordinal);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The text without the values.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="redacted">Whether anything was removed.</param>
        /// <returns>The text.</returns>
        internal string Redact(string text, out bool redacted)
        {
            redacted = false;
            if (_Search == null || String.IsNullOrEmpty(text)) return text;
            int found = text.AsSpan().IndexOfAny(_Search);
            if (found < 0) return text;

            redacted = true;
            StringBuilder clean = new StringBuilder(text.Length);
            int kept = 0;
            while (found >= 0)
            {
                int end = RunEnd(text, found);
                clean.Append(text, kept, found - kept).Append(Mark);
                kept = end;
                int rest = kept >= text.Length ? -1 : text.AsSpan(kept).IndexOfAny(_Search);
                found = rest < 0 ? -1 : kept + rest;
            }

            return clean.Append(text, kept, text.Length - kept).ToString();
        }

        /// <summary>
        /// How many characters at the end of a text could be the start of a value that the next piece completes.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <returns>The number of characters to hold back.</returns>
        internal int HoldBack(string text)
        {
            if (_Sorted.Length == 0) return 0;
            for (int start = Math.Max(0, text.Length - _Longest + 1); start < text.Length; start++)
                if (StartsAForm(text.AsSpan(start))) return text.Length - start;
            return 0;
        }

        // Where a text can be cut at or before a place without cutting a value in two.
        internal int CutBefore(string text, int at)
        {
            if (_Search == null) return at;
            int from = 0;
            while (from < at)
            {
                int next = text.AsSpan(from).IndexOfAny(_Search);
                if (next < 0 || from + next >= at) break;
                int start = from + next;
                int end = RunEnd(text, start);
                if (end > at) return start;
                from = end;
            }

            return at;
        }

        #endregion

        #region Private-Methods

        // Values that overlap or touch are one run.
        private int RunEnd(string text, int start)
        {
            int end = start;
            int at = start;
            while (true)
            {
                end = Math.Max(end, at + LongestAt(text, at));
                int next = at + 1 >= text.Length ? -1 : text.AsSpan(at + 1).IndexOfAny(_Search!);
                if (next < 0 || at + 1 + next > end) return end;
                at = at + 1 + next;
            }
        }

        // The forms that begin with a text stand together in ordinal order, right after the text itself.
        private bool StartsAForm(ReadOnlySpan<char> tail)
        {
            int low = LowerBound(tail);
            return low < _Sorted.Length && _Sorted[low].AsSpan().StartsWith(tail, StringComparison.Ordinal);
        }

        private int LowerBound(ReadOnlySpan<char> text)
        {
            int low = 0;
            int high = _Sorted.Length;
            while (low < high)
            {
                int middle = (low + high) / 2;
                if (_Sorted[middle].AsSpan().CompareTo(text, StringComparison.Ordinal) < 0) low = middle + 1;
                else high = middle;
            }

            return low;
        }

        private int LongestAt(string text, int at)
        {
            // The largest form that sorts at or before the text is either a prefix of it, or shares fewer characters with it than
            // any longer prefix could, so the search goes on with those alone.
            ReadOnlySpan<char> rest = text.AsSpan(at, Math.Min(_Longest, text.Length - at));
            while (rest.Length >= DeliveredSecretForms.MinLength)
            {
                int index = LowerBound(rest);
                if (index >= _Sorted.Length || !rest.SequenceEqual(_Sorted[index])) index--;
                if (index < 0) break;
                int common = rest.CommonPrefixLength(_Sorted[index]);
                if (common == _Sorted[index].Length) return common;
                rest = rest.Slice(0, common);
            }

            return 0;
        }

        #endregion
    }
}
