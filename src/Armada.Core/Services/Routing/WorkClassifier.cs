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
        #region Internal-Members

        /// <summary>Operations files.</summary>
        internal const string Files = @"(dockerfiles?|docker[- ]compose(\.[\w.-]+)?( files?)?|compose files?|(k8s|kubernetes) (manifests?|files?|yaml)|helm charts?|(github actions|ci|gitlab ci) (workflows?|configuration|config|files?)|github actions)";

        /// <summary>Documents.</summary>
        internal const string Docs = @"(docs?|documentation|readme(\.md)?|guides?|changelog(\.md)?|runbooks?|tutorials?|manual|faq|release notes|[\w./-]+\.mdx?)";

        /// <summary>Lint and style.</summary>
        internal const string Lint = @"(lint|linter|linting|eslint|stylecop|prettier|roslynator|code[- ]style|code formatting)";

        /// <summary>A place in the product or in a store. What is put there is a feature: "Add a tutorial to the dashboard".</summary>
        internal const string Surface = _In + "(" + _Screens + @"|database|db|disk|records?|tables?|stores?|storage|cache|bucket|s3|files?|queue|memory|vault|session|state|releases?|voyages?|missions?|vessels?|captains?|employees?|tenants?|installer|response|payload|prompts?|context|docks?)\b";

        #endregion

        #region Private-Members

        private const string _In = @"\b(in|into|to|on|onto|from|inside|within) (the |a |an |our |its |each |every )?([\w-]+ )?";
        private const string _Screens = "dashboard|tui|cli|ui|apps?|wizard|sidebar|menu|pages?|screens?|panel|header|footer|modal|toolbar|console|terminal|editor|extension|reports?|logs?|onboarding|inbox|forms?|settings|leaderboard|scorecards?|charts?|profile";
        private const string _Screen = _In + "(" + _Screens + @")\b";
        private const string _Entity = "(captains?|employees?|missions?|voyages?|vessels?|fleets?|harbors?|docks?|dut(y|ies)|stages?|pipelines?|skills?|secrets?|tools?|tool servers?|standing orders?|triggers?)";
        private const string _MixedRule = "mixed.build_operate";
        // A real place: an environment by its name, a host of one, or a host with a name of its own. "The server" is none: it is also what
        // the software calls itself.
        private const string _Env = @"((the |our |all |every )*((staging|production|prod|preprod)( (hosts?|servers?|vms?|machines?|cluster|nodes?|environment|namespace|database))?|([\w.-]+ )?((staging|production|prod|preprod|demo|qa|uat) (hosts?|servers?|vms?|machines?|cluster|nodes?|environment|namespace|database)|build (hosts?|vms?|machines?)))|(the |our )?(host|server|vm) [a-z]\w*-\d+|[\w-]+\.[\w.-]*\w\.(com|org|net|io|local|internal|lan|dev))";
        private const string _To = @"( (to|from) (ubuntu |debian |alpine |rhel |postgres |postgresql |nginx |redis |kubernetes )?v?\d[\w.-]*( (replicas?|workers?|nodes?|pods?|instances?))?)*( from .*\b(backup|snapshot|dump)\b.*)?( (now|again|tonight|today))?";
        private const string _Infrastructure = @"((the |our |all )+([\w.-]+ ){0,3}(servers?|services?|containers?|hosts?|vms?|nodes?|pods?|workers?|replicas?|deployment|database|nginx|postgres|postgresql|redis|admiral|proxy|certificates?)|nginx|postgres|postgresql|redis|admiral)";
        private const string _ScriptTarget = @"(" + _Env + @"|(every|all) ([\w.-]+ ){0,2}(hosts?|vms?|machines?|servers?|vessels?)|(the|our) ([\w.-]+ ){1,3}(hosts?|vms?|machines?|cluster))";
        private const string _ScriptArgument = @"[\w@:+-]*[/.=\d-][\w./:=@+-]*";
        private const string _Registry = @"(v?\d+\.\d+|\bregistry\b|\bdocker hub\b|\bghcr\b)";

        // How a script runs is a feature of the software that runs it.
        private const string _Qualified = @"\b(sandbox\w*|docks?|worktrees?|background|as|with|through|via|inside|under|isolat\w*|using|captains?|missions?|stages?|harbors?|hooks?|once|in (a|the) (tests?|suite|pipeline|app|installer|container)|previews?)\b";
        private const string _Recurring = @"\b(when|whenever|before|after|during|each|per|every|automatically|if|unless|instead of|as part of|on (commit|push|merge|landing|save|startup|demand)|with (a model|ai|an llm|captains?))\b";
        private const string _Problem = @"\b(when|if|whenever|unless|fails?|failing|failed|crash\w*|broken|bugs?|hangs?|faster|automatically|does not|doesn't|cannot|can't|should|asks|shows?|before|after|during|without|each|per|daily|weekly|hourly|in parallel|instead of|as part of|as (a|an|non-root)|in (the )?ci|from (the )?(ci|dashboard|tui|cli|app|ui|console)|every (night|day|week|hour|commit|push|merge|build|time|start|new)|on (startup|start|boot|install|commit|merge|push|save|release)|from \w+ing)\b";
        private const string _Software = @"\b(button|page|screen|tab|dialog|form|panel|view|viewer|editor|picker|menu|icon|badge|chip|column|toggle|settings?|options?|flags?|endpoints?|routes?|api|class|method|function|helper|parser|parsing|validator|importer|detector|detection|support|component|widget|gallery|upload|uploads|thumbnails?|resizer|cache|caching|loader|model|command|cli|syntax|history|queue|duty|stage|rule|rules)\b";

        private const string _BuildVerbs = "fix|read|implement|add|create|build|rebuild|change|update|refactor|remove|delete|support|make|extend|rename|replace|migrate|handle|prevent|stop|allow|enable|disable|introduce|improve|move|convert|port|write|correct|repair|resolve|detect|show|hide|let|bump|pin|set|switch|edit|modify|upgrade|harden|reduce|simplify|optimize|integrate|wire|expose|return|keep|split|merge|speed up|clean up|rewrite|redesign|use|store|cache|validate|parse|render|send|save|load|sort|filter|accept|reject|limit|retry|log|raise|lower|rework|adjust|align|address|cover|increase|expand|develop|code|generate|regenerate";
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

        // "We also need to fix it" and "In src/Parser.cs, change the check" ask for a change too, though they do not start with it.
        private static readonly Regex _Obliged = WorkRule.Pattern(@"^(we|you|i|it|this)( \w+)? (need|needs|must|should|has|have|want)( to| also)* ");
        private static readonly Regex _Within = WorkRule.Pattern("^(in|at|inside|within) ");

        // A sentence that says how the software behaves now, such as "Docks ignore it today", introduces a change of it.
        private static readonly Regex _Behaves = WorkRule.Pattern(@"\b(ignores? (it|them|this|that|the)|always (uses?|runs?|takes?|pushes|tags?|writes?|picks?|starts?)|no longer)\b");

        // "Show the output in the mission log" is a feature of what has the log.
        private static readonly Regex _ShowsInProduct = WorkRule.Pattern("^(show|include|list|name|give|state|record|note|report|tell) .*" + _Screen);
        private static readonly Regex _StoresInProduct = WorkRule.Pattern("^(store|save|keep|write|log|send) .*" + Surface);
        private static readonly Regex _GivesProduct = WorkRule.Pattern("^(give|tell) (the |a |an |each |every |all |new |idle )*" + _Entity + @"\b");

        // What is ensured is a state, so it is read as one: "Make sure the scheduler skips paused captains".
        private static readonly Regex _Ensures = WorkRule.Pattern("^(make sure|ensure) (that )?");
        private static readonly Regex _Shows = WorkRule.Pattern("^show ");
        private static readonly Regex _Patches = WorkRule.Pattern("^patch ");
        private static readonly Regex _LoneBuildVerb = WorkRule.Pattern("^(fix|implement|develop|code|refactor|build|change|improve|integrate|correct|repair)$");

        private static readonly Regex _FirstDocument = WorkRule.Pattern(@"\b" + Docs + @"\b");
        private static readonly Regex _Preposition = WorkRule.Pattern(@"\b(for|of|in|to|over|from|on|by|into|with|and|or|as|via|between)\b");
        private static readonly Regex _PartOf = WorkRule.Pattern(@"\b(typos?|mistakes?|errors?|sections?|examples?|paragraphs?|chapters?|wording|headings?|notes?|instructions|steps|entry|entries|screenshots?|diagrams?|spelling|grammar) (in|to|of|from|for) (the |our |a |an |all )*([\w./-]+ )?$");

        // Order matters: the first rule that matches a clause decides it.
        private static readonly IReadOnlyList<WorkRule> _Rules = new List<WorkRule>
        {
            new WorkRule("operate.images", WorkKindEnum.Clear, DutyEnum.Operate, "Building and pushing container images is operations work.",
                @"^(build|rebuild|push|publish|ship|release|promote|pull) (.* )?images?( (for|at|to|from|in|on|as|of|tagged|v?\d)[^,]*)?" + _Registry + @"(\S*)?( (for|at|as|from) .*)?$|^(build|rebuild|push|publish|ship|release|promote|pull) (.* )?v?\d+\.\d+\S* ([\w./-]+ ){0,3}images?( (for|to|from|at|on|and|of) .*)?$|^(retag|tag) .*\bimages?\b.*(" + _Registry + @"|\blatest\b)|^(retag|tag) .*v?\d+\.\d+\S* ([\w./-]+ ){0,3}images?\b|^(build|rebuild|push|publish) (the |all |our |these )+([\w-]+ )?(docker|container|oci|multi-arch|release) images?( (for|to|from|at|of) .*)?$|^(push|publish) (the |all |our |these )+images?$",
                _Problem + "|" + _Software + @"|\bwith (the |its |a |an )?(commit|sha|branch|git|retries|backoff|progress)\b"),
            new WorkRule("operate.script", WorkKindEnum.Clear, DutyEnum.Operate, "Running a script is operations work.",
                @"^(run|rerun|re-run|execute) (the |our |a )?(script |command )?[\w./\\-]+\.(sh|bat|cmd|ps1)( " + _ScriptArgument + @")*( at [\w./-]+| (for|from) (commit |tag |branch |version |the )*(v?\d\S*|[0-9a-f]{7,40}|main)| (on|against|in) " + _ScriptTarget + @"( .*)?)*(: .*)?$",
                _Problem + "|" + _Qualified + "|" + _Screen),
            new WorkRule("operate.script", WorkKindEnum.Clear, DutyEnum.Operate, "Running a script is operations work.",
                @"^(run|rerun|re-run|execute) (the |our )([\w./-]+ ){1,4}script (on|against|in) " + _ScriptTarget + @"( .*)?$|^(run|execute) (docker (push|pull|build|buildx|compose|login)|docker-compose (up|down|pull|build|restart)|kubectl (apply|rollout|scale|delete|get|describe)|helm (install|upgrade|rollback)|terraform (apply|plan)|ansible-playbook)\b",
                _Problem + "|" + _Qualified + "|" + _Screen),
            new WorkRule("operate.deploy", WorkKindEnum.Clear, DutyEnum.Operate, "Deploying is operations work.",
                @"^(deploy|redeploy|promote|roll out|roll back|rollback) (.* )?(to|on|in|onto|from) " + _Env + _To + @"$|^(redeploy|roll back|rollback) " + _Env + _To + @"$|^(deploy|redeploy|roll out|roll back|rollback) (the )?([\w-]+ ){0,3}(v\d+\.\d+\S*|\d+\.\d+\.\d+\S*)( (to|on|in|onto) (the |our )([\w.-]+ ){0,3}(hosts?|vms?|servers?|cluster|environment|namespace))?$",
                _Problem + "|" + _Software + @"|\b(transactions?|migrations?|previews?|gracefully|voyages?|missions?|captains?)\b"),
            new WorkRule("operate.server", WorkKindEnum.Clear, DutyEnum.Operate, "Looking after servers and environments is operations work.",
                @"^(restart|reboot|drain|start|stop|scale|provision|patch|upgrade|restore|rotate) (" + _Infrastructure + @" (on|in|of|for|from) )?" + _Env + _To + @"$|^(restart|reboot) (the |our |all )?([\w.-]+ ){1,3}on " + _Env + _To + @"$|^apply the (k8s|kubernetes) manifests?( (to|in|on) " + _Env + @")?$|^apply (k8s|kubernetes) manifests? (to|in|on) " + _Env + "$",
                _Problem + "|" + _Software + "|service workers?"),
            new WorkRule("release.versioned", WorkKindEnum.WarnOnly, null, "A versioned package release has its own pipeline, which proposes the version, verifies the files and publishes them.",
                @"^(release|ship|publish|tag|cut) (the |a |new |next |version |package )*([\w.-]+ )?(version )?(v?\d+\.\d+\.\d+\S*|v\d+\.\d+|\d+\.\d+)( (to|of|on|release|package|packages)\b.*)?$|^(release|ship|publish|push) .*\b(to (nuget|npm|pypi|crates\.io)|(nuget|npm|pypi) packages?)\b.*$|^(cut|publish|make|create|prepare) (a |the |our )(new |next |[\w.-]+ )?release( (v?\d|for|of|to|from|with|on|today|now|this|candidate).*)?$",
                _Recurring + "|" + _Screen + @"|\b(press|branch|branches|notes?|docs?|guide|page|screen|button|images?|when|if|stage|pipeline|workflow|script|checklist|candidate parser)\b"),
            new WorkRule("operate.files", WorkKindEnum.Clear, DutyEnum.Operate, "The mission changes only Dockerfiles, CI or Kubernetes files, which are operations files.",
                @"^(add|update|change|bump|pin|fix|set|move|switch|remove|edit|improve|modify|upgrade|harden|reduce|simplify|optimize|create|write) (the |a |an |our |all |every |new )*([\w./-]+ ){0,2}" + Files + @"( (to|so|for|in|with|from|on|of|that) .*)?$|^(add|update|change|bump|pin|fix|set|move|switch|remove|edit|improve|modify|upgrade|harden|reduce|simplify|optimize) .*\b(in|to|into) (the |our |all |every )*([\w./-]+ )?" + Files + "$",
                _Software + "|" + Surface + @"|\b(vessels|every new|each|generated|crash\w*|when|scanner|tests?|docs?|documentation|guide|readme)\b") { Reviewed = true },
            new WorkRule("test.add", WorkKindEnum.Clear, DutyEnum.Test, "The mission only adds tests.",
                @"^(add|write|create|extend|increase|improve|expand|cover) (the |a |an |more |missing |new |some |our )*([\w-]+ ){0,3}(tests|test cases|test coverage|(unit|integration|regression|e2e|end-to-end) test)( (for|of|covering|that|around|on|in|to|against) .*)?$",
                Surface + @"|\b(to run|themselves|on demand|(health|connectivity|latency|speed|self|liveness|reachability|ping|skills?|a/b|ab|network|credentials?) tests)\b|\b(connection|button|page|tab|screen|panel|dialog|runner|framework|harness|mode|fixtures?|pipelines?|gate|stage|step|duty|automatically|on (commit|push|merge|every)|with (a model|ai|an llm)|to (missions|voyages|vessels))\b"),
            new WorkRule("lint.fix", WorkKindEnum.Clear, DutyEnum.Lint, "The mission only fixes lint or style.",
                @"^(fix|resolve|clean up|clear|address|correct) (the |all |remaining |every |existing |our )*([\w-]+ )?(" + Lint + @" (errors?|warnings?|findings?|issues?|violations?|problems?)|lint|linting|code[- ]style|code formatting)( (in|across|from|of|reported) .*)?$",
                _Recurring + @"|\b(while|as you type|editor|crash\w*|stage|parser|page|screen|config|configuration|button|duty|rule)\b"),
            // "Fix lint errors in the dashboard" names where the code is, "Lint code in the editor" where a feature goes.
            new WorkRule("lint.fix", WorkKindEnum.Clear, DutyEnum.Lint, "The mission only fixes lint or style.",
                @"^lint (the |all |our )+([\w-]+ )?(code|codebase|repository|repo|solution|project)\b.*$",
                _Recurring + "|" + Surface + @"|\b(while|as you type|live|parser|page|stage|button)\b"),
            new WorkRule("specify.requirements", WorkKindEnum.Clear, DutyEnum.Specify, "The mission asks for requirements.",
                @"^(write|define|draft|specify|gather|prepare|clarify|create|document) (the |a |an |our |product |business |functional |user )*([\w-]+ )?(requirements|product spec|product specification|specification|user stories|prd|product brief)( (for|of|on|about) .*)?$",
                _Recurring + "|" + Surface + @"|\b(requirements|specification) (for|of|on|about) (the |a |an |all |our )*" + _Entity + @"$|\b(openapi|validation|parser|page|file|txt|tests?)\b"),
            new WorkRule("plan.only", WorkKindEnum.WarnOnly, DutyEnum.Plan, "The mission only asks for a plan. A Plan stage fans out into the work it plans, so it starts with a pipeline that has one.",
                @"^plan (the|a|an|how|our|for)\b.*$|^(write|make|draft|create|prepare|propose|design) (a |an |the |our )?((new|short|detailed|high-level|step-by-step|phased|technical|implementation|migration|project|rollout|work|delivery|execution|development|refactoring|upgrade|mission|release) ){0,2}plan( (for|to|of|on) .*)?$|^(break down|decompose) (the |this |our |a )*([\w-]+ ){0,4}(work|project|epic)( (for|of|on|into) .*)?$|^(break down|decompose) .* into ([\w-]+ ){0,3}(missions|tasks|steps|slices|work items)( .*)?$",
                @"\b(page|screen|button|parser|test plan|tests|stage)\b"),
            new WorkRule("document.write", WorkKindEnum.Clear, DutyEnum.Document, "The mission only writes documentation.",
                @"^(write|update|improve|add|rewrite|correct|fix|refresh|revise|expand|extend|create|edit) (the |a |an |our |new |missing |some )*([\w./-]+ ){0,4}" + Docs + @"( (for|of|to|in|on|with|about|that|so|describing|explaining) .*)?$",
                @"\b(links?|search|automatically|when|each|every new|on (release|merge|commit)|page|site|component|layout|generator|xml docs?|doc comments?|comments|viewer|button|tab|endpoint returns|parser|importer|crash\w*|upload|support|in-app|interactive|inline|offline|embedded|searchable|overlay|scaffold\w*|generated|on (first|login|open|load|startup)|with (a model|ai|an llm|captains?|parameters|variables|inputs|placeholders|approvals?))\b|^(add|edit|update|create|extend) (guides|tutorials|runbooks|manuals)\b|" + Surface) { Also = WritesDocument },
            new WorkRule("document.write", WorkKindEnum.Clear, DutyEnum.Document, "The mission only writes documentation.",
                @"^document (the |how |our |all |every |what |which )\S.*$",
                @"\b(automatically|when|each|every|on (release|merge|commit)|page|component|parser|importer|crash\w*|upload|in (the |a |an )?([\w-]+ )?(database|records?|logs?|store|table|event))\b"),
            new WorkRule("security.review", WorkKindEnum.Clear, DutyEnum.SecurityReview, "The mission asks for a security review.",
                @"^(scan|check) (the |our |whole )*(code|codebase|repository|repo|source|dependencies)( code)? for (security|vulnerabilit|secrets)|^(review|audit|assess|inspect) .*\b(for (security|vulnerabilit\w+|injection|secrets)|security( (defects|issues|holes|problems|posture|risks))?|vulnerabilit\w+)\b.*$|^(do|perform|conduct|carry out|run) (a |an |the )?([\w-]+ )?security (review|audit|assessment)\b.*$|^security (review|audit|assessment)( (of|for)\b.*)?$|^threat model\b.*$",
                _Recurring + @"|\b(page|tab|button|events?|logs?|logging)\b"),
            new WorkRule("usability.review", WorkKindEnum.Clear, DutyEnum.ReviewUsability, "The mission asks for a usability review.",
                @"^(review|audit|assess|evaluate) .*\b(usability|ux|accessibility|user experience)\b.*$|^(do|perform|conduct|carry out|run) (a |an |the )?([\w-]+ )?(usability|ux|accessibility) (review|audit|assessment)\b.*$|^(usability|ux|accessibility) (review|audit|assessment)( (of|for)\b.*)?$",
                _Recurring),
            new WorkRule("judge.review", WorkKindEnum.WarnOnly, DutyEnum.Judge, "The mission asks for a code review. A Judge stage reviews the work of the stage before it, and a mission on its own has none.",
                @"^review (the |this |that |our |my |a |all |open )*([\w-]+ )?(code|pull requests?|prs?|diff|changes?|commits?|branch|merge requests?|patch|implementation)\b.*$|^(do|perform|conduct|carry out) (a |the )?code review\b.*$|^code review( (of|for)\b.*)?$",
                _Screen + @"|\b(inline|side by side|automatically|each|every|page|screen|tab|button)\b"),
            new WorkRule("research.question", WorkKindEnum.Clear, DutyEnum.Research, "The mission asks a question that a report answers.",
                @"^research (which|what|how|whether|the|options|alternatives|our|possible|existing|available|ways|current|if)\b.*$|^(investigate|evaluate|find out) (which|what|whether|how many|how much)\b.*$|^compare (the |our |available |existing )*([\w-]+ ){0,3}(options|alternatives|libraries|vendors|providers|frameworks|pricing|approaches|tools)( (for|to|of) .*)?$",
                "^(investigate|evaluate|find out|research) (which|what|whether|how many|how much) (the |a |an )?" + _Entity + @"\b|\b(leaks?|by (name|value|id)|crash\w*|fails?|bugs?|broken|button|page|screen|regression)\b"),
            new WorkRule("triage.items", WorkKindEnum.Clear, DutyEnum.Triage, "The mission asks to sort items.",
                @"^triage (the |new |open |all |incoming |this |these |our |unassigned |customer |support )*([\w-]+ )?(issues?|bugs?|bug reports?|tickets?|items?|reports|alerts?|backlog|inbox|failures|feedback|requests?|findings)( .*)?$",
                _Recurring + "|" + Surface + @"|^triage \w+ by\b|\b(on arrival|page|screen|button|tab)\b")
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

            if (asked[0].Kind == WorkKindEnum.Clear && Clauses(fromTitle ? text : brief.Sentences[0]).Any(c => _ShowsInProduct.IsMatch(c) || _StoresInProduct.IsMatch(c))) return null;

            DutyEnum? target = asked.Any(r => r.Reviewed) || paths.Operations ? null : asked[0].Kind == WorkKindEnum.Build && paths.Documents ? DutyEnum.Document : asked[0].Duty;
            // Owned paths that hold only operations files or documents already say what a title such as "Raise the memory limit" changes.
            bool settled = asked[0].Kind == WorkKindEnum.Build && (paths.Operations || paths.Documents);
            List<WorkRule> steps = Steps(brief, target, settled ? WorkChange.NamesCode : WorkChange.IsCode);
            if (asked[0].Duty == DutyEnum.Operate && brief.Sentences.Any(s => !_Verb.IsMatch(s) && _Behaves.IsMatch(s))) return null;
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
            if (work.Kind == WorkKindEnum.Clear && Describes(brief, target)) return null;
            if (work.Duty == DutyEnum.Operate)
            {
                if (readOnly) return null;
                if (code) return change != null && asked.Count == 1 ? null : Mixed();
                if (change != null && !paths.None && !paths.Operations) return null;
                return WorkClassification.Of(work, change != null);
            }

            if (work.Duty == null) return WorkClassification.Of(work, false);
            if (code || steps.Any(s => IsOperation(s) && s.Id != "operate.script" && s.Id != "operate.files")) return null;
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
            if (_Question.IsMatch(text) && !_ProblemTitle.IsMatch(text)) return new List<WorkRule?> { Rule("research.question") };
            return RulesOf(Clauses(text));
        }

        private static List<string> Clauses(string text)
        {
            List<string> clauses = new List<string>();
            if (text.Length == 0) return clauses;
            int start = 0;
            foreach (Match boundary in _Boundary.Matches(text))
            {
                string rest = text.Substring(boundary.Index + boundary.Length);
                if (boundary.Index < start || !_Verb.IsMatch(rest)) continue;
                string clause = text.Substring(start, boundary.Index - start).Trim();
                start = boundary.Index + boundary.Length;
                // "Harbor: run install.sh" starts with a subject, not with an act.
                if (boundary.Value.TrimStart().StartsWith(':') && !_Verb.IsMatch(clause)) continue;
                clauses.Add(clause);
            }

            clauses.Add(text.Substring(start).Trim());
            return clauses;
        }

        // A last act without an object, as in "Review the login and fix", is about the object before it.
        private static List<WorkRule?> RulesOf(List<string> clauses)
        {
            List<WorkRule?> rules = clauses.Select(RuleOf).ToList();
            if (clauses.Count > 1 && _LoneBuildVerb.IsMatch(clauses[^1])) rules[^1] = _Build;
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

        // Whether the document is what is written: "Fix a typo in the README", but not "Add support for release notes".
        private static bool WritesDocument(string clause)
        {
            string before = clause.Substring(0, _FirstDocument.Match(clause).Index);
            return !_Preposition.IsMatch(before) || _PartOf.IsMatch(before);
        }

        // The acts the brief asks for in so many words: operations, and changes that name code. Each clause counts for itself, so a
        // sentence that changes code and also adds a test holds both.
        private static List<WorkRule> Steps(WorkBrief brief, DutyEnum? target, Func<string, DutyEnum?, bool> changes)
        {
            List<WorkRule> steps = new List<WorkRule>();
            foreach (string sentence in brief.Sentences)
            {
                bool act = _Verb.IsMatch(sentence);
                List<string> clauses = Clauses(sentence);
                string within = clauses.Count > 1 && _Within.IsMatch(clauses[0]) ? " " + clauses[0] : String.Empty;
                List<string> asked = clauses.Select(c => _Obliged.Replace(c, String.Empty)).ToList();
                List<WorkRule?> rules = RulesOf(asked);
                for (int i = 0; i < asked.Count; i++)
                {
                    // "Fix errors in the parser" looks like a name, but in a brief it is an act, and so is "Show a spinner". A patch
                    // is a step of operations work only, and "Apply the fixes" takes a review into the software.
                    bool changed = (_BuildVerb.IsMatch(asked[i]) && !_Ensures.IsMatch(asked[i])) || (target != DutyEnum.Operate && _Patches.IsMatch(asked[i])) || WorkChange.TakesIn(asked[i], target);
                    WorkRule? rule = changed && (rules[i] == null || rules[i]!.Kind == WorkKindEnum.Neutral) ? _Build : rules[i];
                    if (rule == null) continue;
                    if (rule.Kind != WorkKindEnum.Build ? act : asked[i].IndexOf(' ') < 0 || changes(asked[i] + within, target)) steps.Add(rule);
                }
            }

            return steps;
        }

        // Whether the brief says how the software behaves. Such a brief describes a feature, whatever the title sounds like.
        private static bool Describes(WorkBrief brief, DutyEnum? target)
        {
            foreach (string sentence in brief.Sentences)
            {
                List<string> clauses = Clauses(sentence);
                foreach (string read in clauses)
                {
                    if (_ShowsInProduct.IsMatch(read) || _GivesProduct.IsMatch(read)) return true;
                    if (clauses.Count > 1 && _Within.IsMatch(read)) continue;
                    if (target == DutyEnum.Operate && _Shows.IsMatch(read) && WorkChange.IsCode(read, target)) return true;
                    bool ensures = _Ensures.IsMatch(read);
                    if (!ensures && _Verb.IsMatch(_Obliged.Replace(read, String.Empty))) continue;
                    if (WorkChange.Describes(ensures ? _Ensures.Replace(read, String.Empty) : read, target)) return true;
                }
            }

            return false;
        }

        #endregion
    }
}
