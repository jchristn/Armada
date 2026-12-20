namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;

    /// <summary>
    /// Reads what <see cref="GitArguments"/> prints and stops at the first commit that brings a watched value in: in a line it adds,
    /// in the name of a file or in its message. A value that a commit only moves or keeps was there before and is no finding.
    /// One use, one thread.
    /// </summary>
    internal sealed class CommitSecretScanner
    {
        private const string _Commit = "commit ";
        private const int _MaxPath = 300;

        private readonly IReadOnlyDictionary<string, CommitSecretPieces> _Secrets;
        private readonly IReadOnlyDictionary<string, CommitSecretFinding> _Known;
        private readonly StringBuilder _Line = new StringBuilder();
        private readonly StringBuilder _Message = new StringBuilder();
        private readonly StringBuilder _Added = new StringBuilder();
        private readonly StringBuilder _Removed = new StringBuilder();
        private readonly List<CommitSecretText> _Texts = new List<CommitSecretText>();
        private string? _Hash = null;
        private string? _Path = null;
        private int[] _Old = Array.Empty<int>();
        private int _New = 0;

        /// <param name="secrets">What to look for, by secret.</param>
        /// <param name="known">Commits that were found before, by full hash. One of them is a finding as long as it is there.</param>
        internal CommitSecretScanner(IReadOnlyDictionary<string, CommitSecretPieces> secrets, IReadOnlyDictionary<string, CommitSecretFinding> known)
        {
            _Secrets = secrets;
            _Known = known;
        }

        internal CommitSecretFinding? Found { get; private set; } = null;

        internal long Characters { get; private set; } = 0;

        /// <summary>
        /// The git command whose output this reads: every commit on its own, oldest first, merges with what they add themselves.
        /// </summary>
        /// <param name="head">The newest commit that would be pushed.</param>
        /// <param name="there">Commits that are at the target already, with everything below them.</param>
        internal static List<string> GitArguments(string head, IEnumerable<string> there)
        {
            List<string> arguments = new List<string>
            {
                "--no-replace-objects", "-c", "core.quotePath=false", "-c", "log.showRoot=true", "-c", "log.showSignature=false", "log", "--reverse", "--topo-order", "--format=tformat:commit %H%n%w(0,1,1)%B", "--no-notes", "--patch", "--cc", "--text",
                "--unified=0", "--inter-hunk-context=0", "--no-color", "--no-ext-diff", "--no-textconv", "--no-renames", "--no-relative", "--submodule=short", "--src-prefix=a/", "--dst-prefix=b/", "--encoding=UTF-8", Id(head)
            };
            arguments.AddRange(there.Select(t => "^" + Id(t)));
            arguments.Add("--");
            return arguments;
        }

        private static string Id(string commit)
        {
            return GitRevisionNames.IsFullCommitId(commit) ? commit : throw new ArgumentException("Not a commit: " + commit);
        }

        /// <summary>
        /// Read a part of the output.
        /// </summary>
        internal void Append(ReadOnlySpan<char> text)
        {
            Characters += text.Length;
            while (Found == null)
            {
                int end = text.IndexOf('\n');
                if (end < 0)
                {
                    _Line.Append(text);
                    return;
                }

                _Line.Append(text.Slice(0, end));
                string line = _Line.ToString();
                _Line.Clear();
                Read(line);
                text = text.Slice(end + 1);
            }
        }

        /// <summary>
        /// Say that the output ended.
        /// </summary>
        internal void Complete()
        {
            if (Found != null) return;
            if (_Line.Length > 0) Read(_Line.ToString());
            if (Found == null) EndCommit();
        }

        private void Read(string line)
        {
            if (_New > 0 || _Old.Any(o => o > 0)) ReadHunk(line);
            else if (line.StartsWith(' ')) _Message.Append(line, 1, line.Length - 1).Append('\n');
            else if (line.StartsWith("@@", StringComparison.Ordinal)) BeginHunk(line);
            else if (line.StartsWith("diff --git ", StringComparison.Ordinal)) BeginFile(Half(line.Substring("diff --git ".Length)));
            else if (line.StartsWith("diff --cc ", StringComparison.Ordinal)) BeginFile(line.Substring("diff --cc ".Length));
            else if (line.StartsWith("new file mode ", StringComparison.Ordinal)) _Added.Append(_Path).Append('\n');
            else if (line.StartsWith("deleted file mode ", StringComparison.Ordinal)) _Removed.Append(_Path).Append('\n');
            else if (line.StartsWith(_Commit, StringComparison.Ordinal))
            {
                EndCommit();
                if (Found != null) return;
                _Hash = line.Substring(_Commit.Length);
                if (_Known.TryGetValue(_Hash, out CommitSecretFinding? known)) Found = known;
            }
        }

        // Without renames both halves name the same file: a/name b/name.
        private static string Half(string names)
        {
            string half = names.Substring(0, names.Length / 2).Trim('"');
            return half.Length > 2 ? half.Substring(2) : half;
        }

        private void BeginFile(string path)
        {
            EndFile();
            _Path = path.Trim('"');
        }

        // "@@ -1,2 +3 @@", or with one more @ and one more range for each further parent of a merge.
        private void BeginHunk(string line)
        {
            string[] parts = line.Split(' ');
            int parents = parts[0].Length - 1;
            if (parts.Length < parents + 2) throw new InvalidOperationException("git log gave a hunk that cannot be read.");
            _Old = parts.Skip(1).Take(parents).Select(CountOf).ToArray();
            _New = CountOf(parts[parents + 1]);
        }

        private static int CountOf(string range)
        {
            int comma = range.IndexOf(',');
            return comma < 0 ? 1 : Int32.Parse(range.AsSpan(comma + 1), NumberStyles.None, CultureInfo.InvariantCulture);
        }

        private void ReadHunk(string line)
        {
            if (line.StartsWith('\\')) return;
            int columns = _Old.Length;
            if (line.Length < columns) line = line.PadRight(columns);
            ReadOnlySpan<char> marks = line.AsSpan(0, columns);
            bool gone = marks.Contains('-');
            char counted = gone ? '-' : ' ';
            for (int i = 0; i < columns; i++)
                if (marks[i] == counted) _Old[i]--;
            if (!gone) _New--;
            // In a merge only a line that no parent has is its own.
            if (marks.Trim(gone ? '-' : '+').Length == 0) (gone ? _Removed : _Added).Append(line, columns, line.Length - columns).Append('\n');
        }

        private void EndFile()
        {
            if (_Added.Length > 0 || _Removed.Length > 0) Keep(_Path, _Added.ToString(), _Removed.ToString());
            _Added.Clear();
            _Removed.Clear();
            _Path = null;
        }

        private void Keep(string? path, string added, string removed)
        {
            foreach (KeyValuePair<string, CommitSecretPieces> secret in _Secrets)
            {
                CommitSecretText text = new CommitSecretText(secret.Key, path, secret.Value.CountIn(added), secret.Value.CountIn(removed));
                if (text.Added.Count > 0 || text.Removed.Count > 0) _Texts.Add(text);
            }
        }

        private void EndCommit()
        {
            EndFile();
            if (_Message.Length > 0) Keep(null, _Message.ToString(), "");
            _Message.Clear();
            foreach (CommitSecretText text in _Texts)
            {
                CommitSecretText[] same = _Texts.Where(t => t.SecretId == text.SecretId).ToArray();
                bool holds = _Secrets[text.SecretId].Groups.Any(group => group.All(text.Added.ContainsKey) && group.Any(piece => same.Sum(t => t.Added.GetValueOrDefault(piece) - t.Removed.GetValueOrDefault(piece)) > 0));
                if (!holds) continue;
                Found = new CommitSecretFinding { SecretId = text.SecretId, Commit = _Hash ?? "", File = Clean(text.Path) };
                break;
            }

            _Texts.Clear();
        }

        private string? Clean(string? path)
        {
            if (path == null) return null;
            foreach (string piece in _Secrets.Values.SelectMany(s => s.Groups).SelectMany(g => g).OrderByDescending(p => p.Length)) path = path.Replace(piece, DeliveredSecretSet.Mark, StringComparison.Ordinal);
            return path.Length <= _MaxPath ? path : path.Substring(0, _MaxPath);
        }
    }
}
