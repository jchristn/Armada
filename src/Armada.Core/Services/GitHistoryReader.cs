namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Read-only history queries for GitService: commit activity, logs and ranges, trailer and subject searches,
    /// changed files and branch tips with divergence. Split from GitService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class GitHistoryReader
    {
        #region Private-Members

        private readonly string _Header = "[GitHistoryReader] ";
        private readonly GitService _Git;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal GitHistoryReader(GitService admiral)
        {
            _Git = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        public async Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branch)) throw new ArgumentNullException(nameof(branch));
            if (Math.Abs(utcOffsetMinutes) > Constants.VesselHistoryMaxUtcOffsetMinutes) throw new ArgumentOutOfRangeException(nameof(utcOffsetMinutes));
            DateTime from = DateTime.SpecifyKind(fromDate.Date, DateTimeKind.Unspecified);
            DateTime to = DateTime.SpecifyKind(toDate.Date, DateTimeKind.Unspecified);
            if (to < from) throw new ArgumentOutOfRangeException(nameof(toDate), "toDate is before fromDate");

            VesselCommitActivity activity = new VesselCommitActivity();
            activity.Branch = branch;
            activity.From = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            activity.To = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            activity.UtcOffsetMinutes = utcOffsetMinutes;
            int dayCount = (int)(to - from).TotalDays + 1;
            int[] counts = new int[dayCount];
            for (int d = 0; d < dayCount; d++)
            {
                activity.Days.Add(new VesselCommitActivityDay { Date = from.AddDays(d).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) });
            }

            string? tip = await _Git.ResolveBranchTipAsync(repoPath, branch, token).ConfigureAwait(false);
            if (tip == null)
            {
                activity.Error = "Branch " + branch + " was not found or has no commits";
                return activity;
            }

            long? first = null;
            long? last = null;
            string tipOutput = await _Git.Processes.RunGitAsync(repoPath, token, "log", "--no-show-signature", "-1", "--format=%ct", tip, "--").ConfigureAwait(false);
            foreach (long seconds in ParseUnixSecondsLines(tipOutput)) last = seconds;
            string rootOutput = await _Git.Processes.RunGitAsync(repoPath, token, "log", "--no-show-signature", "--max-parents=0", "--format=%ct", tip, "--").ConfigureAwait(false);
            foreach (long seconds in ParseUnixSecondsLines(rootOutput))
            {
                if (!first.HasValue || seconds < first.Value) first = seconds;
            }

            // The range in UTC: local midnight of fromDate to local midnight after toDate, shifted by the offset. git's
            // --since/--until get a day of slack on each side; the exact bounds are applied here.
            long offsetSeconds = utcOffsetMinutes * 60L;
            long rangeStart = new DateTimeOffset(from, TimeSpan.Zero).ToUnixTimeSeconds() - offsetSeconds;
            long rangeEnd = new DateTimeOffset(to.AddDays(1), TimeSpan.Zero).ToUnixTimeSeconds() - offsetSeconds;
            string since = "--since=@" + (rangeStart - 86400L).ToString(CultureInfo.InvariantCulture) + " +0000";
            string until = "--until=@" + (rangeEnd + 86400L).ToString(CultureInfo.InvariantCulture) + " +0000";
            string rangeOutput = await _Git.Processes.RunGitAsync(repoPath, token, "log", "--no-show-signature", "--format=%ct", since, until, tip, "--").ConfigureAwait(false);

            foreach (long seconds in ParseUnixSecondsLines(rangeOutput))
            {
                if (!first.HasValue || seconds < first.Value) first = seconds;
                if (!last.HasValue || seconds > last.Value) last = seconds;
                if (seconds < rangeStart || seconds >= rangeEnd) continue;
                int index = (int)((seconds - rangeStart) / 86400L);
                if (index >= 0 && index < dayCount) counts[index]++;
            }

            int total = 0;
            int max = 0;
            for (int d = 0; d < dayCount; d++)
            {
                activity.Days[d].Count = counts[d];
                total += counts[d];
                if (counts[d] > max) max = counts[d];
            }

            activity.TotalCommits = total;
            activity.MaxDayCount = max;
            activity.FirstCommitUtc = first.HasValue ? DateTimeOffset.FromUnixTimeSeconds(first.Value).UtcDateTime : null;
            activity.LastCommitUtc = last.HasValue ? DateTimeOffset.FromUnixTimeSeconds(last.Value).UtcDateTime : null;
            return activity;
        }

        /// <inheritdoc />
        public async Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(tipSha)) throw new ArgumentNullException(nameof(tipSha));
            if (!GitRevisionNames.IsFullCommitId(tipSha)) throw new ArgumentException("tipSha must be a full commit id", nameof(tipSha));
            if (skip < 0) throw new ArgumentOutOfRangeException(nameof(skip));
            if (limit < 1 || limit > Constants.VesselHistoryMaxPageSize) throw new ArgumentOutOfRangeException(nameof(limit), "limit must be between 1 and " + Constants.VesselHistoryMaxPageSize + ".");

            List<string> args = new List<string>
            {
                "log", "--no-show-signature", "--date-order", "-z", "--no-color", "--no-ext-diff", "--no-textconv",
                "--format=" + GitMachineOutputParser.CommitLogFormat,
                "--raw", "--numstat", "-M", "--root", "--diff-merges=first-parent",
                "--skip=" + skip.ToString(CultureInfo.InvariantCulture),
                "--max-count=" + (limit + 1).ToString(CultureInfo.InvariantCulture)
            };
            if (untilUnixSeconds.HasValue)
                args.Add("--until=@" + untilUnixSeconds.Value.ToString(CultureInfo.InvariantCulture) + " +0000");
            args.Add(tipSha);
            args.Add("--");

            string output = await _Git.Processes.RunGitAsync(repoPath, token, args.ToArray()).ConfigureAwait(false);
            List<VesselCommit> commits = GitMachineOutputParser.ParseCommitLogZ(output, Constants.VesselHistoryMaxFilesPerCommit);

            GitCommitLogPage page = new GitCommitLogPage();
            page.HasMore = commits.Count > limit;
            page.Commits = commits.Count > limit ? commits.GetRange(0, limit) : commits;
            return page;
        }

        /// <inheritdoc />
        public async Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(fromRef)) throw new ArgumentNullException(nameof(fromRef));
            if (String.IsNullOrEmpty(toRef)) throw new ArgumentNullException(nameof(toRef));
            GitService.RequireRevision(fromRef, nameof(fromRef));
            GitService.RequireRevision(toRef, nameof(toRef));
            if (limit < 1 || limit > GitCommitRange.MaxLimit) throw new ArgumentOutOfRangeException(nameof(limit), "limit must be between 1 and " + GitCommitRange.MaxLimit + ".");

            try
            {
                string? from = await _Git.ResolveCommitShaAsync(repoPath, fromRef, token).ConfigureAwait(false);
                if (from == null) return null;
                string? to = await _Git.ResolveCommitShaAsync(repoPath, toRef, token).ConfigureAwait(false);
                if (to == null) return null;

                GitProcessResult count = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", token, "rev-list", "--count", from + ".." + to).ConfigureAwait(false);
                if (!count.Succeeded || !Int32.TryParse(count.StandardOutput.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int total)) return null;

                GitCommitRange range = new GitCommitRange { FromSha = from, ToSha = to, TotalCount = total };
                if (total == 0) return range;

                GitProcessResult log = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", token,
                    "log", "--no-show-signature", "--date-order", "-z", "--no-color", "--no-ext-diff", "--no-textconv",
                    "--format=" + GitMachineOutputParser.CommitLogFormat,
                    "--raw", "--numstat", "-M", "--diff-merges=first-parent",
                    "--max-count=" + limit.ToString(CultureInfo.InvariantCulture),
                    from + ".." + to, "--").ConfigureAwait(false);
                if (!log.Succeeded) return null;

                foreach (VesselCommit commit in GitMachineOutputParser.ParseCommitLogZ(log.StandardOutput, GitCommitRange.MaxPathsPerCommit))
                {
                    GitCommitInfo info = new GitCommitInfo
                    {
                        Sha = commit.Sha,
                        AuthorName = commit.AuthorName,
                        AuthorEmail = commit.AuthorEmail,
                        AuthoredUtc = commit.AuthoredUtc,
                        CommittedUtc = commit.CommittedUtc,
                        Subject = commit.Subject,
                        IsMerge = commit.IsMerge,
                        Trailers = GitTrailerParser.Parse(commit.Body),
                        ChangedPathTotal = Math.Max(commit.FilesChanged, commit.Files.Count)
                    };
                    foreach (GitChangedFile file in commit.Files)
                    {
                        if (!String.IsNullOrEmpty(file.Path) && info.ChangedPaths.Count < GitCommitRange.MaxPathsPerCommit) info.ChangedPaths.Add(file.Path);
                    }
                    range.Commits.Add(info);
                }

                range.Truncated = range.TotalCount > range.Commits.Count;
                return range;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Git.Logging.Debug(_Header + "commit range " + fromRef + ".." + toRef + " failed in " + repoPath + ": " + ex.Message);
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(revision)) throw new ArgumentNullException(nameof(revision));
            if (String.IsNullOrEmpty(trailerKey)) throw new ArgumentNullException(nameof(trailerKey));
            if (String.IsNullOrEmpty(trailerValue)) throw new ArgumentNullException(nameof(trailerValue));

            List<string> found = new List<string>();
            int limit = Math.Max(1, maxCount);
            if (!await _Git.RefResolvesAsync(repoPath, revision, token).ConfigureAwait(false)) return found;

            // The grep narrows the walk to messages that mention the value; the parsed trailers then decide, so a message
            // that only quotes the value in prose is not a match. The candidate window is wider than the result limit for
            // that reason.
            List<string> args = new List<string>
            {
                "log",
                revision,
                "--fixed-strings",
                "--grep=" + trailerValue,
                "--max-count=" + (limit * 4).ToString(CultureInfo.InvariantCulture),
                "--format=%H%x09%(trailers:key=" + trailerKey + ",valueonly,separator=%x09)"
            };
            if (sinceUtc.HasValue)
                args.Add("--since=" + sinceUtc.Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture));

            GitProcessResult result;
            try
            {
                result = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", token, args.ToArray()).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Git.Logging.Debug(_Header + "trailer search failed in " + repoPath + ": " + ex.Message);
                return found;
            }

            if (!result.Succeeded || String.IsNullOrEmpty(result.StandardOutput)) return found;
            foreach (string rawLine in result.StandardOutput.Replace("\r", String.Empty).Split('\n'))
            {
                string[] fields = rawLine.Split('\t');
                if (fields.Length < 2 || String.IsNullOrWhiteSpace(fields[0])) continue;
                bool matches = false;
                for (int i = 1; i < fields.Length; i++)
                {
                    if (String.Equals(fields[i].Trim(), trailerValue, StringComparison.Ordinal)) matches = true;
                }

                if (matches) found.Add(fields[0].Trim());
                if (found.Count >= limit) break;
            }

            return found;
        }

        internal static List<long> ParseUnixSecondsLines(string output)
        {
            List<long> values = new List<long>();
            foreach (string line in (output ?? String.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (Int64.TryParse(line, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long seconds)) values.Add(seconds);
            }
            return values;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default)
        {
            List<string> results = new List<string>();
            if (String.IsNullOrEmpty(worktreePath) || paths == null || paths.Count == 0) return results;

            int perPath = Math.Max(1, maxPerPath);
            foreach (string path in paths)
            {
                if (String.IsNullOrWhiteSpace(path)) continue;
                try
                {
                    string output = await _Git.Processes.RunGitAsync(worktreePath, token,
                        "log", "-n", perPath.ToString(), "--pretty=format:%h %s", "--", path).ConfigureAwait(false);
                    foreach (string raw in output.Replace("\r\n", "\n").Split('\n'))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0) continue;
                        results.Add(path.Trim() + ": " + line);
                    }
                }
                catch
                {
                    // Best-effort: an unknown path or a git failure contributes no entries.
                }
            }
            return results;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default)
        {
            List<string> found = new List<string>();
            if (String.IsNullOrEmpty(worktreePath) || terms == null || terms.Count == 0) return found;

            foreach (string term in terms)
            {
                if (String.IsNullOrWhiteSpace(term)) continue;
                bool present = false;

                // A tracked filename containing the term.
                try
                {
                    string files = await _Git.Processes.RunGitAsync(worktreePath, token, "ls-files", "*" + term + "*").ConfigureAwait(false);
                    if (!String.IsNullOrWhiteSpace(files)) present = true;
                }
                catch { }

                // Or the term appears in tracked file contents.
                if (!present)
                {
                    try
                    {
                        // git grep exits 1 when nothing matches: an answer, not a failure.
                        GitProcessResult grep = await _Git.Processes.ExecuteProcessAsync(worktreePath, "git", GitService.NoMatch, token, "grep", "-l", "-F", "-e", term).ConfigureAwait(false);
                        if (grep.Succeeded && !String.IsNullOrWhiteSpace(grep.StandardOutput)) present = true;
                    }
                    catch { }
                }

                if (present) found.Add(term.Trim());
            }
            return found;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(startCommit)) throw new ArgumentNullException(nameof(startCommit));

            HashSet<string> changedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // --no-renames reports both sides of a rename; -z keeps unusual path names verbatim (no C-quoting).
            string committedOutput = await _Git.Processes.RunGitAsync(worktreePath, token, "diff", "--no-renames", "--name-only", "-z", startCommit + "..HEAD").ConfigureAwait(false);
            GitService.AddChangedPaths(committedOutput, changedFiles);

            string workingTreeOutput = await _Git.Processes.RunGitAsync(worktreePath, token, "diff", "--no-renames", "--name-only", "-z", "HEAD").ConfigureAwait(false);
            GitService.AddChangedPaths(workingTreeOutput, changedFiles);

            string untrackedOutput = await _Git.Processes.RunGitAsync(worktreePath, token, "ls-files", "-z", "--others", "--exclude-standard").ConfigureAwait(false);
            GitService.AddChangedPaths(untrackedOutput, changedFiles);

            return changedFiles
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// List the local branches in a repository with their tip commit, without measuring divergence (one git
        /// command). Ahead and behind are left at zero; fill them for the branches shown with
        /// <see cref="MeasureBranchDivergenceAsync"/>. Each name is the path under refs/heads.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch, flagged in the result (for example "main").</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branches, default branch first, then by name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        public async Task<IReadOnlyList<BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            // %(refname) stays refs/heads/<name> when a tag uses the same short name. The listed name is that path.
            // Field separator is the unit separator (\x1f) so commit text cannot split a record.
            string format = "%(refname)\x1f%(HEAD)\x1f%(objectname:short)\x1f%(committerdate:iso-strict)\x1f%(contents:subject)";
            string raw = await _Git.Processes.RunGitAsync(repoPath, token, "for-each-ref", "--format=" + format, "refs/heads/").ConfigureAwait(false);

            List<BranchInfo> branches = new List<BranchInfo>();
            string[] lines = raw.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                string[] parts = line.Split('\x1f');
                if (parts.Length < 3) continue;

                BranchInfo info = new BranchInfo();
                info.Name = GitService.LocalBranchName(parts[0].Trim());
                info.IsCurrent = parts.Length > 1 && parts[1].Trim() == "*";
                info.CommitHash = parts.Length > 2 ? parts[2].Trim() : null;
                if (parts.Length > 3 && DateTimeOffset.TryParse(parts[3].Trim(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTimeOffset parsedDate))
                    info.CommitDate = parsedDate.UtcDateTime;
                info.CommitSubject = parts.Length > 4 ? parts[4].Trim() : null;
                info.IsDefault = String.Equals(info.Name, defaultBranch, StringComparison.Ordinal);
                branches.Add(info);
            }

            branches.Sort((a, b) =>
            {
                if (a.IsDefault && !b.IsDefault) return -1;
                if (!a.IsDefault && b.IsDefault) return 1;
                return String.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });

            return branches;
        }

        /// <summary>
        /// Fill Ahead and Behind on each branch, relative to the default branch: one git command per branch other
        /// than the default branch, which stays at zero. The comparison uses the refs/heads form of each name, so a tag
        /// that shares a branch's name is never compared. A branch whose divergence cannot be read keeps zeros.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch to measure against (for example "main").</param>
        /// <param name="branches">Branches to measure, as listed by <see cref="ListBranchTipsAsync"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty, or branches is null.</exception>
        public async Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<BranchInfo> branches, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (branches == null) throw new ArgumentNullException(nameof(branches));

            foreach (BranchInfo info in branches)
            {
                if (info.IsDefault || String.Equals(info.Name, defaultBranch, StringComparison.Ordinal)) continue;
                try
                {
                    string counts = await _Git.Processes.RunGitAsync(
                        repoPath,
                        token,
                        "rev-list",
                        "--left-right",
                        "--count",
                        GitService.HeadsRefPrefix + defaultBranch + "..." + GitService.HeadsRefPrefix + info.Name).ConfigureAwait(false);
                    string[] countParts = counts.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    int behind;
                    int ahead;
                    if (countParts.Length == 2
                        && Int32.TryParse(countParts[0], NumberStyles.None, CultureInfo.InvariantCulture, out behind)
                        && Int32.TryParse(countParts[1], NumberStyles.None, CultureInfo.InvariantCulture, out ahead))
                    {
                        // left = commits on default not on branch (branch is behind); right = commits on branch not on default (ahead).
                        info.Behind = behind;
                        info.Ahead = ahead;
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Divergence unknown (for example the default branch does not exist yet); leave zeros.
                }
            }
        }

        #endregion
    }
}
