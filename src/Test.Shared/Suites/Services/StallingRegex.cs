namespace Test.Shared.Suites.Services
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// A pattern of plain text whose first tries run out of time after their first match, as they do when a busy machine does
    /// not run the process, without a wait and without a dependence on the speed of the machine.
    /// </summary>
    internal sealed class StallingRegex : Regex
    {
        private readonly string _Word;
        private readonly int _Stalls;

        /// <summary>
        /// How many times the text was read from its start.
        /// </summary>
        internal int Tries { get; private set; } = 0;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="word">Text to match.</param>
        /// <param name="stalls">How many tries run out of time.</param>
        internal StallingRegex(string word, int stalls)
        {
            _Word = word;
            _Stalls = stalls;
            pattern = word;
            roptions = RegexOptions.None;
            internalMatchTimeout = TimeSpan.FromMilliseconds(250);
            capsize = 1;
            factory = new Factory(this);
        }

        private sealed class Factory : RegexRunnerFactory
        {
            private readonly StallingRegex _Owner;

            internal Factory(StallingRegex owner)
            {
                _Owner = owner;
            }

            protected override RegexRunner CreateInstance() => new Runner(_Owner);
        }

        private sealed class Runner : RegexRunner
        {
            private readonly StallingRegex _Owner;

            internal Runner(StallingRegex owner)
            {
                _Owner = owner;
            }

            protected override void Scan(ReadOnlySpan<char> text)
            {
                if (runtextpos == 0) _Owner.Tries++;
                else if (_Owner.Tries <= _Owner._Stalls) throw new RegexMatchTimeoutException(text.ToString(), _Owner._Word, _Owner.MatchTimeout);
                int at = text.Slice(runtextpos).IndexOf(_Owner._Word, StringComparison.Ordinal);
                if (at < 0)
                {
                    runtextpos = text.Length;
                    return;
                }

                int start = runtextpos + at;
                runtextpos = start + _Owner._Word.Length;
                Capture(0, start, runtextpos);
            }

            protected override bool FindFirstChar() => throw new NotSupportedException();

            protected override void Go() => throw new NotSupportedException();

            protected override void InitTrackCount() => runtrackcount = 1;
        }
    }
}
