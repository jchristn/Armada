namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The answers to findings in a stage output (AG-7.2): the dispositions and verifications of a submitted result or verdict,
    /// and, for a captain that cannot call a submit tool, one marker line for each finding:
    /// <c>[ARMADA:FINDING] fnd_... FIXED</c>. A submission wins over a marker about the same finding.
    /// </summary>
    public sealed class FindingAnswers
    {
        #region Public-Members

        /// <summary>
        /// Start of a marker line.
        /// </summary>
        public const string Marker = "[ARMADA:FINDING]";

        /// <summary>
        /// Answers of the addressee, one for each finding.
        /// </summary>
        public List<StageDisposition> Dispositions { get; } = new List<StageDisposition>();

        /// <summary>
        /// What the author says about answers, one for each finding.
        /// </summary>
        public List<StageVerification> Verifications { get; } = new List<StageVerification>();

        #endregion

        #region Private-Members

        private const string _Verified = nameof(FindingVerificationEnum.Verified);
        private const string _Reopened = nameof(FindingVerificationEnum.Reopened);

        private static readonly Regex _Line = new Regex(
            @"^\s*[`*]*\[ARMADA:FINDING\]\s+(?<id>fnd_[A-Za-z0-9_]+)\s*[:,]?\s+(?<word>[A-Za-z]+)\b[`*]*\s*(?:[:,-]\s*)?(?<rest>.*?)[`*]*\s*$",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex _Commit = new Regex(@"\b(?<sha>[0-9a-f]{7,40})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex _FindingId = new Regex(@"\bfnd_[A-Za-z0-9_]+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the answers from a stage output.
        /// </summary>
        /// <param name="output">Stage output, or null.</param>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>The answers, empty when there are none.</returns>
        public static FindingAnswers Read(string? output, DutyEnum duty)
        {
            StageSubmissionEnvelope? submission = StageSubmissionTools.KindFor(duty) == null ? null : StageSubmissionText.Read(output, duty);
            FindingAnswers answers = submission == null ? new FindingAnswers() : Of(submission);
            string? own = StageSubmissionText.WithoutBlocks(output);
            if (String.IsNullOrEmpty(own)) return answers;
            foreach (string line in own.Replace("\r\n", "\n").Split('\n'))
            {
                Match match = _Line.Match(line);
                if (!match.Success) continue;
                string id = match.Groups["id"].Value;
                string word = match.Groups["word"].Value;
                string rest = match.Groups["rest"].Value.Trim();
                if (Is(word, _Verified) || Is(word, _Reopened))
                {
                    if (answers.Verifications.Any(v => v.FindingId == id)) continue;
                    answers.Verifications.Add(new StageVerification { FindingId = id, Result = Is(word, _Verified) ? _Verified : _Reopened, Evidence = rest });
                    continue;
                }

                if (!Enum.TryParse(word, true, out FindingDispositionEnum disposition) || answers.Dispositions.Any(d => d.FindingId == id)) continue;
                Match commit = _Commit.Match(rest);
                Match other = _FindingId.Match(rest);
                answers.Dispositions.Add(new StageDisposition
                {
                    FindingId = id,
                    Disposition = disposition.ToString(),
                    Reason = rest.Length == 0 ? null : rest,
                    Commit = disposition == FindingDispositionEnum.Fixed && commit.Success ? commit.Groups["sha"].Value.ToLowerInvariant() : null,
                    DuplicateOf = disposition == FindingDispositionEnum.Duplicate && other.Success ? other.Value : null
                });
            }

            return answers;
        }

        /// <summary>
        /// The answers in a submission.
        /// </summary>
        /// <param name="submission">Submission.</param>
        /// <returns>The answers.</returns>
        /// <exception cref="ArgumentNullException">submission is null.</exception>
        public static FindingAnswers Of(StageSubmissionEnvelope submission)
        {
            ArgumentNullException.ThrowIfNull(submission);
            FindingAnswers answers = new FindingAnswers();
            if (submission.Result != null)
            {
                answers.Dispositions.AddRange((submission.Result.Dispositions).Where(d => d != null));
                answers.Verifications.AddRange((submission.Result.Verifications ?? new List<StageVerification>()).Where(v => v != null));
            }

            if (submission.Verdict != null) answers.Verifications.AddRange((submission.Verdict.Verifications ?? new List<StageVerification>()).Where(v => v != null));
            return answers;
        }

        #endregion

        #region Private-Methods

        private static bool Is(string word, string name)
        {
            return String.Equals(word, name, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
