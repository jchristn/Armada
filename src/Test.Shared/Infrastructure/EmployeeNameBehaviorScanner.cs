namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds code that decides by a built-in employee's name instead of by its duty: a comparison, a switch arm or a pattern
    /// against one of the names, written as text, as a <c>LegacyPersonaDuties</c> or <c>BuiltInEmployeeNames</c> constant or through
    /// <c>DutyCatalog.BuiltInEmployeeName</c>, and a name turned into a duty outside the one resolver.
    /// </summary>
    public static class EmployeeNameBehaviorScanner
    {
        private const string _Name = @"(?:(?:Database\.)?LegacyPersonaDuties\.(?:Worker|Architect|ProductManager|UsabilityEngineer|TestEngineer|LegacyTestEngineer|Judge|Linter|Recorder)\b"
            + @"|""(?:Worker|Architect|Product Manager|Usability Engineer|Test Engineer|TestEngineer|Judge|Linter|Recorder)"""
            + @"|BuiltInEmployeeNames\.[A-Z]\w*"
            + @"|""(?:Ask Armada|CEO|VP Engineering|Engineering Manager|VP Product|Software Engineer|Principal Architect|QA Engineer|Code Quality Engineer|Code Reviewer|Release Engineer|DevOps Engineer|Security Engineer|UX Designer|Technical Writer|Researcher|Triager)"""
            + @"|DutyCatalog\.BuiltInEmployeeName\()";

        // A default for a missing name (x ?? Worker) is not a comparison with that name.
        private static readonly Regex _Comparison = new Regex(
            @"\b(?:Matches|Equals|Contains|StartsWith|EndsWith|Compare|IsMatch)\((?:[^()]|\([^()]*\))*?(?<!\?\?\s*)" + _Name
            + @"|(?:==|!=|\bis|\bis\s+not|\bor|\bcase)\s*" + _Name
            + "|" + _Name + @"\s*(?:==|!=|=>)"
            + "|" + _Name + @"\.(?:Equals|Contains|StartsWith)\(",
            RegexOptions.Compiled);

        private static readonly Regex _Resolution = new Regex(@"\bLegacyPersonaDuties\.(?:DutyFor|BuiltInDutyOf)\b", RegexOptions.Compiled);

        /// <summary>
        /// Lines that decide by an employee's name.
        /// </summary>
        /// <param name="code">The file's lines with comments removed.</param>
        /// <returns>Zero-based line indexes, in order. A statement over several lines is reported once, where it starts.</returns>
        /// <exception cref="ArgumentNullException">Thrown when code is null.</exception>
        public static List<int> FindComparisons(string[] code)
        {
            return Find(code, _Comparison);
        }

        /// <summary>
        /// Lines that turn a name into a duty without the resolver.
        /// </summary>
        /// <param name="code">The file's lines with comments removed.</param>
        /// <returns>Zero-based line indexes, in order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when code is null.</exception>
        public static List<int> FindResolutions(string[] code)
        {
            return Find(code, _Resolution);
        }

        private static List<int> Find(string[] code, Regex pattern)
        {
            if (code == null) throw new ArgumentNullException(nameof(code));
            List<int> lines = new List<int>();
            string text = String.Join("\n", code);
            foreach (Match match in pattern.Matches(text))
            {
                int line = text.AsSpan(0, match.Index).Count('\n');
                if (lines.Count == 0 || lines[lines.Count - 1] != line) lines.Add(line);
            }
            return lines;
        }
    }
}
