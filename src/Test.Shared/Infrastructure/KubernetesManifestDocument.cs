namespace Test.Shared.Infrastructure
{
    using System;

    /// <summary>
    /// One YAML document of a Kubernetes manifest file or of <c>kubectl kustomize</c> output, as read by
    /// <c>Services.KubernetesManifests</c>: its top-level kind, its metadata name and its text.
    /// </summary>
    public sealed class KubernetesManifestDocument
    {
        /// <summary>
        /// File or directory the document came from.
        /// </summary>
        public string Source { get; }

        /// <summary>
        /// Top-level <c>kind</c>.
        /// </summary>
        public string Kind { get; }

        /// <summary>
        /// <c>metadata.name</c>, or empty when there is none.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// The document text.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="source">File or directory the document came from.</param>
        /// <param name="kind">Top-level kind.</param>
        /// <param name="name">Metadata name.</param>
        /// <param name="text">Document text.</param>
        /// <exception cref="ArgumentNullException">When an argument is null.</exception>
        public KubernetesManifestDocument(string source, string kind, string name, string text)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Kind = kind ?? throw new ArgumentNullException(nameof(kind));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }
    }
}
