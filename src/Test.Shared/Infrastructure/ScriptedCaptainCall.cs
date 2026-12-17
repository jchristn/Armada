namespace Test.Shared.Infrastructure
{
    using System;

    /// <summary>
    /// One MCP tool call a scripted captain made, with what the Admiral answered.
    /// </summary>
    public sealed class ScriptedCaptainCall
    {
        #region Public-Members

        /// <summary>
        /// Tool name.
        /// </summary>
        public string Tool { get; }

        /// <summary>
        /// Arguments sent, as JSON.
        /// </summary>
        public string ArgumentsJson { get; }

        /// <summary>
        /// Text of the answer, or the message of a protocol error.
        /// </summary>
        public string Text { get; }

        /// <summary>
        /// Whether the tool refused or failed (<c>isError</c>), or the call itself did.
        /// </summary>
        public bool IsError { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tool">Tool name.</param>
        /// <param name="argumentsJson">Arguments as JSON.</param>
        /// <param name="text">Answer text.</param>
        /// <param name="isError">Whether the call was refused or failed.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="tool"/> is null or empty.</exception>
        public ScriptedCaptainCall(string tool, string argumentsJson, string text, bool isError)
        {
            if (String.IsNullOrEmpty(tool)) throw new ArgumentNullException(nameof(tool));
            Tool = tool;
            ArgumentsJson = argumentsJson ?? "{}";
            Text = text ?? "";
            IsError = isError;
        }

        #endregion
    }
}
