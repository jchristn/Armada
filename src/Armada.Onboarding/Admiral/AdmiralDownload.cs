namespace Armada.Onboarding.Admiral
{
    using System;
    using System.IO;
    using System.Net.Http;

    /// <summary>
    /// A file streamed from the Admiral. Dispose it after copying <see cref="Content"/>.
    /// </summary>
    public class AdmiralDownload : IDisposable
    {
        /// <summary>
        /// Response stream.
        /// </summary>
        public Stream Content { get; }

        /// <summary>
        /// Content type.
        /// </summary>
        public string ContentType { get; }

        /// <summary>
        /// Length in bytes, or null when unknown.
        /// </summary>
        public long? Length { get; }

        /// <summary>
        /// Suggested file name.
        /// </summary>
        public string FileName { get; }

        private readonly HttpResponseMessage? _Response;
        private readonly IDisposable? _Owner;
        private bool _Disposed = false;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="content">Stream.</param>
        /// <param name="contentType">Content type.</param>
        /// <param name="length">Length, or null.</param>
        /// <param name="fileName">File name.</param>
        /// <param name="response">Response that owns the stream, disposed with this object.</param>
        /// <param name="owner">Client that sent the request, disposed with this object, or null.</param>
        /// <exception cref="ArgumentNullException">Content is null.</exception>
        public AdmiralDownload(Stream content, string contentType, long? length, string fileName, HttpResponseMessage? response = null, IDisposable? owner = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            ContentType = String.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType;
            Length = length;
            FileName = fileName ?? "download";
            _Response = response;
            _Owner = owner;
        }

        /// <summary>
        /// Dispose the stream and the response.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Dispose pattern.
        /// </summary>
        /// <param name="disposing">Whether called from Dispose.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_Disposed) return;
            if (disposing)
            {
                Content.Dispose();
                _Response?.Dispose();
                _Owner?.Dispose();
            }
            _Disposed = true;
        }
    }
}
