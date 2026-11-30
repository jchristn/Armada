namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Protocol;

    /// <summary>
    /// Keeps what a captain or host command printed so a failure can say why, not only its exit code. A harness error
    /// printed as JSON (a Mux <c>error</c> event or failed probe, a Codex <c>error</c> event) is the reason; otherwise the
    /// last few readable lines (stderr, or stdout that is not protocol JSON) are. Values are trimmed and bounded. Thread
    /// safe.
    /// </summary>
    public class CaptainFailureReason
    {
        #region Public-Members

        /// <summary>
        /// Most readable lines kept.
        /// </summary>
        public static readonly int MaximumLines = 5;

        /// <summary>
        /// Longest reason returned, in characters.
        /// </summary>
        public static readonly int MaximumChars = 1000;

        /// <summary>
        /// Why the process failed, or null when it printed nothing useful.
        /// </summary>
        public string? Reason
        {
            get
            {
                lock (_Lock)
                {
                    if (_StructuredError != null) return _StructuredError;
                    if (_Tail.Count == 0) return null;
                    return Bound(String.Join(" | ", _Tail));
                }
            }
        }

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly Queue<string> _Tail = new Queue<string>();
        private string? _StructuredError = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Observe one printed line (stdout or stderr).
        /// </summary>
        /// <param name="line">The line, or null.</param>
        public void Observe(string? line)
        {
            if (String.IsNullOrWhiteSpace(line)) return;
            string trimmed = line!.Trim();

            string? error = RuntimeErrorLine.Describe(trimmed);
            lock (_Lock)
            {
                if (error != null)
                {
                    // The first harness error is the cause; later ones are usually consequences.
                    if (_StructuredError == null) _StructuredError = Bound(error);
                    return;
                }

                // Other protocol JSON (events, usage) says nothing about why the process failed.
                if (trimmed.StartsWith("{", StringComparison.Ordinal) && trimmed.EndsWith("}", StringComparison.Ordinal)) return;

                _Tail.Enqueue(Bound(trimmed));
                while (_Tail.Count > MaximumLines) _Tail.Dequeue();
            }
        }

        /// <summary>
        /// Observe every line of a block of output.
        /// </summary>
        /// <param name="text">The output, or null.</param>
        public void ObserveText(string? text)
        {
            if (String.IsNullOrEmpty(text)) return;
            foreach (string line in text!.Split('\n')) Observe(line);
        }

        /// <summary>
        /// The reason a host command failed, from its standard error and standard output, or null.
        /// </summary>
        /// <param name="standardError">Standard error, or null.</param>
        /// <param name="standardOutput">Standard output, or null.</param>
        /// <returns>The reason, or null.</returns>
        public static string? Of(string? standardError, string? standardOutput)
        {
            CaptainFailureReason fromError = new CaptainFailureReason();
            fromError.ObserveText(standardError);
            CaptainFailureReason fromOutput = new CaptainFailureReason();
            fromOutput.ObserveText(standardOutput);

            // A harness error on either stream wins, then stderr text, then stdout text. Both collectors are local here.
            if (fromError._StructuredError == null && fromOutput._StructuredError != null) return fromOutput._StructuredError;
            return fromError.Reason ?? fromOutput.Reason;
        }

        /// <summary>
        /// A failure message with its reason appended ("message: reason."), or the message alone when there is no reason.
        /// </summary>
        /// <param name="message">The failure message.</param>
        /// <param name="reason">The reason, or null.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">message is null.</exception>
        public static string Append(string message, string? reason)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            if (String.IsNullOrWhiteSpace(reason)) return message;
            string text = reason!.Trim();
            return message.TrimEnd().TrimEnd('.') + ": " + text + (text.EndsWith(".", StringComparison.Ordinal) ? "" : ".");
        }

        #endregion

        #region Private-Methods

        private static string Bound(string text)
        {
            return text.Length <= MaximumChars ? text : text.Substring(0, MaximumChars) + "...";
        }

        #endregion
    }
}
