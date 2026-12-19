namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>
    /// One token of a C# source file (<see cref="TuiTextScanner"/>).
    /// </summary>
    public sealed class TuiTextToken
    {
        /// <summary>
        /// <c>w</c> for a word or number, <c>s</c> for a string, <c>c</c> for a character, <c>p</c> for punctuation.
        /// </summary>
        public char Kind { get; set; } = 'p';

        /// <summary>
        /// The word, the punctuation, or the string's text.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// Line number, from 1.
        /// </summary>
        public int Line { get; set; } = 0;

        /// <summary>
        /// The tokens of each value of an interpolated string, or null for a plain string.
        /// </summary>
        public List<List<TuiTextToken>>? Values { get; set; } = null;
    }
}
