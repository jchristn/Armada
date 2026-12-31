namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Core.Enums;

    /// <summary>
    /// Finds missions whose text clearly asks for work of another duty than Build, with fixed rules: no model, no network. The
    /// title decides, clause by clause; the brief can only confirm it or make it unclear, and it decides alone only when the
    /// title says nothing. Anything that is not clear is software work. The rules read English.
    /// </summary>
    internal static class WorkClassifier
    {
        #region Private-Members

        private const string _MixedRule = "mixed.build_operate";
        private const string _Env = @"\b(staging|production|prod|preprod|cluster|hosts?|vm|vms|kubernetes|k8s|namespace|registry)\b";
        private const string _Problem = @"\b(when|if|whenever|unless|fails?|failing|failed|crash\w*|broken|bugs?|hangs?|faster|automatically|does not|doesn't|cannot|can't|should|asks|shows?|before|after|during|without|each|per|daily|weekly|hourly|in parallel|instead of|as part of|as (a|an|non-root)|in (the )?ci|from (the )?(ci|dashboard|tui|cli|app|ui|console)|every (night|day|week|hour|commit|push|merge|build|time|start|new)|on (startup|start|boot|install|commit|merge|push|save|release)|from \w+ing)\b";
        private const string _Software = @"\b(button|page|screen|tab|dialog|form|panel|view|viewer|editor|picker|menu|icon|badge|chip|column|toggle|settings?|options?|flags?|endpoints?|routes?|api|class|method|function|helper|parser|parsing|validator|importer|detector|detection|support|component|widget|gallery|upload|uploads|thumbnails?|resizer|cache|caching|loader|model|command|cli|syntax|history|queue|duty|stage|rule|rules)\b";
        private const string _Files = @"(dockerfiles?|docker[- ]compose(\.[\w.-]+)?( files?)?|compose files?|(k8s|kubernetes) (manifests?|files?|yaml)|helm charts?|(github actions|ci|gitlab ci) (workflows?|configuration|config|files?)|github actions)";
        private const string _Images = @"\b(images?)\b( (for|at|to|from|with|on|in|and|using|of|tagged|built|via|by|as|that|under|v?\d).*)?$";
        private const string _Object = @"([\w./-]+ ){0,3}";
        private const string _Docs = @"(docs?|documentation|readme(\.md)?|guides?|changelog(\.md)?|runbooks?|tutorials?|manual|faq|release notes|[\w./-]+\.mdx?)";
        private const string _Lint = @"(lint|linter|linting|eslint|stylecop|prettier|roslynator|code[- ]style|code formatting)";

        private const string _BuildVerbs = "fix|implement|add|create|build|rebuild|change|update|refactor|remove|delete|support|make|extend|rename|replace|migrate|handle|prevent|stop|allow|enable|disable|introduce|improve|move|convert|port|write|correct|repair|resolve|detect|show|hide|let|bump|pin|set|switch|edit|modify|upgrade|harden|reduce|simplify|optimize|integrate|wire|expose|return|keep|split|merge|speed up|clean up|rewrite|redesign|use|store|cache|validate|parse|render|send|save|load|sort|filter|accept|reject|limit|retry|log|raise|lower|rework|adjust|align|address|cover|increase|expand|develop|code|generate|regenerate";
        private const string _OtherVerbs = "run|rerun|re-run|execute|push|publish|ship|release|cut|tag|retag|promote|pull|deploy|redeploy|roll out|roll back|rollback|restart|reboot|start|scale|drain|provision|patch|apply|rotate|restore|review|audit|assess|inspect|scan|perform|conduct|do|carry out|research|investigate|compare|evaluate|find out|triage|define|draft|specify|gather|prepare|clarify|plan|design|break down|decompose|propose|document|describe|revise|refresh|clear|threat model|commit|lint";
        private const string _NeutralVerbs = "verify|check|confirm|report|record|note|list|tell|ensure|make sure|wait|test|include|show|name|give|state|say|summarize|log in|sign in";

        private static readonly Regex _Verb = WorkRule.Pattern("^(" + _BuildVerbs + "|" + _OtherVerbs + "|" + _NeutralVerbs + @")(\s|$)");
        private static readonly Regex _BuildVerb = WorkRule.Pattern("^(" + _BuildVerbs + @")\s");
        private static readonly Regex _NeutralVerb = WorkRule.Pattern("^(" + _NeutralVerbs + @")(\s|$)");
        private static readonly Regex _Boundary = WorkRule.Pattern(@"\s*(,|;|:|&|\+)\s*(and then\s+|and\s+|then\s+)?|\s+(and then|and|then)\s+");
        private static readonly Regex _Prefix = WorkRule.Pattern(@"^(fleet action:\s*|\[[^\]]{1,60}\]\s*)+");
        private static readonly Regex _Suffix = WorkRule.Pattern(@"\s*\([^()]{1,80}\)$");
        private static readonly Regex _Question = WorkRule.Pattern(@"^(which|what|how do|how does|how can|how many|how much)\b.*\?$");

        // A title that starts with a verb can still be a name: "Deploy button does nothing", "Run history page".
        private static readonly Regex _Name = WorkRule.Pattern(@"^\w+ (buttons?|pages?|screens?|tabs?|dialogs?|forms?|panels?|views?|viewer|fields?|links?|menus?|icons?|columns?|badges?|chips?|toggles?|settings?|options?|flags?|modes?|dut(y|ies)|stages?|employees?|commands?|endpoints?|routes?|api|handlers?|hooks?|events?|logs?|status|history|records?|jobs?|steps?|notifications?|queues?|types?|models?|class|methods?|functions?|helpers?|parsers?|validators?|runners?|counters?|lists?|tables?|cards?|sections?|widgets?|reports?|results?|templates?|scripts?|workflows?|pipelines?|picker|upload|store|library|fails?|crash\w*|is|are|does|doesn't|should|must|can|cannot|can't|hangs?|breaks?|returns?|shows?|never|always|errors?|times|timeouts?|takes)\b");
        private static readonly Regex _RunsScript = WorkRule.Pattern(@"^(run|rerun|re-run|execute) (the )?(script|command|scripts)\b");
        private static readonly Regex _ProblemTitle = WorkRule.Pattern(@"\b(fails?|failing|crash\w*|broken|bugs?|errors?|wrong|does nothing|missing|slow|hangs?|does not|doesn't)\b");

        private static readonly Regex _Code = WorkRule.Pattern(@"^(implement|refactor|rewrite|develop|code|fix) |\b(code|bugs?|crash\w*|class|classes|method|function|functions|endpoints?|api|features?|handlers?|services?|parser|validation|component|screens?|pages?|buttons?|database|schema|migration|tests?|[\w-]+\.(cs|ts|tsx|js|jsx|py|go|java|rb|rs|sh|bat|ps1|sql|css))\b|\bsrc/");

        private static readonly Regex _ChangeVerb = WorkRule.Pattern("^(fix|implement|add|create|change|update|refactor|remove|delete|rewrite|rename|replace|extend|modify|edit|write|move|migrate|support|introduce|develop|code|correct|repair) ");
        private static readonly Regex _AboutTests = WorkRule.Pattern(@"\b(tests?|cases?|suites?|coverage|fixtures?|assertions?)\b");
        private static readonly Regex _AboutDocuments = WorkRule.Pattern(@"\b" + _Docs + @"\b|\b(sections?|examples?|paragraphs?|chapters?|wording|links?|tables?|headings?)\b");
        private static readonly Regex _AboutLint = WorkRule.Pattern(@"\b" + _Lint + @"\b|\b(warnings?|violations?|style)\b");
        private static readonly Regex _AboutFiles = WorkRule.Pattern(@"\b" + _Files + @"\b");

        // Order matters: the first rule that matches a clause decides it.
        private static readonly IReadOnlyList<WorkRule> _Rules = new List<WorkRule>
        {
            new WorkRule("operate.images", WorkKindEnum.Clear, DutyEnum.Operate, "Building and pushing container images is operations work.",
                @"^(push|publish|ship|release|retag|tag|promote|pull) (.* )?(the|all|our|these|v?\d+\.\d+\S*) " + _Object + _Images + @"|^(push|publish|ship|release|retag|tag|promote|pull) .*\bimages?\b.*(registry|docker hub|ghcr|v?\d+\.\d+)|^(build|rebuild|make|create) (.* )?(the|all|our|these|v?\d+\.\d+\S*) " + _Object + @"(docker|container|oci|multi-arch|release|v?\d+\.\d+\S*) " + _Images + @"|^(build|rebuild) (the |all |our |new )*images? .*(registry|docker hub|ghcr|\btag(ged)?\b|v?\d+\.\d+)",
                _Problem + "|" + _Software),
            new WorkRule("operate.script", WorkKindEnum.Clear, DutyEnum.Operate, "Running a script is operations work.",
                @"^(run|rerun|re-run|execute) (the |our |a )?(script |command )?[\w./\\-]+\.(sh|bat|cmd|ps1)\b|^(run|rerun|re-run|execute) (the |our )([\w./-]+ ){1,4}script( (on|against) .*(" + _Env + @"|\b(servers?|databases?|environment)\b).*)?$|^(run|execute) (docker (push|pull|build|buildx|compose|login)|docker-compose (up|down|pull|build|restart)|kubectl (apply|rollout|scale|delete|get|describe)|helm (install|upgrade|rollback)|terraform (apply|plan)|ansible-playbook)\b",
                _Problem),
            new WorkRule("operate.deploy", WorkKindEnum.Clear, DutyEnum.Operate, "Deploying is operations work.",
                @"^(deploy|redeploy|promote|roll out|roll back|rollback) .*\b(to|on|in|onto|from) (.* )?((our |the )?(staging|production|prod|preprod)\b|(the|our) ([\w.-]+ ){0,3}(hosts?|vms?|servers?|cluster|environment|namespace)\b)|^(deploy|redeploy|roll out|roll back|rollback) (the )?([\w-]+ ){0,3}v?\d+\.\d+\S*$",
                _Problem + "|" + _Software),
            new WorkRule("operate.server", WorkKindEnum.Clear, DutyEnum.Operate, "Looking after servers and environments is operations work.",
                @"^(restart|reboot|drain) .*\b(servers?|services?|containers?|hosts?|vms?|nodes?|clusters?|pods?|nginx|postgres|redis)\b|^(start|stop|scale|provision|patch|upgrade|restore|rotate) .*\b((the|our) ([\w.-]+ ){0,3}(hosts?|vms?|servers?|cluster)|staging|production|prod|preprod)( (hosts?|servers?|vms?|cluster|environment|database|nodes))?( (to|with|on|in|for|from|at) .*)?$|^(apply) (the )?(k8s|kubernetes) manifests?\b",
                _Problem + "|" + _Software + "|service workers?"),
            new WorkRule("release.versioned", WorkKindEnum.WarnOnly, null, "A versioned package release has its own pipeline, which proposes the version, verifies the files and publishes them.",
                @"^(release|ship|publish|tag|cut) (the |a |new |next |version |package )*([\w.-]+ )?(version )?(v?\d+\.\d+\.\d+\S*|v\d+\.\d+|\d+\.\d+)( (to|of|on|release|package|packages)\b.*)?$|^(release|ship|publish|push) .*\b(to (nuget|npm|pypi|crates\.io)|(nuget|npm|pypi) packages?)\b.*$|^(cut|publish|make|create|prepare) (a |the |our )(new |next |[\w.-]+ )?release( .*)?$",
                @"\b(notes?|docs?|guide|page|screen|button|images?|when|if|stage|pipeline|workflow|script|checklist|candidate parser)\b"),
            new WorkRule("operate.files", WorkKindEnum.Clear, DutyEnum.Operate, "The mission changes only Dockerfiles, CI or Kubernetes files, which are operations files.",
                @"^(add|update|change|bump|pin|fix|set|move|switch|remove|edit|improve|modify|upgrade|harden|reduce|simplify|optimize|create|write) (the |a |an |our |all |every |new )*([\w./-]+ ){0,2}" + _Files + @"( (to|so|for|in|with|from|on|of|that) .*)?$|^(add|update|change|bump|pin|fix|set|move|switch|remove|edit|improve|modify|upgrade|harden|reduce|simplify|optimize) .*\b(in|to|into|from) (the |our |all |every )*([\w./-]+ )?" + _Files + "$",
                _Software + @"|\b(every new|each|generated|crash\w*|when|scanner|tests?|docs?|documentation|guide|readme)\b") { Reviewed = true },
            new WorkRule("test.add", WorkKindEnum.Clear, DutyEnum.Test, "The mission only adds tests.",
                @"^(add|write|create|extend|increase|improve|expand|cover) (the |a |an |more |missing |new |some |our )*([\w-]+ ){0,3}(tests|test cases|test coverage|(unit|integration|regression|e2e|end-to-end) test)( (for|of|covering|that|around|on|in|to|against) .*)?$",
                @"\b(connection|button|page|tab|screen|panel|dialog|runner|framework|harness|mode|fixtures?)\b"),
            new WorkRule("lint.fix", WorkKindEnum.Clear, DutyEnum.Lint, "The mission only fixes lint or style.",
                "^(fix|resolve|clean up|clear|address|correct) (the |all |remaining |every |existing |our )*([\\w-]+ )?" + _Lint + @"( (errors?|warnings?|findings?|issues?|violations?|problems?))?( (in|across|from|of|reported) .*)?$|^lint (the |all |our )?(code|repository|repo|solution|project)\b.*$",
                @"\b(crash\w*|stage|parser|page|screen|config|configuration|button|duty|rule)\b"),
            new WorkRule("specify.requirements", WorkKindEnum.Clear, DutyEnum.Specify, "The mission asks for requirements.",
                @"^(write|define|draft|specify|gather|prepare|clarify|create|document) (the |a |an |our |product |business |functional |user )*([\w-]+ )?(requirements|product spec|product specification|specification|user stories|prd|product brief)( (for|of|on|about) .*)?$",
                @"\b(openapi|validation|parser|page|file|txt|tests?)\b"),
            new WorkRule("plan.only", WorkKindEnum.WarnOnly, DutyEnum.Plan, "The mission only asks for a plan. A Plan stage fans out into the work it plans, so it starts with a pipeline that has one.",
                @"^plan (the|a|an|how|our|for)\b.*$|^(write|make|draft|create|prepare|propose|design) (a |an |the )?([\w-]+ )?plan( (for|to|of|on) .*)?$|^(break down|decompose) .*$",
                @"\b(page|screen|button|parser|test plan|tests|stage)\b"),
            new WorkRule("document.write", WorkKindEnum.Clear, DutyEnum.Document, "The mission only writes documentation.",
                @"^(write|update|improve|add|rewrite|correct|fix|refresh|revise|expand|extend|create|edit) (the |a |an |our |new |missing |some )*([\w./-]+ ){0,4}" + _Docs + @"( (for|of|to|in|on|with|about|that|so|after|from|describing|explaining) .*)?$|^document (the |how |our |all |every |what |which )\S.*$",
                @"\b(links?|search|automatically|when|each|every new|on (release|merge|commit)|page|site|component|layout|generator|xml docs?|doc comments?|comments|viewer|button|tab|endpoint returns|parser|importer|crash\w*|upload)\b"),
            new WorkRule("security.review", WorkKindEnum.Clear, DutyEnum.SecurityReview, "The mission asks for a security review.",
                @"^(scan|check) (the |our |whole )*(code|codebase|repository|repo|source|dependencies)( code)? for (security|vulnerabilit|secrets)|^(review|audit|assess|inspect) .*\b(for (security|vulnerabilit\w+|injection|secrets)|security( (defects|issues|holes|problems|posture|risks))?|vulnerabilit\w+)\b.*$|^(do|perform|conduct|carry out|run) (a |an |the )?([\w-]+ )?security (review|audit|assessment)\b.*$|^security (review|audit|assessment)( (of|for)\b.*)?$|^threat model\b.*$",
                @"\b(page|tab|button|events?|logs?|logging)\b"),
            new WorkRule("usability.review", WorkKindEnum.Clear, DutyEnum.ReviewUsability, "The mission asks for a usability review.",
                @"^(review|audit|assess|evaluate) .*\b(usability|ux|accessibility|user experience)\b.*$|^(do|perform|conduct|carry out|run) (a |an |the )?([\w-]+ )?(usability|ux|accessibility) (review|audit|assessment)\b.*$|^(usability|ux|accessibility) (review|audit|assessment)( (of|for)\b.*)?$"),
            new WorkRule("judge.review", WorkKindEnum.WarnOnly, DutyEnum.Judge, "The mission asks for a code review. A Judge stage reviews the work of the stage before it, and a mission on its own has none.",
                @"^review (the |this |that |our |my |a |all |open )*([\w-]+ )?(code|pull requests?|prs?|diff|changes?|commits?|branch|merge requests?|patch|implementation)\b.*$|^(do|perform|conduct|carry out) (a |the )?code review\b.*$|^code review( (of|for)\b.*)?$",
                @"\b(page|screen|tab|button)\b"),
            new WorkRule("research.question", WorkKindEnum.Clear, DutyEnum.Research, "The mission asks a question that a report answers.",
                @"^research (which|what|how|whether|the|options|alternatives|our|possible|existing|available|ways|current|if)\b.*$|^(investigate|evaluate|find out) (which|what|whether|how many|how much)\b.*$|^compare (the |our |available |existing )*([\w-]+ ){0,3}(options|alternatives|libraries|vendors|providers|frameworks|pricing|approaches|tools)( (for|to|of) .*)?$",
                @"\b(leaks?|by (name|value|id)|crash\w*|fails?|bugs?|broken|button|page|screen|regression)\b"),
            new WorkRule("triage.items", WorkKindEnum.Clear, DutyEnum.Triage, "The mission asks to sort items.",
                @"^triage (the |new |open |all |incoming |this |these |our |unassigned |customer |support )*([\w-]+ )?(issues?|bugs?|bug reports?|tickets?|items?|reports|alerts?|backlog|inbox|failures|feedback|requests?|findings)( .*)?$",
                @"\b(automatically|when|each|every|on arrival|with a model|page|screen|button|tab)\b")
        }.AsReadOnly();

        private static readonly WorkRule _Build = new WorkRule("build", WorkKindEnum.Build, DutyEnum.Build, "Software work.", "^");
        private static readonly WorkRule _Neutral = new WorkRule("neutral", WorkKindEnum.Neutral, null, "A step of any work.", "^");

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Classify a mission.
        /// </summary>
        /// <param name="title">Title.</param>
        /// <param name="description">Brief.</param>
        /// <param name="mode">Mode. A read-only mission runs, writes and changes nothing.</param>
        /// <param name="ownedPaths">Files it may change, or null.</param>
        /// <returns>What it asks for, or null for software work and anything unclear.</returns>
        internal static WorkClassification? Classify(string? title, string? description, MissionModeEnum mode, IReadOnlyCollection<string>? ownedPaths)
        {
            bool readOnly = MissionModeContract.IsReadOnly(mode);
            WorkBrief brief = new WorkBrief(description);
            OwnedPathKinds paths = new OwnedPathKinds(ownedPaths);
            // Some clients make the title from the start of the brief and cut it, so the whole sentence is read instead.
            string trimmed = (title ?? String.Empty).Trim();
            bool cut = trimmed.Length > 0 && brief.Sentences.Count > 0 && (description ?? String.Empty).TrimStart().StartsWith(trimmed, StringComparison.Ordinal);
            string text = NormalizeTitle(cut ? brief.Sentences[0] : trimmed.Split('\n')[0]);
            List<WorkRule?> clauses = Read(text);
            bool fromTitle = clauses.Any(c => c != null);
            if (!fromTitle)
            {
                // A title such as "Nightly images" names no act, so the first sentence of the brief may say it.
                if (brief.Sentences.Count == 0 || _ProblemTitle.IsMatch(text)) return null;
                clauses = Read(brief.Sentences[0]);
            }

            if (clauses.Count == 0 || clauses.Any(c => c == null)) return null;
            List<WorkRule> asked = clauses.Where(c => c!.Kind != WorkKindEnum.Neutral).Select(c => c!).ToList();
            if (asked.Count == 0) return null;

            DutyEnum? target = asked.Any(r => r.Reviewed) || paths.Operations ? null : asked[0].Kind == WorkKindEnum.Build && paths.Documents ? DutyEnum.Document : asked[0].Duty;
            List<WorkRule> steps = Steps(brief, target);
            bool builds = asked.Any(r => r.Kind == WorkKindEnum.Build);
            WorkRule? operates = asked.FirstOrDefault(IsOperation);
            if (builds)
            {
                if (readOnly) return null;
                if (paths.Operations && !steps.Any(s => s.Kind == WorkKindEnum.Build)) return WorkClassification.Of(Rule("operate.files"), true);
                if (paths.Documents && !steps.Any(s => s.Kind == WorkKindEnum.Build) && operates == null) return WorkClassification.Of(Rule("document.write"), false);
                // Only an image push or a deployment is worth a word: a brief that also runs a script is common.
                operates ??= fromTitle ? steps.FirstOrDefault(s => IsOperation(s) && s.Id != "operate.script" && s.Id != "operate.files") : null;
                return operates == null || operates.Id == "operate.files" ? null : Mixed();
            }

            WorkRule work = asked[0];
            if (asked.Any(r => r.Duty != work.Duty)) return null;
            WorkRule? change = asked.FirstOrDefault(r => r.Reviewed);
            bool code = paths.Source || steps.Any(s => s.Kind == WorkKindEnum.Build);
            if (work.Duty == DutyEnum.Operate)
            {
                if (readOnly) return null;
                if (code) return change != null && asked.Count == 1 ? null : Mixed();
                if (change != null && !paths.None && !paths.Operations) return null;
                return WorkClassification.Of(work, change != null);
            }

            if (work.Duty == null) return WorkClassification.Of(work, false);
            if (code) return null;
            if (work.Duty == DutyEnum.Test && (readOnly || !(paths.None || paths.Tests))) return null;
            if (work.Duty == DutyEnum.Document && (readOnly || !(paths.None || paths.Documents))) return null;
            if (work.Duty == DutyEnum.Lint && readOnly) return null;
            return WorkClassification.Of(work, false);
        }

        #endregion

        #region Private-Methods

        private static WorkClassification Mixed()
        {
            return new WorkClassification(_MixedRule, WorkKindEnum.Mixed, DutyEnum.Operate, false, "The mission changes code and also runs operations.");
        }

        private static bool IsOperation(WorkRule rule)
        {
            return rule.Duty == DutyEnum.Operate;
        }

        private static WorkRule Rule(string id)
        {
            return _Rules.First(r => r.Id == id);
        }

        private static string NormalizeTitle(string title)
        {
            string value = title.Trim();
            if (value.Length > 400) value = value.Substring(0, 400);
            value = _Prefix.Replace(value, String.Empty);
            value = _Suffix.Replace(value, String.Empty);
            return WorkBrief.Clean(value);
        }

        // The rule of each clause, null for one that is not understood. Empty text has no clause.
        private static List<WorkRule?> Read(string text)
        {
            List<WorkRule?> rules = new List<WorkRule?>();
            if (text.Length == 0) return rules;
            if (_Question.IsMatch(text) && !_ProblemTitle.IsMatch(text))
            {
                rules.Add(Rule("research.question"));
                return rules;
            }

            int start = 0;
            foreach (Match boundary in _Boundary.Matches(text))
            {
                string rest = text.Substring(boundary.Index + boundary.Length);
                if (boundary.Index < start || !_Verb.IsMatch(rest)) continue;
                string clause = text.Substring(start, boundary.Index - start).Trim();
                start = boundary.Index + boundary.Length;
                // "Harbor: run install.sh" starts with a subject, not with an act.
                if (boundary.Value.TrimStart().StartsWith(':') && !_Verb.IsMatch(clause)) continue;
                rules.Add(RuleOf(clause));
            }

            rules.Add(RuleOf(text.Substring(start).Trim()));
            return rules;
        }

        private static WorkRule? RuleOf(string clause)
        {
            // "Build and push the images" gives the first act no object of its own.
            if (clause.IndexOf(' ') < 0) return _Verb.IsMatch(clause) ? _Neutral : null;
            if (_Name.IsMatch(clause) && !_RunsScript.IsMatch(clause)) return null;
            WorkRule? rule = _Rules.FirstOrDefault(r => r.Matches(clause));
            if (rule != null) return rule;
            if (_NeutralVerb.IsMatch(clause)) return _Neutral;
            return _BuildVerb.IsMatch(clause) ? _Build : null;
        }

        // The acts the brief asks for in so many words: operations, and changes that name code.
        // A change to the very files the work is about is no change of code.
        private static List<WorkRule> Steps(WorkBrief brief, DutyEnum? target)
        {
            Regex? about = target == DutyEnum.Test ? _AboutTests : target == DutyEnum.Document ? _AboutDocuments : target == DutyEnum.Lint ? _AboutLint : target == null ? _AboutFiles : null;
            List<WorkRule> steps = new List<WorkRule>();
            foreach (string sentence in brief.Sentences)
            {
                if (!_Verb.IsMatch(sentence)) continue;
                foreach (WorkRule? rule in Read(sentence))
                {
                    if (rule == null) continue;
                    if (rule.Kind != WorkKindEnum.Build || (_ChangeVerb.IsMatch(sentence) && _Code.IsMatch(sentence) && (about == null || !about.IsMatch(sentence)))) steps.Add(rule);
                }
            }

            return steps;
        }

        #endregion
    }
}
