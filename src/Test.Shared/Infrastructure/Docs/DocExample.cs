namespace Test.Shared.Infrastructure.Docs
{
    using System;

    /// <summary>
    /// One fenced block of a page, or one command written in its text.
    /// </summary>
    internal sealed class DocExample
    {
        /// <summary>
        /// Page, as a path from the root of the repository with forward slashes.
        /// </summary>
        internal string Page { get; set; } = String.Empty;

        /// <summary>
        /// Line the example starts on, counted from 1.
        /// </summary>
        internal int Line { get; set; } = 0;

        /// <summary>
        /// Language after the fence, or an empty text.
        /// </summary>
        internal string Language { get; set; } = String.Empty;

        /// <summary>
        /// Heading the example is under.
        /// </summary>
        internal string Heading { get; set; } = String.Empty;

        /// <summary>
        /// The example itself.
        /// </summary>
        internal string Text { get; set; } = String.Empty;

        /// <summary>
        /// Where it is, for a message.
        /// </summary>
        internal string Place
        {
            get { return Page + ":" + Line; }
        }
    }
}
