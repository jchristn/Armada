namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Decides whether a git command line writes refs or worktree registrations that every dock of a shared clone sees,
    /// and so must run under the clone's <see cref="SharedCloneLock"/>. Commands that only move the dock's own branch
    /// (commit, merge, reset, rebase) are not included: they touch one loose ref no other dock writes, and locking them
    /// would serialize every commit on a repository.
    /// </summary>
    public static class GitRefWriteClassifier
    {
        #region Private-Members

        private static readonly HashSet<string> _AlwaysWrites = new HashSet<string>(StringComparer.Ordinal)
        {
            "fetch", "push", "pull", "update-ref", "pack-refs", "gc"
        };

        private static readonly HashSet<string> _WorktreeWrites = new HashSet<string>(StringComparer.Ordinal)
        {
            "add", "remove", "prune", "move", "repair"
        };

        private static readonly HashSet<string> _RemoteWrites = new HashSet<string>(StringComparer.Ordinal)
        {
            "prune", "update", "set-head"
        };

        private static readonly HashSet<string> _BranchListFlags = new HashSet<string>(StringComparer.Ordinal)
        {
            "--list", "-l", "--show-current", "-a", "--all", "-r", "--remotes", "--contains", "--no-contains", "--merged",
            "--no-merged", "--points-at", "-v", "-vv", "--verbose"
        };

        private static readonly HashSet<string> _CheckoutCreateFlags = new HashSet<string>(StringComparer.Ordinal)
        {
            "-b", "-B", "-c", "-C", "--orphan"
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the git arguments (without the leading "git") write shared refs or worktree registrations.
        /// </summary>
        /// <param name="args">The arguments passed to git.</param>
        /// <returns>True when the command must hold the clone lock.</returns>
        public static bool WritesSharedRefs(IReadOnlyList<string>? args)
        {
            if (args == null || args.Count == 0) return false;

            int index = SkipGlobalOptions(args);
            if (index >= args.Count) return false;
            string subcommand = args[index];
            string? next = index + 1 < args.Count ? args[index + 1] : null;

            if (_AlwaysWrites.Contains(subcommand)) return true;

            switch (subcommand)
            {
                case "worktree":
                    return next != null && _WorktreeWrites.Contains(next);
                case "remote":
                    return next != null && _RemoteWrites.Contains(next);
                case "branch":
                    return BranchWrites(args, index + 1);
                case "tag":
                    return TagWrites(args, index + 1);
                case "checkout":
                case "switch":
                    return AnyOf(args, index + 1, _CheckoutCreateFlags);
                default:
                    return false;
            }
        }

        #endregion

        #region Private-Methods

        private static int SkipGlobalOptions(IReadOnlyList<string> args)
        {
            int index = 0;
            while (index < args.Count && args[index].StartsWith("-", StringComparison.Ordinal))
            {
                // -c name=value and -C path take the next argument; other global options are one token.
                if (args[index] == "-c" || args[index] == "-C") index += 2;
                else index += 1;
            }

            return index;
        }

        private static bool BranchWrites(IReadOnlyList<string> args, int start)
        {
            if (start >= args.Count) return false; // "git branch" alone lists branches.
            for (int i = start; i < args.Count; i++)
            {
                string arg = args[i];
                if (_BranchListFlags.Contains(arg)) return false;
                if (arg.StartsWith("--format", StringComparison.Ordinal) || arg.StartsWith("--sort", StringComparison.Ordinal)) return false;
            }

            return true;
        }

        private static bool TagWrites(IReadOnlyList<string> args, int start)
        {
            bool positional = false;
            for (int i = start; i < args.Count; i++)
            {
                string arg = args[i];
                if (arg == "-l" || arg == "--list" || arg.StartsWith("--contains", StringComparison.Ordinal) || arg.StartsWith("--points-at", StringComparison.Ordinal)) return false;
                if (arg == "-d" || arg == "--delete") return true;
                if (!arg.StartsWith("-", StringComparison.Ordinal)) positional = true;
            }

            return positional;
        }

        private static bool AnyOf(IReadOnlyList<string> args, int start, HashSet<string> flags)
        {
            for (int i = start; i < args.Count; i++)
            {
                if (flags.Contains(args[i])) return true;
            }

            return false;
        }

        #endregion
    }
}
