namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Buffers;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The exact texts that show that a commit holds a value. One group of them has to be there in full: a value in one of its
    /// encodings, every line of a longer value, or one long line of a private key. A single line of a credentials file proves nothing,
    /// because the same line stands in the example files of its vendor. Immutable and thread safe.
    /// </summary>
    internal sealed class CommitSecretPieces
    {
        /// <summary>
        /// A value with fewer characters is not looked for: ordinary text can contain it. The same minimum as a value that may be
        /// delivered at all (<see cref="DeliveredSecretForms.MinLength"/>), so every key a run or a Harbor is given is looked for (O-33).
        /// </summary>
        internal const int MinLength = DeliveredSecretForms.MinLength;

        private const int _MinLineLength = 4;
        private const int _MinKeyLineLength = 40;

        private readonly List<string[]> _Groups = new List<string[]>();
        private readonly SearchValues<string>? _Search;

        internal CommitSecretPieces(IEnumerable<string> values)
        {
            foreach (string value in values.Where(v => v.Trim().Length >= MinLength)) AddValue(value);
            string[] pieces = _Groups.SelectMany(g => g).Distinct(StringComparer.Ordinal).ToArray();
            _Search = pieces.Length == 0 ? null : SearchValues.Create(pieces, StringComparison.Ordinal);
        }

        internal bool IsEmpty => _Search == null;

        internal IReadOnlyList<string[]> Groups => _Groups;

        /// <summary>
        /// How often each piece stands in a text. Empty when none does.
        /// </summary>
        internal Dictionary<string, int> CountIn(string text)
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (_Search == null || text.AsSpan().IndexOfAny(_Search) < 0) return counts;
            foreach (string piece in _Groups.SelectMany(g => g))
            {
                if (counts.ContainsKey(piece)) continue;
                int count = 0;
                for (int at = text.IndexOf(piece, StringComparison.Ordinal); at >= 0; at = text.IndexOf(piece, at + piece.Length, StringComparison.Ordinal)) count++;
                if (count > 0) counts[piece] = count;
            }

            return counts;
        }

        private void AddValue(string value)
        {
            string unix = value.Replace("\r\n", "\n", StringComparison.Ordinal);
            foreach (string whole in new[] { value, value.Trim(), unix, unix.Trim(), unix.Replace("\n", "\r\n", StringComparison.Ordinal) }.Distinct(StringComparer.Ordinal))
            {
                foreach (string form in DeliveredSecretForms.Encodings(whole).Where(f => f.Length >= MinLength)) _Groups.Add(new[] { form });
                foreach (List<string> wrapped in DeliveredSecretForms.Wrapped(whole)) _Groups.Add(wrapped.ToArray());
            }

            string[] lines = unix.Split('\n').Select(l => l.Trim()).Where(l => l.Length >= _MinLineLength && !DeliveredSecretForms.IsMarker(l)).Distinct(StringComparer.Ordinal).ToArray();
            if (lines.Length > 1 && lines.Sum(l => l.Length) >= MinLength) _Groups.Add(lines);
            AddKeyLines(unix);
            // A credentials file writes the line breaks of its key as \n.
            if (unix.Contains("\\n", StringComparison.Ordinal)) AddKeyLines(unix.Replace("\\n", "\n", StringComparison.Ordinal));
        }

        private void AddKeyLines(string value)
        {
            bool inside = false;
            foreach (string line in value.Split('\n').Select(l => l.Trim()))
            {
                if (line.Contains("-----END ", StringComparison.Ordinal)) inside = false;
                else if (line.Contains("-----BEGIN ", StringComparison.Ordinal)) inside = line.Contains("PRIVATE KEY-----", StringComparison.Ordinal);
                else if (inside && line.Length >= _MinKeyLineLength)
                    foreach (string form in DeliveredSecretForms.Encodings(line)) _Groups.Add(new[] { form });
            }
        }
    }
}
