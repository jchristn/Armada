namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>
    /// One string literal of a C# source file and where it is used (<see cref="TuiTextScanner"/>).
    /// </summary>
    public sealed class TuiTextLiteral
    {
        /// <summary>
        /// File, relative to the scanned folder, with forward slashes.
        /// </summary>
        public string File { get; set; } = "";

        /// <summary>
        /// Line number, from 1.
        /// </summary>
        public int Line { get; set; } = 0;

        /// <summary>
        /// The text. A value inside an interpolated string reads <c>{}</c>.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// True for an interpolated string.
        /// </summary>
        public bool Interpolated { get; set; } = false;

        /// <summary>
        /// The calls and constructors the literal is an argument of, innermost first, up to the statement or lambda body.
        /// A constructor reads <c>new Name</c>, an index <c>[]</c>.
        /// </summary>
        public List<string> Calls { get; } = new List<string>();

        /// <summary>
        /// Position among the arguments of the innermost call, from 0.
        /// </summary>
        public int Argument { get; set; } = 0;

        /// <summary>
        /// The property, field or variable the literal is assigned to, or an empty string.
        /// </summary>
        public string Target { get; set; } = "";

        /// <summary>
        /// The member that holds the literal.
        /// </summary>
        public string Member { get; set; } = "";

        /// <summary>
        /// True when the code only compares with the literal (a case label, an equality, a pattern).
        /// </summary>
        public bool Compared { get; set; } = false;

        /// <summary>
        /// True when the literal is added to other text with <c>+</c>.
        /// </summary>
        public bool Joined { get; set; } = false;

        /// <summary>
        /// File and line.
        /// </summary>
        public string Location
        {
            get { return File + ":" + Line; }
        }
    }
}
