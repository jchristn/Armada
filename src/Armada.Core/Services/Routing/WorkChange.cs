namespace Armada.Core.Services.Routing
{
    using System;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether a brief asks for software: a clause that changes something else than the subject of the duty, such as the scheduler in
    /// a mission that adds tests, or a sentence that says how the software behaves. The list is of what belongs to the duty, not of
    /// what is software, so words that no rule knows keep the work with Build.
    /// </summary>
    internal static class WorkChange
    {
        #region Private-Members

        private const string _Source = @"\bsrc/|\b[\w-]+\.(cs|csproj|ts|tsx|js|jsx|py|go|java|rb|rs|sh|bat|ps1|sql|css)\b";
        private const string _Hard = @"\b(code|bugs?|crash\w*|behaviou?r|logic|class|classes|methods?|functions?|endpoints?|handlers?|parser|component|screens?|pages?|buttons?|database|schema)\b|" + _Source;
        private const string _Soft = @"\b(api|features?|services?|validation|migrations?|tests?|flags?|options?|commands?|routes?|cli|modules?|librar(y|ies)|server|middleware|controllers?|quer(y|ies))\b";
        private const string _Determiner = "(the |a |an |our |its |all |every |this |that )*";
        private const string _DocumentPart = @"\b(sections?|examples?|paragraphs?|chapters?|wording|links?|tables?|headings?|typos?|spelling|grammar|screenshots?|entry|entries|intro|introduction)\b";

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
        private static readonly Regex _FileParts = WorkRule.Pattern(@"\b(images?|layers?|entrypoint|runners?|jobs?|actions?|workflows?|manifests?|replicas?|(memory|cpu) (limits?|requests?)|(node|sdk|runtime) version|digests?)\b");
        private static readonly Regex _FilePronoun = WorkRule.Pattern("^(pin|bump|set|update|move|upgrade) (it|them)( |$)");
        private static readonly Regex _Operations = WorkRule.Pattern(@"\b(images?|tags?|digests?|containers?|registry|platforms?|arm64|amd64|hosts?|compose|scripts?|output|logs?|results?|versions?|credentials?|account|branch|commit|backups?|volumes?|variables?|replicas?|namespace|certificates?|disk)\b|^(it|them|this|that|these|those)$|^[\w-]+$");
        private static readonly Regex _OperationSubject = WorkRule.Pattern(@"\b(images?|tags?|digests?|containers?|registry|platforms?|hosts?|backups?|run)\b");
        private static readonly Regex _Rewrites = WorkRule.Pattern("^(make|add|implement|sort|filter|validate|parse|render|cache|hide|detect|harden|simplify|optimize|redesign|rework|convert|port|handle|prevent) ");
        private static readonly Regex _Results = WorkRule.Pattern(@"\b(reports?|summary|comparisons?|recommendations?|findings?|requirements?|spec|specification|stor(y|ies)|criteria|prd|brief|notes?|documents?|proposal|labels?|priorit(y|ies)|severity|duplicates?|tickets?|issues?|reviews?|audit|scope|questions?|answers?|options?|a (short |ranked |full )?list)\b");
        private static readonly Regex _Views = WorkRule.Pattern(@"\b(views?|filters?|lists? view|tabs?|forms?)\b");

        // A tool, a script that is used, a variable of the environment and a place to work in are steps of operations. A checkout has
        // to end the object: "Create a checkout flow" is software, and so is a script that is told to use another tool.
        private static readonly Regex _Variable = new Regex(@"\b[A-Z_][A-Z0-9_]*=\S*", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
        private static readonly Regex _UsesTool = WorkRule.Pattern(@"^use .*(\b(docker|buildx|builders?|helm|kubectl|checkout|worktree)\b|\.(sh|bat|cmd|ps1)\b)");
        private static readonly Regex _Workplace = WorkRule.Pattern(@"\b(docker|buildx|builders?|helm|kubectl|checkouts?|worktrees?)( (first|again|now|beforehand))?$");
        private static readonly Regex _InSource = WorkRule.Pattern(@"\b(in|into|inside|within) (the )?(\S+ )?\S*(" + _Source + ")");

        // The answer of a review, of research, of a triage or of requirements is taken into the software. A label is not.
        private static readonly Regex _TakesIn = WorkRule.Pattern(@"(^|,\s*|\b(and|then) )(apply|implement|adopt|integrate|hook|wire) \S");
        private static readonly Regex _AppliesResult = WorkRule.Pattern(@"^apply ([\w-]+ ){0,3}(labels?|priorit(y|ies)|severity|severities|criteria|checklist|scale|rubric)( (to|for|from|of|in) [^,]*)?$");

        // Never the duty's own act, except for an example in a document.
        private static readonly Regex _Shows = WorkRule.Pattern("^(show|hide|display|return|render|send) ");
        private static readonly Regex _ShowsExample = WorkRule.Pattern(@"^show (an |one |the )?(examples?|how)\b");
        private static readonly Regex _Covers = WorkRule.Pattern("^cover ");
        private static readonly Regex _Keeps = WorkRule.Pattern(@"^keep (it|them|this|that)\b|^keep .* as (it is|they are|is)$");
        private static readonly Regex _LooksUp = WorkRule.Pattern("^read ");
        private static readonly Regex _From = WorkRule.Pattern(@"\bfrom\b");
        private static readonly Regex _Style = WorkRule.Pattern(@"\b(sentences|english|words|tone|style|terms|steps|conventions?)\b");

        // How the software behaves.
        private static readonly Regex _States = WorkRule.Pattern(@"\b(should|must|will|shall|can|cannot|can't|may)\b");
        private static readonly Regex _Now = WorkRule.Pattern(@"\b(today|currently|at the moment|right now|no longer)\b");
        private static readonly Regex _Always = WorkRule.Pattern(@"\b((once|twice) (a|an|per)|every|each|per) (second|minute|hour|day|night|week|month|commit|push|landing|time)\b|\bwhile (typing|editing|\w+ing)\b|\bas (you|they|the user) types?\b|\bon (save|startup|click|hover|login)\b|\bautomatically\b");
        private static readonly Regex _Actor = WorkRule.Pattern(@"^((the|a|an|each|every|all|our|any) )?([\w-]+ ){0,2}(operators?|users?|tenants?|customers?|admins?|captains?|employees?|missions?|voyages?|vessels?|fleets?|docks?|pipelines?|stages?|judge|router|scheduler|dispatcher|dashboard|editor|page|screen|button|dialog|app|cli|tui|parser|handler|endpoint|api|system|software|feature) (\w+)( |$)");
        private static readonly Regex _ServerActor = WorkRule.Pattern(@"^((the|our) )?(server|admiral|service|harbor) (\w+)( |$)");
        private static readonly Regex _ProductActor = WorkRule.Pattern(@"^(((the|our|a|an|each|every|any) )?(server|admiral|service|harbor|installer|proxy|publisher)|(each|every|any) (merge|commit|push|landing|release|pull request|change)( (to|into|on|of|from|in) (the )?[\w./-]+)?) (?<verb>\w+s)( (?<next>\w+))?( |$)");
        private static readonly Regex _AfterNoun = WorkRule.Pattern("^(is|are|was|were|has|have|had)$");
        private static readonly Regex _PartOfAll = WorkRule.Pattern("^(all|most|many|some|each|none|both|half|part|one|two|any) of ");
        private static readonly Regex _Coordinated = WorkRule.Pattern(@"^(only )?[\w-]+ (and|or) [\w-]+ $");
        private static readonly Regex _NoAct = WorkRule.Pattern("^(is|are|was|were|has|have|had|did|and|or|of|in|on|for|to|from|with|that|which|\\w+ed|\\w+ing|went|broke|stopped|ran|got)$");
        private static readonly Regex _Past = WorkRule.Pattern(@"\b(was|were|had|did)\b");
        private static readonly Regex _We = WorkRule.Pattern("^(we|you|i) ");
        private static readonly Regex _TestCase = WorkRule.Pattern("^((the|a|an|one|two) )?(empty|null|invalid|missing|edge|boundary|negative|happy|long|large|duplicate|wrong|expired|unicode|zero) ");
        private static readonly Regex _SoftwareVerb = WorkRule.Pattern("^(skip|hash|ping|score|underline|highlight|encrypt|decrypt|compress|encode|decode|display|notify|alert|warn|emit|inject|queue|enqueue|wrap|map|normalize|trim|truncate|group|paginate|register|persist|sync|poll|block|throttle|debounce|escape|ignore|drop|insert|swap|teach) ");
        private static readonly Regex _Imperative = WorkRule.Pattern(@"^(\w+) (the|a|an|each|every|all|any|its|their|it|them) ");
        private static readonly Regex _NotImperative = WorkRule.Pattern("^(the|a|an|this|that|these|those|it|they|we|you|i|our|your|its|their|there|if|when|for|in|on|at|to|with|from|by|as|of|and|or|but|because|since|once|until|before|after|during|while|all|both|each|every|one|two|some|any|only|most|what|which|how|who|why|where|whether|is|are|was|were|has|have|explain|answer|consider|rank|estimate|recommend|outline|follow|try|measure|start|search|see|weigh|identify|pick|choose|ask|focus|look|cover|mention|link|quote|label|assign|close|group|mark|give|get|take|leave|watch|open|copy)$");
        private static readonly Regex _DutyVerb = WorkRule.Pattern("^(explain|mention|outline|cover|follow|link|quote|focus|look|start|see|mock|stub|assert|exercise) ");
        private static readonly Regex _Surface = WorkRule.Pattern(WorkClassifier.Surface);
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
            if (TakesIn(clause, target)) return true;
            if (target == DutyEnum.Operate) clause = _Variable.Replace(clause, "variable");
            if (_Feature.IsMatch(clause)) return true;
            bool fixes = _Fix.IsMatch(clause);
            bool names = (_Change.IsMatch(clause) || (target == null && _Reads.IsMatch(clause))) && _Named.IsMatch(clause);
            if (_Keeps.IsMatch(clause)) return false;
            if (_ShowsExample.IsMatch(clause)) return target != DutyEnum.Document;
            if (_LooksUp.IsMatch(clause) && !names) return target != DutyEnum.Operate && _From.IsMatch(clause);
            if (target != DutyEnum.Operate && _Shows.IsMatch(clause)) return true;
            if (target != null && target != DutyEnum.Operate && _Covers.IsMatch(clause)) return false;

            int verb = clause.IndexOf(' ') + 1;
            Match end = _ObjectEnd.Match(clause, verb);
            string changed = end.Success ? clause.Substring(verb, end.Index - verb) : clause.Substring(verb);
            string rest = end.Success ? clause.Substring(end.Index) : String.Empty;
            switch (target)
            {
                case DutyEnum.Test:
                    return _Views.IsMatch(changed) || !(_Tests.IsMatch(changed) || (!fixes && (_TestCases.IsMatch(clause.Substring(0, verb) + changed) || (_IntoTests.IsMatch(rest) && !_SourceNamed.IsMatch(changed)))));
                case DutyEnum.Lint:
                    return !(_Lint.IsMatch(changed) && (fixes || clause.StartsWith("remove ", StringComparison.OrdinalIgnoreCase)));
                case DutyEnum.Document:
                    if (_SourceNamed.IsMatch(clause) || _ProductNamed.IsMatch(clause)) return true;
                    return !(_Documents.IsMatch(changed) || _Style.IsMatch(changed) || _IntoDocuments.IsMatch(rest) || (_InDocuments.IsMatch(rest) && !_HardNamed.IsMatch(changed)));
                case null:
                    if (_SourceNamed.IsMatch(clause)) return true;
                    if ((fixes || names) && _HardNamed.IsMatch(changed)) return true;
                    return !(_Files.IsMatch(changed) || _FilePronoun.IsMatch(clause) || (_FileParts.IsMatch(changed) && !_Rewrites.IsMatch(clause)) || (_InFiles.IsMatch(rest) && !_HardNamed.IsMatch(changed)));
                case DutyEnum.Operate:
                    return fixes || names || _Rewrites.IsMatch(clause) || !(_Operations.IsMatch(changed.Trim()) || IsOperationsStep(clause, changed.Trim()));
                default:
                    return fixes || _ProductNamed.IsMatch(clause) || _SourceNamed.IsMatch(clause) || _Views.IsMatch(changed) || !_Results.IsMatch(changed);
            }
        }

        /// <summary>
        /// Whether the clause takes the answer of a review, of research, of a triage or of requirements into the software.
        /// </summary>
        /// <param name="clause">The clause.</param>
        /// <param name="target">Duty of the work, or null for work on operations files.</param>
        /// <returns>True when it does.</returns>
        internal static bool TakesIn(string clause, DutyEnum? target)
        {
            switch (target)
            {
                case DutyEnum.SecurityReview:
                case DutyEnum.ReviewUsability:
                case DutyEnum.Judge:
                case DutyEnum.Research:
                case DutyEnum.Triage:
                case DutyEnum.Specify:
                    return _TakesIn.IsMatch(clause) && !_AppliesResult.IsMatch(clause);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Whether the clause changes code and names it: enough when the owned paths already say that no code changes.
        /// </summary>
        /// <param name="clause">One clause that starts with its verb.</param>
        /// <param name="target">Duty of the work, or null for work on operations files.</param>
        /// <returns>True when it does.</returns>
        internal static bool NamesCode(string clause, DutyEnum? target)
        {
            bool named = _Feature.IsMatch(clause) || _Fix.IsMatch(clause) || ((_Change.IsMatch(clause) || (target == null && _Reads.IsMatch(clause))) && _Named.IsMatch(clause));
            return named && IsCode(clause, target);
        }

        /// <summary>
        /// Whether a clause that does not start with a known verb says how the software behaves, or asks for something that is not
        /// known to belong to the duty.
        /// </summary>
        /// <param name="clause">The clause.</param>
        /// <param name="target">Duty of the work, or null for work on operations files.</param>
        /// <returns>True when it does.</returns>
        internal static bool Describes(string clause, DutyEnum? target)
        {
            if (_Always.IsMatch(clause)) return true;
            Regex own = Own(target);
            Match subject = own.Match(clause);
            bool ours = _We.IsMatch(clause);
            Match states = _States.Match(clause);
            if (states.Success && !ours && !(subject.Success && subject.Index < states.Index && !_Surface.IsMatch(clause))) return true;
            Match now = _Now.Match(clause);
            if (now.Success && !(ours && target == DutyEnum.Research) && !(subject.Success && !_Surface.IsMatch(clause))) return true;

            // Tests, documents, lint and operations files are changes of the repository, so nothing but them may be asked for.
            if (target == null || target == DutyEnum.Test || target == DutyEnum.Document || target == DutyEnum.Lint)
                return !(IsAbout(clause, own) || _Past.IsMatch(clause) || _DutyVerb.IsMatch(clause) || (target == DutyEnum.Test && _TestCase.IsMatch(clause)));

            Match actor = _Actor.Match(clause);
            if (actor.Success && !_NoAct.IsMatch(actor.Groups[5].Value)) return true;
            if (_SoftwareVerb.IsMatch(clause)) return target != DutyEnum.Operate || !subject.Success;
            if (target == DutyEnum.Operate)
            {
                // "The admiral calls it at boot", but not "The admiral images are in the registry".
                Match product = _ProductActor.Match(clause);
                return product.Success && !_NoAct.IsMatch(product.Groups["verb"].Value) && !_AfterNoun.IsMatch(product.Groups["next"].Value);
            }

            Match server = _ServerActor.Match(clause);
            if (server.Success && !_NoAct.IsMatch(server.Groups[4].Value)) return true;
            Match imperative = _Imperative.Match(clause);
            return imperative.Success && !_NotImperative.IsMatch(imperative.Groups[1].Value);
        }

        #endregion

        #region Private-Methods

        // Whether what the duty covers is the subject of the clause or the object of its verb. In "The importer needs a streaming
        // mode, plus tests" it only follows them.
        private static bool IsAbout(string clause, Regex own)
        {
            string text = _PartOfAll.Replace(clause, String.Empty);
            Match end = _ObjectEnd.Match(text);
            if (own.IsMatch(end.Success ? text.Substring(0, end.Index) : text)) return true;
            // "Unit and integration tests for the parser"
            Match subject = own.Match(text);
            return subject.Success && _Coordinated.IsMatch(text.Substring(0, subject.Index));
        }

        private static bool IsOperationsStep(string clause, string changed)
        {
            if (_ProductNamed.IsMatch(clause) || _InSource.IsMatch(clause)) return false;
            return _UsesTool.IsMatch(clause) || _Workplace.IsMatch(changed);
        }

        private static Regex Own(DutyEnum? target)
        {
            switch (target)
            {
                case DutyEnum.Test:
                    return _Tests;
                case DutyEnum.Lint:
                    return _Lint;
                case DutyEnum.Document:
                    return _Documents;
                case DutyEnum.Operate:
                    return _OperationSubject;
                case null:
                    return _Files;
                default:
                    return _Results;
            }
        }

        #endregion
    }
}
