namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Decides whether two slices of one plan may run at the same time (R17-5.11): neither depends on the other, both
    /// name owned paths, their owned paths do not overlap (glob-aware, case-insensitive on hosts whose file system is),
    /// and neither owns a path the other reads. Stateless and thread safe.
    /// </summary>
    public static class SliceDisjointness
    {
        #region Public-Methods

        /// <summary>
        /// Check two slices.
        /// </summary>
        /// <param name="a">First slice.</param>
        /// <param name="b">Second slice.</param>
        /// <param name="ignoreCase">True when paths differing only in case name the same file on the host.</param>
        /// <returns>The result; <see cref="SliceDisjointnessResult.Disjoint"/> when they may run together.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a or b is null.</exception>
        public static SliceDisjointnessResult Check(SliceFootprint a, SliceFootprint b, bool ignoreCase)
        {
            if (a == null) throw new ArgumentNullException(nameof(a));
            if (b == null) throw new ArgumentNullException(nameof(b));

            if (a.Ancestors.Contains(b.Key) || b.Ancestors.Contains(a.Key))
                return new SliceDisjointnessResult { Kind = SliceOverlapKindEnum.Dependency };
            if (a.OwnedPaths.Count == 0 || b.OwnedPaths.Count == 0)
                return new SliceDisjointnessResult { Kind = SliceOverlapKindEnum.EmptyOwnedPaths };

            string? owned = FirstOverlap(a.OwnedPaths, b.OwnedPaths, ignoreCase);
            if (owned != null) return new SliceDisjointnessResult { Kind = SliceOverlapKindEnum.OwnedPaths, Detail = owned };

            string? read = FirstOverlap(a.OwnedPaths, b.ReadsPaths, ignoreCase) ?? FirstOverlap(b.OwnedPaths, a.ReadsPaths, ignoreCase);
            if (read != null) return new SliceDisjointnessResult { Kind = SliceOverlapKindEnum.OwnedRead, Detail = read };

            return new SliceDisjointnessResult();
        }

        /// <summary>
        /// Whether paths that differ only in case name the same file on the Admiral's host: false on Linux, true on
        /// Windows and macOS (whose default file systems ignore case). A Harbor's host is not known at admission, so a
        /// vessel placed on a Harbor is checked case-insensitively, which can only hold slices back, never run two that
        /// collide.
        /// </summary>
        /// <param name="placedOnHarbor">Whether the vessel's work runs on a Harbor.</param>
        /// <returns>True to compare paths without case.</returns>
        public static bool HostIgnoresCase(bool placedOnHarbor)
        {
            return placedOnHarbor || !OperatingSystem.IsLinux();
        }

        #endregion

        #region Private-Methods

        private static string? FirstOverlap(List<string> left, List<string> right, bool ignoreCase)
        {
            foreach (string x in left)
            {
                foreach (string y in right)
                {
                    string l = ignoreCase ? x.ToLowerInvariant() : x;
                    string r = ignoreCase ? y.ToLowerInvariant() : y;
                    if (OwnedPathMatcher.Overlaps(l, r)) return String.Equals(l, r, StringComparison.Ordinal) ? x : x + " and " + y;
                }
            }

            return null;
        }

        #endregion
    }
}
