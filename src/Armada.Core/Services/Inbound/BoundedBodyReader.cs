namespace Armada.Core.Services.Inbound
{
    using System;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Reads the body of an unauthenticated inbound call (a Teams call, a trigger delivery) under a limit, whether or not the
    /// sender declared its length (O-28). A declared length over the limit is refused before reading; a chunked body is
    /// decoded here, chunk by chunk, and reading stops as soon as the limit is passed, so a sender cannot make the server hold
    /// more than the limit by leaving the length out.
    /// </summary>
    public static class BoundedBodyReader
    {
        #region Private-Members

        private const int _MaxLineBytes = 4096;
        private const int _MaxTrailerLines = 64;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a request body under a limit.
        /// </summary>
        /// <param name="declaredLength">The declared Content-Length, or 0 or less when none was sent.</param>
        /// <param name="chunked">Whether the body comes with chunked transfer encoding.</param>
        /// <param name="raw">The raw body stream of the connection, read only for a chunked body.</param>
        /// <param name="readDeclared">Reads a body of declared length whole; called only when that length is within the limit.</param>
        /// <param name="maxBytes">The largest body taken.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The body, or the word that it was over the limit. Broken chunk framing reads as an empty body, which the caller refuses.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="raw"/> or <paramref name="readDeclared"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">When <paramref name="maxBytes"/> is negative.</exception>
        public static async Task<BoundedBody> ReadAsync(long declaredLength, bool chunked, Stream raw, Func<byte[]?> readDeclared, int maxBytes, CancellationToken token = default)
        {
            if (raw == null) throw new ArgumentNullException(nameof(raw));
            if (readDeclared == null) throw new ArgumentNullException(nameof(readDeclared));
            if (maxBytes < 0) throw new ArgumentOutOfRangeException(nameof(maxBytes));
            if (declaredLength > maxBytes) return new BoundedBody(null, true);
            if (chunked)
            {
                try
                {
                    return await ReadChunkedAsync(raw, maxBytes, token).ConfigureAwait(false);
                }
                catch (InvalidDataException)
                {
                    return new BoundedBody(null, false);
                }
            }

            byte[] body = readDeclared() ?? Array.Empty<byte>();
            return body.Length > maxBytes ? new BoundedBody(null, true) : new BoundedBody(body, false);
        }

        /// <summary>
        /// Decode a chunked body from its raw stream, stopping as soon as the decoded body would pass the limit.
        /// </summary>
        /// <param name="raw">The raw stream, positioned at the first chunk size line.</param>
        /// <param name="maxBytes">The largest body taken.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The body, or the word that it was over the limit.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="raw"/> is null.</exception>
        /// <exception cref="InvalidDataException">When the chunk framing is broken or a line is too long.</exception>
        public static async Task<BoundedBody> ReadChunkedAsync(Stream raw, int maxBytes, CancellationToken token = default)
        {
            if (raw == null) throw new ArgumentNullException(nameof(raw));
            using MemoryStream body = new MemoryStream();
            while (true)
            {
                string line = await ReadLineAsync(raw, token).ConfigureAwait(false);
                int semicolon = line.IndexOf(';');
                string hex = (semicolon >= 0 ? line.Substring(0, semicolon) : line).Trim();
                if (hex.Length == 0 || hex.Length > 15 || !Int64.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out long size) || size < 0)
                    throw new InvalidDataException("A chunk size line is not a hexadecimal number.");
                if (size == 0)
                {
                    for (int i = 0; i < _MaxTrailerLines; i++)
                        if ((await ReadLineAsync(raw, token).ConfigureAwait(false)).Length == 0) return new BoundedBody(body.ToArray(), false);
                    throw new InvalidDataException("Too many trailer lines.");
                }

                if (body.Length + size > maxBytes) return new BoundedBody(null, true);
                await CopyExactlyAsync(raw, body, (int)size, token).ConfigureAwait(false);
                if ((await ReadLineAsync(raw, token).ConfigureAwait(false)).Length != 0) throw new InvalidDataException("A chunk does not end where its size says.");
            }
        }

        #endregion

        #region Private-Methods

        private static async Task<string> ReadLineAsync(Stream raw, CancellationToken token)
        {
            StringBuilder line = new StringBuilder();
            byte[] one = new byte[1];
            while (true)
            {
                int read = await raw.ReadAsync(one.AsMemory(0, 1), token).ConfigureAwait(false);
                if (read == 0) throw new InvalidDataException("The body ended inside a chunk line.");
                if (one[0] == (byte)'\n') break;
                if (one[0] != (byte)'\r') line.Append((char)one[0]);
                if (line.Length > _MaxLineBytes) throw new InvalidDataException("A chunk line is too long.");
            }

            return line.ToString();
        }

        private static async Task CopyExactlyAsync(Stream raw, Stream into, int count, CancellationToken token)
        {
            byte[] buffer = new byte[Math.Min(count, 65536)];
            int left = count;
            while (left > 0)
            {
                int read = await raw.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, left)), token).ConfigureAwait(false);
                if (read == 0) throw new InvalidDataException("The body ended inside a chunk.");
                await into.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                left -= read;
            }
        }

        #endregion
    }
}
