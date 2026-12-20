namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Posts a long body with chunked transfer encoding and no declared length, and says how much of it the server took
    /// before it answered or closed the connection (O-28). A server that reads under its limit stops near the limit.
    /// </summary>
    public sealed class ChunkedFlood : Stream
    {
        #region Public-Members

        /// <summary>
        /// Bytes handed to the connection so far.
        /// </summary>
        public long Supplied => Interlocked.Read(ref _Supplied);

        /// <summary>
        /// The status the server answered, or 0 when it closed the connection first.
        /// </summary>
        public int Status { get; private set; } = 0;

        /// <inheritdoc />
        public override bool CanRead => true;

        /// <inheritdoc />
        public override bool CanSeek => false;

        /// <inheritdoc />
        public override bool CanWrite => false;

        /// <inheritdoc />
        public override long Length => throw new NotSupportedException();

        /// <inheritdoc />
        public override long Position { get => Supplied; set => throw new NotSupportedException(); }

        #endregion

        #region Private-Members

        private long _Left;
        private long _Supplied = 0;

        #endregion

        #region Constructors-and-Factories

        private ChunkedFlood(long total)
        {
            _Left = total;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Post a body of the given size, chunked, to an address.
        /// </summary>
        /// <param name="url">Address.</param>
        /// <param name="total">Bytes of the whole body.</param>
        /// <param name="authorization">Authorization header, or null.</param>
        /// <returns>The flood, with what it supplied and the answer.</returns>
        public static async Task<ChunkedFlood> PostAsync(string url, long total, string? authorization = null)
        {
            ChunkedFlood flood = new ChunkedFlood(total);
            using HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StreamContent(flood, 16384) };
            request.Headers.TransferEncodingChunked = true;
            if (authorization != null) request.Headers.TryAddWithoutValidation("Authorization", authorization);
            try
            {
                using HttpResponseMessage answer = await client.SendAsync(request).ConfigureAwait(false);
                flood.Status = (int)answer.StatusCode;
            }
            catch (HttpRequestException)
            {
                // The server answered and closed the connection while the body was still being sent.
            }

            return flood;
        }

        /// <inheritdoc />
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_Left <= 0) return 0;
            int take = (int)Math.Min(count, _Left);
            Array.Fill(buffer, (byte)'{', offset, take);
            _Left -= take;
            Interlocked.Add(ref _Supplied, take);
            return take;
        }

        /// <inheritdoc />
        public override void Flush()
        {
        }

        /// <inheritdoc />
        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        #endregion
    }
}
