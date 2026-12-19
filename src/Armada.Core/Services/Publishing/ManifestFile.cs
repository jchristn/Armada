namespace Armada.Core.Services.Publishing
{
    using System;

    /// <summary>
    /// One manifest file of a repository.
    /// </summary>
    public class ManifestFile
    {
        /// <summary>
        /// Path from the root of the repository, with forward slashes.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Text of the file.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="path">Path from the root of the repository.</param>
        /// <param name="text">Text of the file.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ManifestFile(string path, string text)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }
    }
}
