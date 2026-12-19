namespace Armada.Core.Services.Releases
{
    using System;
    using System.Globalization;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// A version of a release: major, minor, patch and an optional pre-release label (AG-8.11).
    /// </summary>
    public sealed class ReleaseVersion : IComparable<ReleaseVersion>
    {
        private static readonly Regex _Shape = new Regex(@"^(?<major>0|[1-9]\d{0,8})\.(?<minor>0|[1-9]\d{0,8})\.(?<patch>0|[1-9]\d{0,8})(?:-(?<label>[0-9A-Za-z-]+(?:\.[0-9A-Za-z-]+)*))?$", RegexOptions.CultureInvariant);

        private ReleaseVersion(int major, int minor, int patch, string? label)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            Label = label;
        }

        /// <summary>
        /// Major number.
        /// </summary>
        public int Major { get; }

        /// <summary>
        /// Minor number.
        /// </summary>
        public int Minor { get; }

        /// <summary>
        /// Patch number.
        /// </summary>
        public int Patch { get; }

        /// <summary>
        /// Pre-release label, or null.
        /// </summary>
        public string? Label { get; }

        /// <summary>
        /// Read a version such as <c>1.4.0</c> or <c>2.0.0-rc.1</c>. A leading v is read past.
        /// </summary>
        /// <param name="text">Text.</param>
        /// <param name="version">The version, or null.</param>
        /// <returns>True when it is one.</returns>
        public static bool TryParse(string? text, out ReleaseVersion? version)
        {
            version = null;
            if (String.IsNullOrWhiteSpace(text)) return false;
            string trimmed = text.Trim();
            if (trimmed.StartsWith('v')) trimmed = trimmed.Substring(1);
            Match match = _Shape.Match(trimmed);
            if (!match.Success) return false;
            version = new ReleaseVersion(Number(match, "major"), Number(match, "minor"), Number(match, "patch"), match.Groups["label"].Success ? match.Groups["label"].Value : null);
            return true;
        }

        /// <summary>
        /// The next version. From a pre-release the next patch is the release it leads to.
        /// </summary>
        /// <param name="bump">How far.</param>
        /// <returns>The version.</returns>
        public ReleaseVersion Next(VersionBumpEnum bump)
        {
            if (Label != null && bump == VersionBumpEnum.Patch) return new ReleaseVersion(Major, Minor, Patch, null);
            switch (bump)
            {
                case VersionBumpEnum.Major: return new ReleaseVersion(Major + 1, 0, 0, null);
                case VersionBumpEnum.Minor: return new ReleaseVersion(Major, Minor + 1, 0, null);
                default: return new ReleaseVersion(Major, Minor, Patch + 1, null);
            }
        }

        /// <inheritdoc />
        public int CompareTo(ReleaseVersion? other)
        {
            if (other == null) return 1;
            int numbers = Major != other.Major ? Major.CompareTo(other.Major) : Minor != other.Minor ? Minor.CompareTo(other.Minor) : Patch.CompareTo(other.Patch);
            if (numbers != 0) return numbers;
            if (Label == null || other.Label == null) return Label == other.Label ? 0 : Label == null ? 1 : -1;
            string[] mine = Label.Split('.');
            string[] theirs = other.Label.Split('.');
            for (int i = 0; i < Math.Min(mine.Length, theirs.Length); i++)
            {
                bool a = Int32.TryParse(mine[i], NumberStyles.None, CultureInfo.InvariantCulture, out int left);
                bool b = Int32.TryParse(theirs[i], NumberStyles.None, CultureInfo.InvariantCulture, out int right);
                int order = a && b ? left.CompareTo(right) : a != b ? (a ? -1 : 1) : String.CompareOrdinal(mine[i], theirs[i]);
                if (order != 0) return order;
            }

            return mine.Length.CompareTo(theirs.Length);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Major + "." + Minor + "." + Patch + (Label == null ? "" : "-" + Label);
        }

        private static int Number(Match match, string group)
        {
            return Int32.Parse(match.Groups[group].Value, NumberStyles.None, CultureInfo.InvariantCulture);
        }
    }
}
