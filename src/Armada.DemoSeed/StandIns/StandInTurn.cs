namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// Plays one turn of a conversation, or one wake of a standing order.
    /// </summary>
    public sealed class StandInTurn
    {
        private static readonly Regex _Self = new Regex(@"You are (.+?), .*\(emp_", RegexOptions.Compiled);
        private static readonly Regex _Issue = new Regex(@"Issue [^\s#]*#\d+(?: [a-z]+)?: (.+?)(?= \[/UNTRUSTED|\n|$)", RegexOptions.Compiled);
        private static readonly Regex _Work = new Regex(@"^(please )?(fix|build|change|add|make|write|implement|repair)\b", RegexOptions.Compiled);

        private static readonly Regex _Update = new Regex(@"^\s*Rewrite this status update .*?\nUpdate: (.+?)(?:\nWork: |$)", RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex _Ended = new Regex(@"^The [a-z]+ you assigned to (.+?) \(task .+?\) ended [A-Za-z]+[:.]?(.*)", RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex _Later = new Regex(@"\bagain in (\d{1,4}|a|an) (minute|hour|day)s?\b", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex _Note = new Regex(@"asked for once on .+?(?:Your note to yourself|The person who asked for it says):\n(.+?)\n\nDo what it says now", RegexOptions.Compiled | RegexOptions.Singleline);

        /// <summary>
        /// What a stand-in says when work is asked of an organization that has no repository yet.
        /// </summary>
        public const string NoRepositoryAnswer = "There is no repository in Armada yet, so there is nothing I can change. Add one under **Vessels** (or in the setup wizard), then ask me again. Until then I can answer questions, hire somebody and keep notes.";

        private readonly string _Prompt;
        private readonly StandInTools _Tools;
        private readonly StandInVoice _Voice;

        /// <summary>
        /// Create the player.
        /// </summary>
        /// <param name="prompt">Prompt.</param>
        /// <param name="tools">Tools.</param>
        /// <param name="voice">Voice.</param>
        public StandInTurn(string prompt, StandInTools tools, StandInVoice voice)
        {
            _Prompt = prompt ?? throw new ArgumentNullException(nameof(prompt));
            _Tools = tools ?? throw new ArgumentNullException(nameof(tools));
            _Voice = voice ?? throw new ArgumentNullException(nameof(voice));
        }

        /// <summary>
        /// Play the turn.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task PlayAsync()
        {
            await Task.Delay(1200).ConfigureAwait(false);
            Match update = _Update.Match(_Prompt);
            if (update.Success)
            {
                _Voice.Say(update.Groups[1].Value.Trim());
                return;
            }

            if (_Prompt.Contains("\nArmada: Work this conversation started has finished", StringComparison.Ordinal))
            {
                _Voice.Say(FinishedAnswer(_Prompt.Substring(Math.Max(0, _Prompt.LastIndexOf("has finished. Results:", StringComparison.Ordinal)))));
                return;
            }

            string me = _Self.Match(_Prompt) is Match found && found.Success ? found.Groups[1].Value : EmployeeSeedService.ExecutiveName;
            if (_Prompt.Contains("armada_submit_wake_outcome", StringComparison.Ordinal)) await WakeAsync().ConfigureAwait(false);
            else await AnswerAsync(me, Request()).ConfigureAwait(false);
        }

        /// <summary>
        /// What a stand-in says when the work a conversation started has finished, from the results Armada gave it.
        /// </summary>
        /// <param name="results">The results part of the prompt.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when results is null.</exception>
        public static string FinishedAnswer(string results)
        {
            ArgumentNullException.ThrowIfNull(results);
            if (results.Contains(": Failed (status", StringComparison.Ordinal)) return "It stopped before it was done. What happened is in the update above, and the failed mission is in Needs You.";
            // Armada writes "finished and not merged yet" for a stage whose landing waits for a person (formerly "work produced").
            if (results.Contains(": work produced", StringComparison.Ordinal) || results.Contains("not merged yet", StringComparison.Ordinal))
                return "The work is done and passed its checks. It lands when you approve it, here or in Needs You.";
            return "That work is done and landed. The update above says what changed and how long each part took.";
        }

        private async Task WakeAsync()
        {
            if (_Note.IsMatch(_Prompt))
            {
                await _Tools.CallAsync("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Looked again: nobody has started on it, and nothing else changed." }).ConfigureAwait(false);
                _Voice.Say("I looked again, as you asked: nobody has started on it, and nothing else changed. To have the team work on it, say **Fix issue 7 properly.**");
                return;
            }

            Match issue = _Issue.Match(_Prompt);
            if (_Prompt.Contains("Weekly brief", StringComparison.Ordinal) && !issue.Success)
            {
                await _Tools.CallAsync("file_report", new { kind = "Brief", health = "Healthy", audience = "Owner", title = "A quiet day in the shop", body = "**Nothing is broken.** Partial refunds are built and reviewed, and two questions about them wait for you.\n\nNext: the empty cart." }).ConfigureAwait(false);
                await OutcomeAsync("Acted", "Filed the brief.").ConfigureAwait(false);
                return;
            }

            if (!issue.Success)
            {
                await OutcomeAsync("Quiet", "No new issue, and nothing waits.").ConfigureAwait(false);
                return;
            }

            string title = issue.Groups[1].Value.Trim();
            string? storefront = await VesselAsync("storefront").ConfigureAwait(false);
            if (storefront == null)
            {
                await OutcomeAsync("Quiet", "An issue came in, but there is no repository to sort it for.").ConfigureAwait(false);
                return;
            }

            McpToolCallResult sent = await _Tools.CallAsync("create_mission", new { title = "Sort: " + title, description = "Sort this issue of the storefront: " + title, employee = "Triage Lead", duty = "Triage", workspaceKind = "None", vesselId = storefront }).ConfigureAwait(false);
            bool asks = McpToolClient.RenderResultText(sent).Contains("aap_", StringComparison.Ordinal);
            await OutcomeAsync("Acted", (asks ? "Asked whether the Triage Lead may sort the issue \"" : "The Triage Lead sorts the issue \"") + title + "\".").ConfigureAwait(false);
        }

        private async Task OutcomeAsync(string outcome, string summary)
        {
            await _Tools.CallAsync("armada_submit_wake_outcome", new { outcome, summary }).ConfigureAwait(false);
            _Voice.Say(summary);
        }

        private async Task AnswerAsync(string me, string request)
        {
            string asked = request.ToLowerInvariant();
            bool vp = me == "VP of Product";
            if (me == "Product Lead" && !_Prompt.Contains("\nUser: ", StringComparison.Ordinal))
            {
                // A question of an agent outside Armada: it comes in the inbox, not as something a person says.
                _Voice.Say("Version 2.4.0 of the design kit is ready and waits for a person to approve it. The newest one you can use today is 2.3.0.");
                return;
            }

            if (request.Contains("aap_", StringComparison.Ordinal))
            {
                // Armada tells what became of a proposal. The same is never asked for a second time.
                _Voice.Say(request.Contains("It ran successfully.", StringComparison.Ordinal)
                        ? request.Contains("Dispatch voyage", StringComparison.Ordinal) ? "Thank you. The work has started, and each step shows here." : "Thank you. It is done, and you see the result above."
                    : request.Contains("It failed:", StringComparison.Ordinal) ? "You agreed, but it did not work. The reason is above." : "Understood. I leave it as it is.");
                return;
            }

            Match later = _Later.Match(asked);
            if (later.Success)
            {
                await LookLaterAsync(request, later).ConfigureAwait(false);
                return;
            }

            Match ended = _Ended.Match(request);
            if (ended.Success)
            {
                _Voice.Say(ended.Groups[1].Value + " answers: " + ended.Groups[2].Value.Trim());
                return;
            }

            if (asked.Contains("issue 7", StringComparison.Ordinal) || asked.Contains("cart is empty", StringComparison.Ordinal))
            {
                await DispatchAsync("Empty cart", "The app closes when the cart is empty", "Opening the checkout with an empty cart closes the app. It should say that the cart is empty.", "FullPipeline", vp).ConfigureAwait(false);
            }
            else if (_Work.IsMatch(asked))
            {
                string title = request.Trim().TrimEnd('.', '!');
                title = Char.ToUpperInvariant(title[0]) + title.Substring(1, Math.Min(title.Length, 80) - 1);
                await DispatchAsync(title, title, request, "Reviewed", vp).ConfigureAwait(false);
            }
            else if (asked.Contains("hire", StringComparison.Ordinal))
            {
                McpToolCallResult hired = await _Tools.CallAsync("hire_employee", new { name = "Accessibility Tester", title = "Accessibility tester", duties = new[] { "ReviewUsability" }, instructions = "You use the shop with the keyboard and a screen reader only, and report what stops you.", reason = "Three issues this month came from people who shop with the keyboard." }).ConfigureAwait(false);
                Report(hired, "The Accessibility Tester starts today.", "I may hire people who build, test and judge. An Accessibility Tester is none of these, so I asked you: the proposal is below.");
            }
            else if (asked.Contains("remember", StringComparison.Ordinal))
            {
                string note = request.Substring(asked.IndexOf("remember", StringComparison.Ordinal) + "remember".Length).Trim(' ', ':', '.');
                note = note.StartsWith("that ", StringComparison.OrdinalIgnoreCase) ? note.Substring(5) : note;
                McpToolCallResult saved = await _Tools.CallAsync("create_memory", new { memoryScope = "Employee", key = "note-" + Guid.NewGuid().ToString("N").Substring(0, 8), summary = note.Length > 80 ? note.Substring(0, 80) : note, content = note }).ConfigureAwait(false);
                Report(saved, "I will remember: " + note + ".", "I asked you whether I may keep that. The proposal is below.");
            }
            else if (asked.Contains("no repository", StringComparison.Ordinal))
            {
                _Voice.Say(NoRepositoryAnswer);
            }
            else if (asked.Contains("small things", StringComparison.Ordinal) && vp)
            {
                McpToolCallResult given = await _Tools.CallAsync("assign_work", new { employee = "Engineering Director", kind = "Question", title = "Small things", instructions = "Have the small things done that wait in the backlog. Tell me who does what." }).ConfigureAwait(false);
                Report(given, "The Engineering Director has them and tells me who does what.", "I asked you whether I may hand that over.");
            }
            else if (me == "Engineering Director")
            {
                string? vessel = await VesselAsync("help-center").ConfigureAwait(false);
                if (vessel == null)
                {
                    _Voice.Say(NoRepositoryAnswer);
                    return;
                }

                McpToolCallResult given = await _Tools.CallAsync("assign_work", new { employee = "Docs Writer", kind = "Mission", title = "Help page about the empty cart", vesselId = vessel, instructions = "Write in docs/changes what an empty cart does." }).ConfigureAwait(false);
                Report(given, "The Docs Writer does the help page. The rest needs a decision of the product first.", "I asked whether I may hand that over.");
            }
            else
            {
                _Voice.Say("I am a stand-in for a model, so I understand only a few requests. Nothing I do costs tokens. Try one of these:\n\n- **Fix issue 7 properly.** The whole team works on it, and you decide whether it lands.\n- **Change the title of the page.** A small change with one review.\n- **Hire somebody for accessibility.** I have no authority for that, so you get a proposal.\n- **Have the small things done.** I hand work to a director, who hands it on.\n- **Look at issue 7 again in 2 minutes.** I wake by myself and tell you here.\n- **Remember that briefs are for Fridays.** I keep a note.\n\nTo talk to a real model, start the review environment with `--real-captains`.");
            }
        }

        private async Task DispatchAsync(string voyage, string title, string description, string pipeline, bool may)
        {
            string? vessel = await VesselAsync("storefront").ConfigureAwait(false);
            if (vessel == null)
            {
                _Voice.Say(NoRepositoryAnswer);
                return;
            }

            McpToolCallResult sent = await _Tools.CallAsync("dispatch", new { title = voyage, vesselId = vessel, pipeline, missions = new[] { new { title, description } } }).ConfigureAwait(false);
            Report(sent, "The team is on it" + (pipeline == "FullPipeline" ? ": specification, plan, build, usability, tests, lint and review" : ": one engineer and the Judge") + ". When it passed, you find it in Needs You and decide whether it lands.", may ? "I asked you whether I may start this." : "I prepared it. Approve the proposal below and the work starts.");
        }

        private void Report(McpToolCallResult result, string done, string proposed)
        {
            string answer = McpToolClient.RenderResultText(result);
            if (answer.Contains("aap_", StringComparison.Ordinal)) _Voice.Say(proposed);
            else _Voice.Say(result.IsError || answer.Contains("\"Error\"", StringComparison.Ordinal) ? "That did not work. Armada answered: " + answer : done);
        }

        /// <summary>
        /// The repository a request goes to: the one named, else the first one the organization has (an organization of its
        /// own has none of the seeded names), else none.
        /// </summary>
        /// <param name="vessels">Name and id of each repository, in the order Armada listed them.</param>
        /// <param name="wanted">Name of the seeded repository the request is for.</param>
        /// <returns>Id of the repository, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when vessels or wanted is null.</exception>
        public static string? ChooseRepository(IReadOnlyList<KeyValuePair<string, string>> vessels, string wanted)
        {
            ArgumentNullException.ThrowIfNull(vessels);
            ArgumentNullException.ThrowIfNull(wanted);
            foreach (KeyValuePair<string, string> vessel in vessels)
                if (String.Equals(vessel.Key, wanted, StringComparison.Ordinal)) return vessel.Value;
            return vessels.Count > 0 ? vessels[0].Value : null;
        }

        private async Task<string?> VesselAsync(string name)
        {
            string answer = McpToolClient.RenderResultText(await _Tools.CallAsync("enumerate", new { entityType = "vessels", maxResults = 50 }).ConfigureAwait(false));
            JsonArray? vessels = JsonNode.Parse(answer)?["Objects"]?.AsArray() ?? JsonNode.Parse(answer)?["objects"]?.AsArray();
            if (vessels == null) throw new InvalidOperationException("Armada did not list the repositories: " + answer);
            List<KeyValuePair<string, string>> found = new List<KeyValuePair<string, string>>();
            foreach (JsonNode? vessel in vessels)
                found.Add(new KeyValuePair<string, string>((string?)(vessel?["Name"] ?? vessel?["name"]) ?? "", (string?)(vessel?["Id"] ?? vessel?["id"]) ?? ""));
            return ChooseRepository(found, name);
        }

        // The last thing somebody said, a person or Armada for an employee, without what Armada adds after it. What was said
        // before it is answered already: to take that for the request again would hand out the same work without end.
        private async Task LookLaterAsync(string request, Match later)
        {
            int count = Int32.TryParse(later.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int given) ? given : 1;
            string unit = later.Groups[2].Value;
            McpToolCallResult set = await _Tools.CallAsync("schedule_wake", new { note = request, afterMinutes = count * (unit == "day" ? 1440 : unit == "hour" ? 60 : 1) }).ConfigureAwait(false);
            string answer = McpToolClient.RenderResultText(set);
            _Voice.Say(answer.Contains("wak_", StringComparison.Ordinal) ? "I look at it again in " + count + " " + unit + (count == 1 ? "" : "s") + " and tell you here what I find." : "I could not set that: " + answer);
        }

        private string Request()
        {
            int user = _Prompt.LastIndexOf("\nUser: ", StringComparison.Ordinal);
            int armada = _Prompt.LastIndexOf("\nArmada: ", StringComparison.Ordinal);
            int at = Math.Max(user, armada);
            if (at < 0) return _Prompt;
            string text = _Prompt.Substring(_Prompt.IndexOf(": ", at, StringComparison.Ordinal) + 2);
            int end = text.IndexOf("\n## ", StringComparison.Ordinal);
            text = (end < 0 ? text : text.Substring(0, end)).Trim();
            return text.Length == 0 ? "?" : text;
        }
    }
}
