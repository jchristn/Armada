namespace Armada.Runtimes
{
    using System;
    using System.Text;
    using Armada.Core.Protocol;

    /// <summary>
    /// Final-message capture and exit-code resolution for <c>agy --print --output-format stream-json</c>. The reply is the
    /// terminal <c>result</c> event's <c>response</c>; when no result arrived, the <c>text_delta</c> fragments of the last
    /// <c>agent_response</c> step are joined instead. A run whose result has status ERROR failed: no final message is
    /// written and exit 0 is reported as <see cref="FailedRunExitCode"/>.
    /// </summary>
    public sealed class AntigravityFinalMessage
    {
        #region Public-Members

        /// <summary>
        /// Exit code reported for a run <c>agy</c> ended with exit 0 that its result event shows failed.
        /// </summary>
        public const int FailedRunExitCode = 1;

        /// <summary>
        /// Most characters kept; a longer reply keeps its end, where the result and markers are.
        /// </summary>
        public const int MaxCharacters = 524288;

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly StringBuilder _Step = new StringBuilder();
        private string? _Path = null;
        private int? _StepIndex = null;
        private string? _Response = null;
        private bool _Failed = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start a launch: remember its final-message file and drop any earlier state.
        /// </summary>
        /// <param name="finalMessageFilePath">The launch's final-message file, or null.</param>
        public void Begin(string? finalMessageFilePath)
        {
            lock (_Lock)
            {
                _Path = String.IsNullOrEmpty(finalMessageFilePath) ? null : finalMessageFilePath;
                _Step.Clear();
                _StepIndex = null;
                _Response = null;
                _Failed = false;
            }
        }

        /// <summary>
        /// Observe one stdout line. Lines that are not Antigravity events are ignored.
        /// </summary>
        /// <param name="line">The line.</param>
        public void Observe(string? line)
        {
            if (!AntigravityStreamEvent.TryParse(line, out AntigravityStreamEvent? evt) || evt == null) return;
            lock (_Lock)
            {
                AntigravityResult? result = evt.TerminalResult;
                if (result != null)
                {
                    if (result.IsError) _Failed = true;
                    else if (result.IsSuccess)
                    {
                        _Failed = false;
                        _Response = result.Response;
                    }
                    return;
                }

                string? delta = evt.ReplyTextDelta;
                if (delta == null) return;
                int? index = evt.StepUpdate?.StepIndex;
                if (_StepIndex != index)
                {
                    _Step.Clear();
                    _StepIndex = index;
                }
                _Step.Append(delta);
                if (_Step.Length > MaxCharacters) _Step.Remove(0, _Step.Length - MaxCharacters);
            }
        }

        /// <summary>
        /// The reply so far, trimmed (empty when none): the result's response when it arrived, else the last reply step.
        /// </summary>
        /// <returns>The reply text.</returns>
        public string Text()
        {
            lock (_Lock) return CurrentText();
        }

        /// <summary>
        /// Resolve the launch's exit code and, on success, write the final message when the file is missing or empty. A
        /// nonzero or unknown exit code is returned unchanged. Exit 0 becomes <see cref="FailedRunExitCode"/> when the
        /// result event reported an error.
        /// </summary>
        /// <param name="exitCode">The process exit code, or null when unknown.</param>
        /// <returns>The resolved exit code.</returns>
        public int? Complete(int? exitCode)
        {
            if (exitCode != 0) return exitCode;
            string? path;
            string text;
            bool failed;
            lock (_Lock)
            {
                path = _Path;
                text = CurrentText();
                failed = _Failed;
            }

            if (failed) return FailedRunExitCode;
            MuxRuntime.WriteFinalMessageIfMissing(path, text);
            return exitCode;
        }

        #endregion

        #region Private-Methods

        private string CurrentText()
        {
            string response = _Response ?? _Step.ToString();
            if (response.Length > MaxCharacters) response = response.Substring(response.Length - MaxCharacters);
            return response.Trim();
        }

        #endregion
    }
}
