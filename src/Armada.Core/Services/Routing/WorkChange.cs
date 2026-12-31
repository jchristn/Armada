namespace Armada.Core.Services.Routing
{
    using System;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether one clause of a brief asks for a change of application code. A change of the very thing the work is about, such as a
    /// test in a mission that adds tests, is none. What the clause changes decides, not what else it mentions.
    /// </summary>
    internal static class WorkChange
    {
        #region Private-Members

        private const string _Source = @"\bsrc/|\b[\w-]+\.(cs|csproj|ts|tsx|js|jsx|py|go|java|rb|rs|sh|bat|ps1|sql|css)\b";
        private const string _Hard = @"\b(code|bugs?|crash\w*|behaviou?r|logic|class|classes|methods?|functions?|endpoints?|handlers?|parser|component|screens?|pages?|buttons?|database|schema)\b|" + _Source;
        private const string _Soft = @"\b(api|features?|services?|validation|migrations?|tests?|flags?|options?|commands?|routes?|cli|modules?|librar(y|ies)|server|middleware|controllers?|quer(y|ies))\b";
        private const string _Determiner = "(the |a |an |our |its |all |every |this |that )*";
        private const string _DocumentPart = @"\b(sections?|examples?|paragraphs?|chapters?|wording|links?|tables?|headings?|typos?|spelling|grammar|screenshots?)\b";

        // These ask for software whatever they name: "Let the operator type notes".
        private static readonly Regex _Feature = WorkRule.Pattern("^(let|allow|enable|disable|support|introduce|integrate|expose|implement|refactor|develop|code) ");
        private static readonly Regex _Fix = WorkRule.Pattern("^(fix|correct|repair|resolve|clean up|clear|address) ");
        private static readonly Regex _Change = WorkRule.Pattern("^(fix|add|create|change|update|remove|delete|rewrite|rename|replace|extend|modify|edit|write|move|migrate|correct|repair|resolve|make|handle|prevent|stop|return|reject|accept|switch|convert|port|improve|optimize|reduce|wire|set|build|split|merge|bump|upgrade|patch) ");
        private static readonly Regex _Reads = WorkRule.Pattern("^(read|load|take|get) ");
        private static readonly Regex _Named = WorkRule.Pattern(_Hard + "|" + _Soft);
        private static readonly Regex _HardNamed = WorkRule.Pattern(_Hard);
        private static readonly Regex _SourceNamed = WorkRule.Pattern(_Source);
        private static readonly Regex _ProductNamed = WorkRule.Pattern(@"\b(screens?|pages?|buttons?|database|component|schema)\b|" + WorkClassifier.Surface);
        private static readonly Regex _ObjectEnd = WorkRule.Pattern(@"[,;:(]|\s(to|into|in|for|of|from|with|that|so|by|on|at|which|when|and|or|using|under|against|as|because|until|where|described|mentioned)\s");
        private static readonly Regex _Tests = WorkRule.Pattern(@"\b(tests?|suites?|coverage|fixtures?|assertions?)\b");
        private static readonly Regex _TestCases = WorkRule.Pattern(@"^(add|write|create|extend) .*\bcases?\b");
        private static readonly Regex _Documents = WorkRule.Pattern(@"\b" + WorkClassifier.Docs + @"\b|" + _DocumentPart);
        private static readonly Regex _Lint = WorkRule.Pattern(@"\b" + WorkClassifier.Lint + @"\b|\b(warnings?|violations?|style)\b");
        private static readonly Regex _Files = WorkRule.Pattern(@"\b" + WorkClassifier.Files + @"\b");
        private static readonly Regex _IntoTests = WorkRule.Pattern(@"^\s(to|into) " + _Determiner + @"([\w./-]+ )?(tests?|suites?|fixtures?)\b");
        private static readonly Regex _IntoDocuments = WorkRule.Pattern(@"^\s(to|into) " + _Determiner + @"([\w./-]+ )?" + WorkClassifier.Docs + @"\b");
        private static readonly Regex _InDocuments = WorkRule.Pattern(@"^\s(in|of) " + _Determiner + @"([\w./-]+ )?" + WorkClassifier.Docs + @"\b");
        private static readonly Regex _InFiles = WorkRule.Pattern(@"^\s(to|into|in|of) " + _Determiner + @"([\w./-]+ )?" + WorkClassifier.Files + @"\b");

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Whether the clause changes code.
        /// </summary>
        /// <param name="clause">One clause that starts with its verb.</param>
        /// <param name="target">Duty of the work, or null for work on operations files.</param>
        /// <returns>True when it does.</returns>
        internal static bool IsCode(string clause, DutyEnum? target)
        {
            if (_Feature.IsMatch(clause)) return true;
            bool fixes = _Fix.IsMatch(clause);
            if (!fixes && !((_Change.IsMatch(clause) || (target == null && _Reads.IsMatch(clause))) && _Named.IsMatch(clause))) return false;

            int verb = clause.IndexOf(' ') + 1;
            Match end = _ObjectEnd.Match(clause, verb);
            string changed = end.Success ? clause.Substring(verb, end.Index - verb) : clause.Substring(verb);
            string rest = end.Success ? clause.Substring(end.Index) : String.Empty;
            switch (target)
            {
                case DutyEnum.Test:
                    return !(_Tests.IsMatch(changed) || (!fixes && (_TestCases.IsMatch(clause.Substring(0, verb) + changed) || (_IntoTests.IsMatch(rest) && !_SourceNamed.IsMatch(changed)))));
                case DutyEnum.Lint:
                    return !(_Lint.IsMatch(changed) && (fixes || clause.StartsWith("remove ", StringComparison.OrdinalIgnoreCase)));
                case DutyEnum.Document:
                    if (_SourceNamed.IsMatch(clause) || _ProductNamed.IsMatch(clause)) return true;
                    return !(_Documents.IsMatch(changed) || _IntoDocuments.IsMatch(rest) || (_InDocuments.IsMatch(rest) && !_HardNamed.IsMatch(changed)));
                case null:
                    if (_SourceNamed.IsMatch(clause)) return true;
                    return !(_Files.IsMatch(changed) || (_InFiles.IsMatch(rest) && !_HardNamed.IsMatch(changed)));
                default:
                    return true;
            }
        }

        #endregion
    }
}
