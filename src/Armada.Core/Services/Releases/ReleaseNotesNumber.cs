namespace Armada.Core.Services.Releases
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Notes are written for the proposed version. When a person approves another number, the notes name that number.
    /// </summary>
    public static class ReleaseNotesNumber
    {
        /// <summary>
        /// The notes with every mention of the proposed version, alone or as a tag with a leading v, replaced by the approved one.
        /// Other version numbers, such as a dependency's, are left alone.
        /// </summary>
        /// <param name="notes">Notes, or null.</param>
        /// <param name="proposed">The version the notes were written for, or null.</param>
        /// <param name="approved">The version a person approved, or null.</param>
        /// <returns>The notes, changed or as they were.</returns>
        public static string? Renumber(string? notes, string? proposed, string? approved)
        {
            if (String.IsNullOrEmpty(notes) || String.IsNullOrWhiteSpace(proposed) || String.IsNullOrWhiteSpace(approved)) return notes;
            if (String.Equals(proposed, approved, StringComparison.Ordinal)) return notes;
            // Not part of a longer number: no digit, letter, dot or hyphen before it, and none after it but a sentence's full stop.
            string pattern = @"(?<![\w.\-])(v?)" + Regex.Escape(proposed) + @"(?![\w\-]|\.\w)";
            return Regex.Replace(notes, pattern, m => m.Groups[1].Value + approved, RegexOptions.None, TimeSpan.FromSeconds(1));
        }
    }
}
