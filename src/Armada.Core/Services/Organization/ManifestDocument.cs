namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// A manifest read from its text: the organization, why it does not validate, and the line of each field, so that a
    /// later check can name the line too.
    /// </summary>
    public sealed class ManifestDocument
    {
        #region Public-Members

        /// <summary>
        /// The organization, or null when the text is no manifest at all.
        /// </summary>
        public OrganizationManifest? Manifest { get; set; } = null;

        /// <summary>
        /// Why it does not validate, each with its line.
        /// </summary>
        public List<ManifestValidationError> Errors { get; } = new List<ManifestValidationError>();

        /// <summary>
        /// Whether it validates.
        /// </summary>
        public bool Valid => Manifest != null && Errors.Count == 0;

        #endregion

        #region Private-Members

        private readonly Dictionary<string, int[]> _Marks = new Dictionary<string, int[]>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remember where a field is.
        /// </summary>
        /// <param name="path">Path, such as employees[2].manager.</param>
        /// <param name="line">Line, counted from 1.</param>
        /// <param name="column">Column, counted from 1.</param>
        public void Mark(string path, int line, int column)
        {
            if (!String.IsNullOrEmpty(path)) _Marks[path] = new[] { line, column };
        }

        /// <summary>
        /// Add an error at a field. A path that was never marked takes the line of its nearest marked parent.
        /// </summary>
        /// <param name="path">Path of the field.</param>
        /// <param name="message">What is wrong and how to fix it.</param>
        public void Error(string path, string message)
        {
            int[] mark = Find(path);
            Errors.Add(new ManifestValidationError { Line = mark[0], Column = mark[1], Path = path ?? "", Message = message ?? "" });
        }

        /// <summary>
        /// Whether the file writes a field, even as null or as an empty list.
        /// </summary>
        /// <param name="path">Path of the field.</param>
        /// <returns>True when the field is in the file.</returns>
        public bool Has(string path)
        {
            return !String.IsNullOrEmpty(path) && _Marks.ContainsKey(path);
        }

        /// <summary>
        /// Line of a field, or of its nearest marked parent, or 0.
        /// </summary>
        /// <param name="path">Path of the field.</param>
        /// <returns>Line, counted from 1, or 0.</returns>
        public int LineOf(string path)
        {
            return Find(path)[0];
        }

        #endregion

        #region Private-Methods

        private int[] Find(string? path)
        {
            string current = path ?? "";
            while (current.Length > 0)
            {
                if (_Marks.TryGetValue(current, out int[]? mark)) return mark;
                int cut = Math.Max(current.LastIndexOf('.'), current.LastIndexOf('['));
                current = cut <= 0 ? "" : current.Substring(0, cut);
            }

            return new[] { 0, 0 };
        }

        #endregion
    }
}
