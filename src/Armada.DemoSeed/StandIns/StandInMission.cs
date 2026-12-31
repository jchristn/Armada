namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.DemoSeed.Organization;

    /// <summary>
    /// Plays one stage of a mission: it does what the duty asks and submits the result.
    /// </summary>
    public sealed class StandInMission
    {
        private static readonly Regex _Title = new Regex(@"^- \*\*Title:\*\* (.+)$", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _Owned = new Regex(@"(?:src|api|docs|jobs)/[A-Za-z0-9_./-]+\.(?:js|ts|md|css|txt)", RegexOptions.Compiled);
        private static readonly Regex _Script = new Regex(@"\./publish-\d+\.sh", RegexOptions.Compiled);
        private static readonly Regex _Intent = new Regex(@"pin_[A-Za-z0-9_]+", RegexOptions.Compiled);
        private static readonly Regex _Proposed = new Regex(@"Proposed: ([0-9.]+)\. ", RegexOptions.Compiled);

        private static readonly Regex _Published = new Regex(@"^Publish ([0-9][0-9A-Za-z.\-]*) of ", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _Update = new Regex(@"Update this repository to version ([0-9.]+) of what", RegexOptions.Compiled);
        private static readonly Regex _Used = new Regex("Include=\"Larkspur.DesignKit\" Version=\"[^\"]+\"", RegexOptions.Compiled);
        private static readonly Regex _Short = new Regex(@"Mission: (.+?) Branch: ", RegexOptions.Compiled);
        private static readonly Regex _Role = new Regex(@"You are an Armada (architect|product manager|test engineer|linter|judge|usability engineer|[Dd]ev[Oo]ps engineer|security engineer|technical writer|worker) agent", RegexOptions.Compiled);
        private static readonly Regex _Tool = new Regex(@"armada_submit_(plan|verdict|result|triage|release|report)\b", RegexOptions.Compiled);

        private readonly string _Prompt;
        private readonly string _Instructions;
        private readonly StandInTools _Tools;
        private readonly StandInVoice _Voice;

        /// <summary>
        /// Create the player.
        /// </summary>
        /// <param name="prompt">Prompt.</param>
        /// <param name="tools">Tools.</param>
        /// <param name="voice">Voice.</param>
        public StandInMission(string prompt, StandInTools tools, StandInVoice voice)
        {
            _Prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
            _Instructions = prompt + String.Concat(new[] { "CLAUDE.md", "AGENTS.override.md", "AGENTS.md", "GEMINI.md", "MUX.md" }.Where(File.Exists).Select(f => "\n" + File.ReadAllText(f)));
            _Tools = tools ?? throw new ArgumentNullException(nameof(tools));
            _Voice = voice ?? throw new ArgumentNullException(nameof(voice));
        }

        /// <summary>
        /// Play the stage.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task PlayAsync()
        {
            // Long enough to watch the stages go by.
            await Task.Delay(3000).ConfigureAwait(false);
            DutyEnum duty = Duty();
            switch (duty)
            {
                case DutyEnum.Plan: await PlanAsync().ConfigureAwait(false); break;
                case DutyEnum.Judge: await JudgeAsync().ConfigureAwait(false); break;
                case DutyEnum.Triage:
                    await SubmitAsync("armada_submit_triage", new { summary = Title() + ": it stops customers, and nobody reported it before.", classification = "bug", priority = "high", duplicates = Array.Empty<string>(), routing = new { decision = "route", target = "Engineering Director", reason = "It is clear and small." } }).ConfigureAwait(false);
                    break;
                case DutyEnum.Research:
                    await SubmitAsync("armada_submit_report", new { summary = "Read the repository; the answer is in the report.", body = "# " + Title() + "\n\nA stand-in wrote this. A real captain would have looked it up.", sources = new[] { new { title = "README", url = "https://github.com/example/storefront" } }, confidence = "Low" }).ConfigureAwait(false);
                    break;
                case DutyEnum.Release: await ReleaseAsync().ConfigureAwait(false); break;
                case DutyEnum.Build: await BuildAsync().ConfigureAwait(false); break;
                case DutyEnum.Test: await TestAsync().ConfigureAwait(false); break;
                case DutyEnum.Specify: case DutyEnum.Lint: case DutyEnum.Operate: case DutyEnum.SecurityReview: case DutyEnum.Document: await ReportAsync(duty, "Done: " + Title() + ".").ConfigureAwait(false); break;
                case DutyEnum.ReviewUsability:
                    foreach (string section in DutyCatalog.For(duty).RequiredSections) _Voice.Say("## " + section + "\n" + Sentence(section));
                    break;
                default: _Voice.Say("Nothing new to remember."); break;
            }

            _Voice.Say("[ARMADA:RESULT] COMPLETE");
        }

        // A CLI is told its duty in words only: in the prompt, and in the file of instructions that its worktree holds.
        private DutyEnum Duty()
        {
            if (Enum.TryParse(Environment.GetEnvironmentVariable("ARMADA_SUBMIT_DUTY"), true, out DutyEnum named)) return named;
            string role = _Role.Match(_Instructions) is Match found && found.Success ? found.Groups[1].Value : "";
            switch (role)
            {
                case "architect": return DutyEnum.Plan;
                case "product manager": return DutyEnum.Specify;
                case "test engineer": return DutyEnum.Test;
                case "linter": return DutyEnum.Lint;
                case "judge": return DutyEnum.Judge;
                case "usability engineer": return DutyEnum.ReviewUsability;
                case "DevOps engineer": case "devops engineer": return DutyEnum.Operate;
                case "security engineer": return DutyEnum.SecurityReview;
                case "technical writer": return DutyEnum.Document;
                default: break;
            }

            // A mission without an employee names no tool: it is plain work.
            Match tool = _Tool.Match(_Instructions);
            return tool.Success ? tool.Groups[1].Value switch
            {
                "triage" => DutyEnum.Triage, "release" => DutyEnum.Release, "report" => DutyEnum.Research, "verdict" => DutyEnum.Judge, "plan" => DutyEnum.Plan, _ => DutyEnum.Build
            } : role == "worker" ? DutyEnum.Build : DutyEnum.Record;
        }

        private async Task PlanAsync()
        {
            string file = FileFor(Title());
            await SubmitAsync("armada_submit_plan", new
            {
                contractVersion = 5, requirements = new[] { "REQ-1" }, decisions = new[] { "Change " + file + " and nothing else." },
                missions = new[]
                {
                    new
                    {
                        title = Title(), description = "Outcome: " + Title() + ". Components: " + file + ". Approach: the smallest change that a customer notices. Scope exclusions: everything else. Invariants: what works today still works. Uncertainties: none.",
                        kind = "implementation", parent = (int?)null, ownedPaths = new[] { file }, readsPaths = Array.Empty<string>(), waitForOtherMissions = false, employee = "Senior Engineer", decisionIndexes = new[] { 1 }, validationCommands = new[] { "git status" },
                        acceptanceCriteria = new[] { new { id = "AC-1", requirementIds = new[] { "REQ-1" }, decisionIndexes = new[] { 1 }, scenario = "A customer does what the request describes", expected = "It works, and the message is kind", verification = file, negativeCases = new[] { "Everything else behaves as before" } } }
                    }
                }
            }).ConfigureAwait(false);
        }

        private async Task BuildAsync()
        {
            Match update = _Update.Match(_Instructions);
            if (update.Success && File.Exists(DemoRepositories.StylesManifest))
            {
                string now = File.ReadAllText(DemoRepositories.StylesManifest);
                Change(DemoRepositories.StylesManifest, _Used.Replace(now, "Include=\"Larkspur.DesignKit\" Version=\"" + update.Groups[1].Value + "\""));
                await SubmitAsync("armada_submit_result", new { status = "complete", summary = "Uses Larkspur.DesignKit " + update.Groups[1].Value + " now." }).ConfigureAwait(false);
                return;
            }

            string file = _Owned.Matches(_Instructions).Select(m => m.Value).LastOrDefault(v => v == "src/checkout.js" || v.StartsWith("docs/changes/", StringComparison.Ordinal)) ?? FileFor(Title());
            Change(file, file == "src/checkout.js"
                ? "import { cart, total } from './cart.js';\n\nexport function open() {\n  if (cart.length === 0) return { message: 'Your cart is empty. Choose something first.' };\n  return { items: cart, total: total(), first: cart[0].name };\n}\n"
                : "# " + Title() + "\n\nA stand-in captain wrote this file. A real one would have changed the code.\n");
            await SubmitAsync("armada_submit_result", new { status = "complete", summary = "Changed " + file + "." }).ConfigureAwait(false);
        }

        private async Task TestAsync()
        {
            Change("tests/" + Slug(Title()) + ".txt", "What the request describes: passes\nEverything else: passes\n");
            await ReportAsync(DutyEnum.Test, "Two cases, both pass.").ConfigureAwait(false);
        }

        private async Task JudgeAsync()
        {
            string changed = Git("show", "--name-only", "--pretty=format:", "HEAD").Trim();
            string file = changed.Length == 0 ? "README.md" : changed.Split('\n')[0];
            await SubmitAsync("armada_submit_verdict", new
            {
                verdict = "PASS", correctness = "Read " + file + " and compared it with the request: it does what was asked.", blastRadius = "The change touches " + file + ", and nothing that reads it behaves differently.",
                sourceFidelity = "The request asks for this one change. The diff holds it and nothing that was not asked for.", evidence = new { checksRun = new[] { "git show --stat" }, inspectedFiles = new[] { file } }
            }).ConfigureAwait(false);
        }

        // A release is prepared and published by one employee: first it checks the version, later it runs what Armada wrote for it.
        private async Task ReleaseAsync()
        {
            if (_Instructions.Contains("Check the proposed version", StringComparison.Ordinal))
            {
                string version = _Proposed.Match(_Instructions).Groups[1].Value;
                await SubmitAsync("armada_submit_release", new { version, versionReason = "New features, and nothing that breaks who uses the package.", notes = "- A button can be wide.\n- The focus ring is easier to see.", summary = "The version fits the changes.", artifacts = Array.Empty<object>(), evidence = Array.Empty<string>() }).ConfigureAwait(false);
                return;
            }

            List<string> evidence = new List<string>();
            foreach (string script in _Script.Matches(_Instructions).Select(m => m.Value).Distinct())
            {
                // Only the commands of the release run here, and each is asked for.
                await _Tools.CallAsync("cli_permission_prompt", new { tool_name = "Bash", input = new { command = script } }).ConfigureAwait(false);
                evidence.Add(Run("/bin/sh", script));
            }

            if (_Instructions.Contains("publish_package", StringComparison.Ordinal))
            {
                foreach (string intent in _Intent.Matches(_Instructions).Select(m => m.Value).Distinct())
                    evidence.Add(Armada.Runtimes.Mcp.McpToolClient.RenderResultText(await _Tools.CallAsync("publish_package", new { intentId = intent }).ConfigureAwait(false)));
            }

            await SubmitAsync("armada_submit_release", new { version = _Published.Match(_Instructions).Groups[1].Value, artifacts = Array.Empty<object>(), evidence, summary = "Ran the commands of the release." }).ConfigureAwait(false);
        }

        private Task ReportAsync(DutyEnum duty, string summary)
        {
            return SubmitAsync("armada_submit_result", new { status = "complete", summary, sections = DutyCatalog.For(duty).RequiredSections.Select(s => new { heading = s, body = Sentence(s) }).ToArray() });
        }

        private async Task SubmitAsync(string tool, object arguments)
        {
            string answer = Armada.Runtimes.Mcp.McpToolClient.RenderResultText(await _Tools.CallAsync(tool, arguments).ConfigureAwait(false));
            if (answer.Contains("\"accepted\":false", StringComparison.Ordinal)) throw new InvalidOperationException(tool + " was not accepted: " + answer);
            // What a person reads about the stage later.
            System.Text.Json.Nodes.JsonNode? given = System.Text.Json.JsonSerializer.SerializeToNode(arguments);
            _Voice.Say((string?)(given?["summary"] ?? given?["correctness"]) ?? "One slice, for the Senior Engineer.");
        }

        private static string Sentence(string section)
        {
            return section switch
            {
                "Product Vision" => "A customer always learns what to do next.",
                "Use Cases" => "Somebody does what the request describes, and then changes their mind.",
                "Experience Requirements" => "REQ-1: the message says what happened and what to do.",
                "Validation" => "Do what the request describes, once with and once without anything in the cart.",
                "Usability" => "The message says what happened and what to do next.",
                "Consistency" => "It reads like the other messages of the shop.",
                "Edge Cases" => "The same thing in a second window shows the same message.",
                "Coverage Added" => "What the request describes, and that everything else still works.",
                "Negative Paths" => "An empty cart does not open the checkout.",
                "Code Style" => "As the skill Code style says.",
                "Code Correctness" => "The check reads the cart once.",
                "Documentation" => "Nothing to add.",
                _ => "None."
            };
        }

        private void Change(string file, string content)
        {
            string path = Path.Combine(Directory.GetCurrentDirectory(), file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, File.Exists(path) && File.ReadAllText(path) == content ? content + "\n" : content);
            Git("add", "-A", "--", file);
            Git("-c", "user.name=Stand-in captain", "-c", "user.email=stand-in@example.com", "-c", "commit.gpgsign=false", "commit", "-m", Title());
        }

        private string Title()
        {
            Match found = _Title.Match(_Instructions);
            if (!found.Success) found = _Short.Match(_Prompt);
            // A stage of a pipeline is called after whoever does it: "[Engineer] The change".
            return found.Success ? Regex.Replace(found.Groups[1].Value.Trim(), @"^\[[^\]]+\]\s*", "") : "The change";
        }

        private static string FileFor(string title)
        {
            return title.Contains("cart is empty", StringComparison.OrdinalIgnoreCase) || title.Contains("empty cart", StringComparison.OrdinalIgnoreCase) ? "src/checkout.js" : "docs/changes/" + Slug(title) + ".md";
        }

        private static string Slug(string text)
        {
            string slug = Regex.Replace(text.ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
            return slug.Length > 48 ? slug.Substring(0, 48).Trim('-') : slug;
        }

        private static string Git(params string[] arguments)
        {
            return Run("git", arguments);
        }

        private static string Run(string command, params string[] arguments)
        {
            ProcessStartInfo start = new ProcessStartInfo(command) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string argument in arguments) start.ArgumentList.Add(argument);
            using Process process = Process.Start(start) ?? throw new InvalidOperationException(command + " did not start.");
            Task<string> error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException(command + " " + String.Join(" ", arguments) + " failed: " + error.Result.Trim());
            return output;
        }
    }
}
