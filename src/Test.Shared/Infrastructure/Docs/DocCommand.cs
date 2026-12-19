namespace Test.Shared.Infrastructure.Docs
{
    using System.Collections.Generic;

    /// <summary>
    /// One command of a shell example.
    /// </summary>
    internal sealed class DocCommand
    {
        /// <summary>
        /// The example the command is in.
        /// </summary>
        internal DocExample Example { get; set; } = new DocExample();

        /// <summary>
        /// The command and its arguments, without quotes.
        /// </summary>
        internal List<string> Words { get; set; } = new List<string>();

        /// <summary>
        /// The command in one line, for a message.
        /// </summary>
        internal string Text
        {
            get { return string.Join(" ", Words); }
        }
    }
}
