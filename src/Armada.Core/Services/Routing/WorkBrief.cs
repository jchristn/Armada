namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The part of a mission brief that says what the work is: the sentences outside code blocks and outside the sections on
    /// verification, limits and what not to do.
    /// </summary>
    internal sealed class WorkBrief
    {
        #region Internal-Members

        /// <summary>The most characters of a brief that are read.</summary>
        internal const int MaxLength = 20000;

        /// <summary>The sentences, in order, without bullets and leading words such as "then".</summary>
        internal IReadOnlyList<string> Sentences => _Sentences;

        #endregion

        #region Private-Members

        private const string _Ignored = @"(verif\w*|validat\w*|check|checks|required checks|test plan|tests?|testing|how to test|how to verify|limits?|limitations|constraints?|rules|do not\b.*|don't\b.*|never\b.*|out of scope|not in scope|non-goals?|acceptance\b.*|definition of done|done when|success criteria|expected result|expected output|files expected\b.*|notes?|background|context|evidence|references?|report|reporting|handoff|output)";
        private static readonly Regex _Heading = WorkRule.Pattern(@"^(#{1,6} .+|\*\*[^*]+\*\*:?|[A-Z][A-Z0-9 ,/&'()-]{2,60}:?|[A-Za-z][A-Za-z '-]{1,40}:)$");
        private static readonly Regex _Capitals = new Regex(@"^[A-Z][A-Z0-9 ,/&'()-]{2,60}:?$", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        private static readonly Regex _IgnoredHeading = WorkRule.Pattern("^" + _Ignored + "$");
        private static readonly Regex _IgnoredLine = WorkRule.Pattern("^" + _Ignored + ":");
        private static readonly Regex _Label = WorkRule.Pattern(@"^(goal|objective|task|summary|what|work|scope|behavior|steps?( \d+)?|title):\s*");
        private static readonly Regex _Bullet = WorkRule.Pattern(@"^([-*+]\s+|\d+[.)]\s+|\[[ x]\]\s+)+");
        private static readonly Regex _SentenceEnd = WorkRule.Pattern(@"[.!?;]\s+");
        private static readonly Regex _Lead = WorkRule.Pattern(@"^((and|then|next|finally|first|second|third|afterwards|after that|when done|also|please|now|just|you must|we need to|i need you to|your task is to|step \d+)[,:]?\s+)+");
        private static readonly Regex _Negated = WorkRule.Pattern(@"^(do not|don't|never|no|avoid|without|nothing|\w+ (no|nothing|neither))\b");

        // "When no flag is given, print the help" asks for something, though a word before "no" often forbids.
        private static readonly Regex _Condition = WorkRule.Pattern("^(when|if|while|once|unless|with) ");
        private readonly List<string> _Sentences = new List<string>();

        #endregion

        #region Constructors-and-Factories

        internal WorkBrief(string? text)
        {
            string value = text ?? String.Empty;
            // Armada's own words around outside text, as in the digest of a trigger, say nothing about the work.
            value = value.Replace(UntrustedContent.EmployeeGuidance, String.Empty).Replace(ChatWakePrompt.Guidance, String.Empty);
            if (value.Length > MaxLength) value = value.Substring(0, MaxLength);
            bool code = false;
            bool ignored = false;
            bool ignoredParagraph = false;
            string paragraph = String.Empty;
            foreach (string raw in value.Replace("\r", String.Empty).Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("```", StringComparison.Ordinal) || line.StartsWith("~~~", StringComparison.Ordinal))
                {
                    code = !code;
                    continue;
                }

                if (code || line.StartsWith('>')) continue;
                bool heading = IsHeading(line);
                bool item = _Bullet.IsMatch(line);
                if (line.Length == 0 || heading || item)
                {
                    Add(paragraph);
                    paragraph = String.Empty;
                }

                if (heading)
                {
                    ignored = _IgnoredHeading.IsMatch(line.Trim('#', '*', ':', ' '));
                    continue;
                }

                if (line.Length == 0)
                {
                    ignoredParagraph = false;
                    continue;
                }

                // "Verify: run the suite" is a section of one paragraph.
                if (_IgnoredLine.IsMatch(_Bullet.Replace(line, String.Empty).Trim('*')))
                {
                    if (!item) ignoredParagraph = true;
                    continue;
                }

                if (_Label.IsMatch(line)) ignored = false;
                if (!ignored && !ignoredParagraph) paragraph = paragraph.Length == 0 ? line : paragraph + " " + line;
            }

            Add(paragraph);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// A sentence without quotes, bullets and leading words.
        /// </summary>
        internal static string Clean(string sentence)
        {
            string value = sentence.Replace("`", String.Empty).Replace("\"", String.Empty).Trim();
            value = _Bullet.Replace(value, String.Empty);
            value = _Label.Replace(value, String.Empty);
            value = _Lead.Replace(value, String.Empty);
            return value.Trim().TrimEnd('.', '!', ';', ':', ',');
        }

        #endregion

        #region Private-Methods

        private static bool IsHeading(string line)
        {
            if (!_Heading.IsMatch(line)) return false;
            return line[0] == '#' || line[0] == '*' || line.EndsWith(':') || _Capitals.IsMatch(line);
        }

        private void Add(string paragraph)
        {
            if (paragraph.Length == 0) return;
            foreach (string part in _SentenceEnd.Split(paragraph))
            {
                string sentence = Clean(part);
                if (sentence.Length > 0 && (!_Negated.IsMatch(sentence) || _Condition.IsMatch(sentence))) _Sentences.Add(sentence);
            }
        }

        #endregion
    }
}
