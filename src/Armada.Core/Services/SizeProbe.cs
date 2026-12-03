namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Measures what a request names against a checkout (R17-5.1): the tracked files its paths, dotted modules and
    /// defined symbols resolve to, their line counts, the paths it names that do not exist yet, and the repository's size.
    /// Three git commands on the dock's host (works the same on the Admiral and on a Harbor); no model call.
    /// </summary>
    public sealed class SizeProbe
    {
        #region Public-Members

        /// <summary>Timeout of each git command, in milliseconds.</summary>
        public const int CommandTimeoutMs = 15000;

        /// <summary>Most named files counted.</summary>
        public const int MaxNamedFiles = 200;

        /// <summary>Most files a directory reference adds.</summary>
        public const int MaxFilesPerDirectory = 50;

        /// <summary>Most files a path suffix or a module adds.</summary>
        public const int MaxFilesPerReference = 10;

        /// <summary>Most files the symbol definitions add.</summary>
        public const int MaxSymbolFiles = 100;

        /// <summary>Most evidence lines kept.</summary>
        public const int MaxEvidence = 20;

        #endregion

        #region Private-Members

        private readonly IHostCommandExecutor _Commands;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Create a probe that runs git through a host's command executor.
        /// </summary>
        /// <param name="commands">The dock host's command executor.</param>
        /// <exception cref="ArgumentNullException">Thrown when commands is null.</exception>
        public SizeProbe(IHostCommandExecutor commands)
        {
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Measure a request against a checkout. Fills the file, line and repository counts, the evidence and the
        /// elapsed time; the caller classes the result.
        /// </summary>
        /// <param name="worktreePath">The checkout (the Architect's dock).</param>
        /// <param name="request">The request text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The measurement.</returns>
        /// <exception cref="ArgumentNullException">Thrown when worktreePath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the checkout's tracked files cannot be listed.</exception>
        public async Task<SizeProbeResult> MeasureAsync(string worktreePath, string? request, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            Stopwatch watch = Stopwatch.StartNew();
            SizeProbeResult result = new SizeProbeResult();

            HostCommandResult listed = await GitAsync(worktreePath, new List<string> { "ls-files", "-z" }, token).ConfigureAwait(false);
            if (!listed.Success) throw new InvalidOperationException("git ls-files failed in " + worktreePath + ": " + listed.StandardError.Trim());
            List<string> tracked = listed.StandardOutput.Split('\0', StringSplitOptions.RemoveEmptyEntries).ToList();
            result.RepositoryFiles = tracked.Count;

            SizeProbeReferenceSet references = SizeProbeReferences.Extract(request);
            List<string> named = new List<string>();
            HashSet<string> namedSet = new HashSet<string>(StringComparer.Ordinal);
            List<string> newPaths = new List<string>();
            HashSet<string> expanded = new HashSet<string>(StringComparer.Ordinal);
            ResolvePaths(references.Paths, tracked, named, namedSet, newPaths, expanded);
            ResolveModules(references.Modules, tracked, named, namedSet);
            if (references.Symbols.Count > 0)
                await ResolveSymbolsAsync(worktreePath, references.Symbols, tracked, named, namedSet, token).ConfigureAwait(false);

            Dictionary<string, int> lines = named.Count > 0
                ? await CountLinesAsync(worktreePath, named, token).ConfigureAwait(false)
                : new Dictionary<string, int>(StringComparer.Ordinal);

            result.NamedFiles = named.Count;
            result.NewFiles = newPaths.Count;
            result.CoveredLines = lines.Values.Sum();
            // What the request names directly (files, modules, symbol definitions, new files) comes before the files of a
            // directory it names, so a large directory cannot crowd out the evidence that matters.
            foreach (string file in named.Where(f => !expanded.Contains(f)))
            {
                if (result.Evidence.Count >= MaxEvidence) break;
                result.Evidence.Add(LinesEvidence(file, lines));
            }
            foreach (string path in newPaths)
            {
                if (result.Evidence.Count >= MaxEvidence) break;
                result.Evidence.Add(path + " (new)");
            }
            foreach (string file in named.Where(f => expanded.Contains(f)))
            {
                if (result.Evidence.Count >= MaxEvidence) break;
                result.Evidence.Add(LinesEvidence(file, lines));
            }
            result.ProbeMs = watch.ElapsedMilliseconds;
            return result;
        }

        /// <summary>
        /// Changed lines in a unified diff: added and removed lines inside hunks.
        /// </summary>
        /// <param name="diff">Unified diff text; null or empty counts zero.</param>
        /// <returns>The count.</returns>
        public static int CountChangedLines(string? diff)
        {
            if (String.IsNullOrEmpty(diff)) return 0;
            int changed = 0;
            bool inHunk = false;
            foreach (string line in diff.Split('\n'))
            {
                if (line.StartsWith("diff --git", StringComparison.Ordinal)) inHunk = false;
                else if (line.StartsWith("@@", StringComparison.Ordinal)) inHunk = true;
                else if (inHunk && (line.StartsWith("+", StringComparison.Ordinal) || line.StartsWith("-", StringComparison.Ordinal))) changed++;
            }
            return changed;
        }

        #endregion

        #region Private-Methods

        private static void ResolvePaths(List<string> paths, List<string> tracked, List<string> named, HashSet<string> namedSet, List<string> newPaths, HashSet<string> expanded)
        {
            HashSet<string> exact = new HashSet<string>(tracked, StringComparer.Ordinal);
            foreach (string reference in paths)
            {
                string path = reference.TrimEnd('/');
                bool directoryForm = reference.EndsWith("/", StringComparison.Ordinal) || !SizeProbeReferences.HasKnownExtension(path);
                if (path.Length == 0) continue;
                if (!directoryForm && exact.Contains(path)) { Add(named, namedSet, path); continue; }

                if (!directoryForm)
                {
                    List<string> suffix = tracked.Where(f => f.EndsWith("/" + path, StringComparison.Ordinal)).Take(MaxFilesPerReference).ToList();
                    if (suffix.Count == 0) suffix = tracked.Where(f => String.Equals(f, path, StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
                    if (suffix.Count > 0) { foreach (string f in suffix) Add(named, namedSet, f); continue; }
                    if (!newPaths.Contains(path, StringComparer.Ordinal)) newPaths.Add(path);
                    continue;
                }

                string prefix = path + "/";
                List<string> under = tracked.Where(f => f.StartsWith(prefix, StringComparison.Ordinal)).Take(MaxFilesPerDirectory).ToList();
                if (under.Count == 0) under = tracked.Where(f => f.Contains("/" + prefix, StringComparison.Ordinal)).Take(MaxFilesPerDirectory).ToList();
                foreach (string f in under)
                    if (!namedSet.Contains(f) && Add(named, namedSet, f)) expanded.Add(f);
            }
        }

        private static string LinesEvidence(string file, Dictionary<string, int> lines)
        {
            int count = lines.TryGetValue(file, out int n) ? n : 0;
            return file + " (" + count.ToString(CultureInfo.InvariantCulture) + " lines)";
        }

        private static void ResolveModules(List<string> modules, List<string> tracked, List<string> named, HashSet<string> namedSet)
        {
            if (modules.Count == 0) return;
            List<string> stems = tracked.Select(Stem).ToList();
            foreach (string module in modules)
            {
                string[] segments = module.Split('.');
                for (int take = segments.Length; take >= 2; take--)
                {
                    string candidate = String.Join("/", segments.Take(take));
                    List<string> hits = new List<string>();
                    for (int i = 0; i < tracked.Count && hits.Count < MaxFilesPerReference; i++)
                    {
                        if (String.Equals(stems[i], candidate, StringComparison.Ordinal) || stems[i].EndsWith("/" + candidate, StringComparison.Ordinal))
                            hits.Add(tracked[i]);
                    }
                    if (hits.Count == 0) continue;
                    foreach (string hit in hits) Add(named, namedSet, hit);
                    break;
                }
            }
        }

        private async Task ResolveSymbolsAsync(string worktreePath, List<string> symbols, List<string> tracked, List<string> named, HashSet<string> namedSet, CancellationToken token)
        {
            string alternation = "(" + String.Join("|", symbols) + ")";
            string keyword = "(class|def|function|interface|struct|enum|record|type|func|fn|trait|module|object)[[:space:]]+" + alternation + "([^A-Za-z0-9_]|$)";
            string member = "(public|private|internal|protected|static|export)[^=;(]*[[:space:]]" + alternation + "[[:space:]]*[(<]";
            HostCommandResult grep = await GitAsync(worktreePath, new List<string> { "grep", "-l", "-I", "-E", "--no-color", "-e", keyword, "-e", member }, token, 1).ConfigureAwait(false);
            if (grep.ExitCode != 0 || grep.TimedOut) return;
            HashSet<string> trackedSet = new HashSet<string>(tracked, StringComparer.Ordinal);
            int added = 0;
            foreach (string line in grep.StandardOutput.Split('\n'))
            {
                string file = line.TrimEnd('\r');
                if (file.Length == 0 || !trackedSet.Contains(file)) continue;
                if (added++ >= MaxSymbolFiles) break;
                Add(named, namedSet, file);
            }
        }

        private async Task<Dictionary<string, int>> CountLinesAsync(string worktreePath, List<string> files, CancellationToken token)
        {
            Dictionary<string, int> lines = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> args = new List<string> { "grep", "-c", "-I", "--no-color", "-e", "^", "--" };
            foreach (string file in files) args.Add(":(literal)" + file);
            HostCommandResult counted = await GitAsync(worktreePath, args, token, 1).ConfigureAwait(false);
            if (counted.ExitCode != 0 || counted.TimedOut) return lines;
            foreach (string raw in counted.StandardOutput.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int colon = line.LastIndexOf(':');
                if (colon <= 0) continue;
                if (Int32.TryParse(line.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                    lines[line.Substring(0, colon)] = n;
            }
            return lines;
        }

        private async Task<HostCommandResult> GitAsync(string worktreePath, List<string> arguments, CancellationToken token, params int[] answers)
        {
            HostCommandRequest request = new HostCommandRequest
            {
                Executable = "git",
                WorkingDirectory = worktreePath,
                Arguments = arguments,
                TimeoutMs = CommandTimeoutMs,
                ExpectedExitCodes = answers.ToList(),
                Label = "size probe"
            };
            return await _Commands.RunAsync(request, token).ConfigureAwait(false);
        }

        private static string Stem(string path)
        {
            int slash = path.LastIndexOf('/');
            int dot = path.LastIndexOf('.');
            return dot > slash + 1 ? path.Substring(0, dot) : path;
        }

        private static bool Add(List<string> named, HashSet<string> namedSet, string file)
        {
            if (named.Count >= MaxNamedFiles) return false;
            if (!namedSet.Add(file)) return false;
            named.Add(file);
            return true;
        }

        #endregion
    }
}
