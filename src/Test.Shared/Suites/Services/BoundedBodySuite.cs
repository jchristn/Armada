namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Core.Services.Inbound;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Services.BoundedBody (O-28): the body of an unauthenticated inbound call is read under its limit whether or not the
    /// sender declared its length. The routes of the Admiral run in E2E.Triggers (body_limit_without_length), those of the
    /// proxy in E2E.TeamsProxy (refused).
    /// </summary>
    public sealed class BoundedBodySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.BoundedBody";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Inbound bodies read under a limit (O-28)", new List<TestCaseDescriptor>
            {
                Case("chunked_within", "A chunked body within the limit is decoded whole, with extensions and trailers", TestTags.Positive, ChunkedWithinAsync),
                Case("chunked_over_stops", "A chunked body over the limit is refused after reading no more than the limit", TestTags.Negative, ChunkedOverAsync),
                Case("declared", "A declared length over the limit is refused before reading; within it the body is read once", TestTags.Negative, DeclaredAsync),
                Case("broken_framing", "Broken chunk framing reads as an empty body, not an endless read", TestTags.Negative, BrokenAsync)
            });
        }

        private static async Task ChunkedWithinAsync()
        {
            byte[] raw = Encoding.ASCII.GetBytes("5;name=x\r\nhello\r\n6\r\n world\r\n0\r\nX-Trailer: 1\r\n\r\n");
            BoundedBody body = await BoundedBodyReader.ReadAsync(0, true, new MemoryStream(raw), () => throw new InvalidOperationException("not for a chunked body"), 11).ConfigureAwait(false);
            AssertFalse(body.TooLarge);
            AssertEqual("hello world", Encoding.ASCII.GetString(body.Body));
        }

        private static async Task ChunkedOverAsync()
        {
            CountingChunks raw = new CountingChunks(64 * 1024, 1024);
            BoundedBody body = await BoundedBodyReader.ReadAsync(0, true, raw, () => throw new InvalidOperationException("not for a chunked body"), 256 * 1024).ConfigureAwait(false);
            AssertTrue(body.TooLarge);
            AssertEqual(0, body.Body.Length);
            AssertTrue(raw.Taken < 256 * 1024 + 64 * 1024, "read " + raw.Taken + " bytes of a 64 MiB body");

            byte[] oneHuge = Encoding.ASCII.GetBytes("7FFFFFFF\r\n");
            MemoryStream huge = new MemoryStream(oneHuge);
            AssertTrue((await BoundedBodyReader.ReadAsync(0, true, huge, () => null, 256 * 1024).ConfigureAwait(false)).TooLarge, "one chunk that says it is 2 GiB");
            AssertEqual((long)oneHuge.Length, huge.Position, "and none of it is read");
        }

        private static async Task DeclaredAsync()
        {
            int calls = 0;
            BoundedBody over = await BoundedBodyReader.ReadAsync(300 * 1024, false, Stream.Null, () => { calls++; return new byte[300 * 1024]; }, 256 * 1024).ConfigureAwait(false);
            AssertTrue(over.TooLarge);
            AssertEqual(0, calls, "a declared length over the limit is not read");
            BoundedBody within = await BoundedBodyReader.ReadAsync(3, false, Stream.Null, () => { calls++; return new byte[] { 1, 2, 3 }; }, 256 * 1024).ConfigureAwait(false);
            AssertFalse(within.TooLarge);
            AssertEqual(3, within.Body.Length);
            AssertEqual(1, calls);
        }

        private static async Task BrokenAsync()
        {
            foreach (string raw in new[] { "zz\r\nabc\r\n0\r\n\r\n", "3\r\nabcdef\r\n0\r\n\r\n", "3\r\nab", new string('1', 5000) + "\r\n" })
            {
                BoundedBody body = await BoundedBodyReader.ReadAsync(0, true, new MemoryStream(Encoding.ASCII.GetBytes(raw)), () => null, 256 * 1024).ConfigureAwait(false);
                AssertFalse(body.TooLarge, raw.Substring(0, Math.Min(raw.Length, 20)));
                AssertEqual(0, body.Body.Length, raw.Substring(0, Math.Min(raw.Length, 20)));
            }
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, _ => body(), tags: new List<string> { tag });
        }

        // A chunked body of many chunks, made as it is read, that counts the bytes read.
        private sealed class CountingChunks : Stream
        {
            private readonly byte[] _Chunk;
            private int _ChunksLeft;
            private int _Offset = 0;

            internal long Taken { get; private set; } = 0;

            internal CountingChunks(int chunks, int size)
            {
                _ChunksLeft = chunks;
                string text = size.ToString("X") + "\r\n" + new string('a', size) + "\r\n";
                _Chunk = Encoding.ASCII.GetBytes(text);
            }

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => Taken; set => throw new NotSupportedException(); }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (_ChunksLeft <= 0) return 0;
                int take = Math.Min(count, _Chunk.Length - _Offset);
                Array.Copy(_Chunk, _Offset, buffer, offset, take);
                _Offset += take;
                if (_Offset == _Chunk.Length)
                {
                    _Offset = 0;
                    _ChunksLeft--;
                }

                Taken += take;
                return take;
            }

            public override void Flush()
            {
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
