namespace Armada.Core.Models
{
    /// <summary>
    /// One file's line counts in a unified diff (R17-5.7).
    /// </summary>
    public sealed class DiffStatEntry
    {
        #region Public-Members

        /// <summary>Path of the file (the diff's b-side, forward slashes).</summary>
        public string Path { get; set; } = "";

        /// <summary>Lines added.</summary>
        public int Added { get; set; } = 0;

        /// <summary>Lines removed.</summary>
        public int Removed { get; set; } = 0;

        #endregion
    }
}
