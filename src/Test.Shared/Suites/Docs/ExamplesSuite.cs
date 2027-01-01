namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Test.Shared.Infrastructure.Docs;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The examples of the documents work (AG-12.12): commands exist with the options they use, requests name a route and are
    /// answered by a throwaway Admiral, JSON parses and names what exists, and the programs of SDKS.md run. What cannot run
    /// here is listed with its reason.
    /// </summary>
    public sealed class ExamplesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.Examples";

        private static readonly string[] _OldRelease = { "v0.", "v1.", "coming to 1.", "coming from 1.", "coming from 0.", "Before (v", "After (v" };

        // Headings of 1.x under which a page tells how it was, with the page.
        private static readonly IReadOnlyDictionary<string, string> _OldCommands = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["docs/MERGING.md"] = "go",
            ["docs/UPGRADING.md"] = ""
        };

        // Commands that only read, so they are run against the throwaway Admiral.
        private static readonly HashSet<string> _Reads = new HashSet<string>(StringComparer.Ordinal) { "list", "show", "tree", "revisions", "failure", "reveals", "runs", "inbox", "whoami", "usage", "priorities", "ladder", "gaps", "retention", "objects", "recovery-stats", "timeline", "directory", "tasks", "stage-time", "status" };

        // Read commands that are not run.
        private static readonly IReadOnlyDictionary<string, string> _ReadsSkipped = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["profile"] = "reads the profiles of this computer, not the Admiral",
            ["mcp"] = "reads the configuration of this computer's agents",
            ["config"] = "reads the settings file of this computer"
        };

        // Requests that are not sent, by their route.
        private static readonly IReadOnlyDictionary<string, string> _RequestsSkipped = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/api/v1/server/"] = "stops or replaces the Admiral that answers",
            ["/api/v1/restore"] = "replaces the database that answers",
            ["/api/v1/authenticate"] = "signs in with a password that the page only stands in for",
            ["/api/v1/credentials/enroll"] = "needs a code that the Admiral had before it started"
        };

        private static readonly string? _Node = FindNode();

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Examples of the documents", new List<TestCaseDescriptor>
            {
                Case("commands_exist", "Every armada command in the documents exists and takes the options it is given", _ => CommandsExist()),
                Case("requests_exist", "Every curl example names a route of the Admiral", _ => RequestsExist()),
                Case("json_is_valid", "Every JSON example parses, and the tool arguments and settings it names exist", _ => Json()),
                Case("reads_run", "The armada commands that read run against an Admiral", CommandsRunAsync),
                Case("windows_paths", "An example path under /Users is sent as a full path of a Windows machine there, in a body and in a base64url parameter", _ => WindowsPaths()),
                Case("requests_run", "The curl examples are understood by an Admiral", RequestsRunAsync),
                Case("dotnet_program_runs", "The .NET program of SDKS.md is the one that is compiled here, and it runs", DotNetProgramAsync),
                new TestCaseDescriptor(SuiteId, "typescript_programs_run", "The TypeScript programs of SDKS.md and of the client's README run", TypeScriptProgramsAsync, new List<string> { TestTags.Positive },
                    skip: _Node == null, skipReason: "Node 22.18 or later is not installed")
            });
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, new List<string> { TestTags.Positive });
        }

        private static bool IsOld(DocExample example)
        {
            return _OldRelease.Any(o => example.Heading.Contains(o, StringComparison.Ordinal));
        }

        private static Task CommandsExist()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            List<DocCommand> commands = DocExamples.Commands(DocExamples.All(), "armada");
            AssertTrue(commands.Count > 1500, "the commands were found: " + commands.Count);
            List<string> problems = new List<string>();
            foreach (DocCommand command in commands.Where(c => !IsOld(c.Example)))
            {
                List<string> words = command.Words.Select(w => w.Trim('[', ']', '(', ')', ',')).Where(w => w.Length > 0).ToList();
                string? problem = CommandProblem(surface, words);
                if (problem == null || IsRemovedOnPurpose(command)) continue;
                problems.Add(command.Example.Place + ": " + problem + " in: " + command.Text);
            }

            AssertEqual("", String.Join("\n", problems), "commands of the documents that the CLI does not have");
            return Task.CompletedTask;
        }

        // A page about the upgrade names what is gone, and the removal list knows the name.
        private static bool IsRemovedOnPurpose(DocCommand command)
        {
            return _OldCommands.TryGetValue(command.Example.Page, out string? only) && (only.Length == 0 || command.Words.ElementAtOrDefault(1) == only);
        }

        private static ApiCliCommand? Find(ApiSurfaceDocument surface, List<string> words, out int used)
        {
            for (used = words.Count - 1; used > 0; used--)
            {
                string name = String.Join(" ", words.Skip(1).Take(used));
                ApiCliCommand? found = surface.Cli.FirstOrDefault(c => c.Command == name);
                if (found != null) return found;
            }

            return null;
        }

        private static string? CommandProblem(ApiSurfaceDocument surface, List<string> words)
        {
            ApiCliCommand? found = Find(surface, words, out int used);
            if (found == null)
            {
                string first = words.ElementAtOrDefault(1) ?? "";
                if (first.Length == 0 || first == "help" || first == "..." || first.StartsWith('-') || first.StartsWith('<')) return null;

                // The name of a group, alone or with what stands for any of its commands.
                List<string> group = words.Skip(1).TakeWhile(w => Regex.IsMatch(w, "^[a-z0-9-]+$") && !w.StartsWith('-')).ToList();
                bool known = surface.Cli.Any(c => c.Command.StartsWith(String.Join(" ", group) + " ", StringComparison.Ordinal));
                if (known) return null;
                string last = words[words.Count - 1];
                if (last.Contains('/', StringComparison.Ordinal))
                {
                    string before = String.Join(" ", words.Skip(1).Take(words.Count - 2));
                    string? missing = last.Split('/').FirstOrDefault(v => !surface.Cli.Any(c => c.Command == (before + " " + v).Trim()));
                    return missing == null ? null : "no command " + before + " " + missing;
                }

                return "no command " + String.Join(" ", words.Skip(1).Take(3));
            }

            foreach (string word in words.Skip(used + 1))
            {
                if (word == "--") break;
                foreach (string option in word.Split('/', '|').Where(o => Regex.IsMatch(o, "^(--[a-z]|-[a-z]$)")))
                {
                    string name = Regex.Split(option.TrimStart('-'), "[=,.:]")[0];
                    bool exists = option.StartsWith("--", StringComparison.Ordinal) ? name == "help" || found.Parameters.Any(p => p.Kind == "option" && p.Name == name) : name == "h" || found.Parameters.Any(p => p.Short == name);
                    if (!exists) return "no option " + option + " on " + found.Command;
                }
            }

            return null;
        }

        private static Task RequestsExist()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            List<DocCommand> commands = DocExamples.Commands(DocExamples.All(), "curl");
            AssertTrue(commands.Count > 100, "the requests were found: " + commands.Count);
            List<string> problems = new List<string>();
            foreach (DocCommand command in commands)
            {
                DocRequest? request = DocRequest.From(command);
                if (request == null || IsOld(command.Example) || !request.Path.StartsWith("/api/", StringComparison.Ordinal)) continue;
                if (request.Route(surface) == null) problems.Add(command.Example.Place + ": " + request.Method + " " + request.Path);
            }

            AssertEqual("", String.Join("\n", problems), "requests of the documents without a route");
            return Task.CompletedTask;
        }

        private static Task Json()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            HashSet<string> settings = new HashSet<string>(surface.Settings.Select(s => s.Key), StringComparer.OrdinalIgnoreCase);
            List<string> problems = new List<string>();
            foreach (DocExample example in DocExamples.All().Where(e => e.Language == "json" && !IsOld(e)))
            {
                // "..." and an ellipsis between values leave something out for the reader; such a text is no document.
                if (Regex.IsMatch(example.Text, "(^|[^\"\\w])(\\.\\.\\.|\\u2026)")) continue;
                string text = Regex.Replace(example.Text, @"\A(GET|POST|PUT|DELETE) \S+\n", "").Trim();
                try
                {
                    // Tool calls: each begins with a comment that names its tool.
                    if (Regex.IsMatch(text, @"\A// [a-z0-9_]+\n"))
                    {
                        foreach (string call in Regex.Split(text, @"^(?=// [a-z0-9_]+\n)", RegexOptions.Multiline).Where(c => c.Trim().Length > 0))
                            Arguments(surface, call.Substring(3).Split('\n')[0], Documents(call)[0] as JsonObject, example, problems);
                    }
                    else if (Regex.IsMatch(text, "\\A\"[^\"]+\"\\s*:")) Settings((JsonObject)JsonNode.Parse("{" + text + "}")!, settings, example, problems);
                    else Documents(text);
                }
                catch (JsonException ex)
                {
                    problems.Add(example.Place + ": " + ex.Message);
                }
            }

            AssertEqual("", String.Join("\n", problems), "JSON examples that do not parse or name what does not exist");
            return Task.CompletedTask;
        }

        private static List<JsonNode?> Documents(string text)
        {
            JsonDocumentOptions options = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
            try
            {
                return new List<JsonNode?> { JsonNode.Parse(text, null, options) };
            }
            catch (JsonException) when (text.Contains('\n', StringComparison.Ordinal))
            {
                // Frames of a socket, one in a line.
                List<string> lines = text.Split('\n').Where(l => l.Trim().Length > 0).ToList();
                if (!lines.All(l => l.StartsWith('{') && l.TrimEnd().EndsWith('}'))) throw;
                return lines.Select(l => JsonNode.Parse(l, null, options)).ToList();
            }
        }

        private static void Arguments(ApiSurfaceDocument surface, string name, JsonObject? sent, DocExample example, List<string> problems)
        {
            ApiMcpTool? tool = surface.Mcp.FirstOrDefault(t => t.Name == name);
            if (tool == null)
            {
                problems.Add(example.Place + ": no tool " + name);
                return;
            }

            if (sent == null) return;
            foreach (string argument in sent.Select(p => p.Key).Where(k => !tool.Arguments.Any(a => a.Name == k || a.Name.StartsWith(k + ".", StringComparison.Ordinal) || a.Name.StartsWith(k + "[", StringComparison.Ordinal))))
                problems.Add(example.Place + ": " + name + " has no argument " + argument);
            foreach (string argument in tool.Arguments.Where(a => a.Required && !a.Name.Contains('.', StringComparison.Ordinal) && !a.Name.Contains('[', StringComparison.Ordinal) && !sent.ContainsKey(a.Name)).Select(a => a.Name))
                problems.Add(example.Place + ": " + name + " needs the argument " + argument);
        }

        private static void Settings(JsonObject fragment, HashSet<string> settings, DocExample example, List<string> problems)
        {
            string name = fragment.First().Key;

            // The page says where the fragment goes, so it may be a group of any depth: the text before its name is tried for each.
            List<string> places = settings.Where(s => s.Equals(name, StringComparison.OrdinalIgnoreCase) || s.EndsWith("." + name, StringComparison.OrdinalIgnoreCase))
                .Select(s => s.Substring(0, s.Length - name.Length)).ToList();

            // A name that is no setting belongs to something else, such as an answer.
            if (places.Count == 0) return;
            List<List<string>> unknown = places.Select(place => Unknown(fragment, place, settings)).OrderBy(u => u.Count).ToList();
            problems.AddRange(unknown[0].Select(key => example.Place + ": no setting " + key));
        }

        private static List<string> Unknown(JsonObject group, string prefix, HashSet<string> settings)
        {
            List<string> unknown = new List<string>();
            foreach (KeyValuePair<string, JsonNode?> member in group)
            {
                string key = prefix + member.Key;
                if (!settings.Contains(key)) unknown.Add(key);
                else if (member.Value is JsonObject inner && settings.Any(s => s.StartsWith(key + ".", StringComparison.OrdinalIgnoreCase))) unknown.AddRange(Unknown(inner, key + ".", settings));
            }

            return unknown;
        }

        private async Task CommandsRunAsync(CancellationToken token)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            List<string> problems = new List<string>();
            HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
            foreach (DocCommand command in DocExamples.Commands(DocExamples.All(), "armada").Where(c => !IsOld(c.Example) && !IsRemovedOnPurpose(c)))
            {
                token.ThrowIfCancellationRequested();
                ApiCliCommand? found = Find(surface, command.Words, out int used);
                if (found == null || !_Reads.Contains(found.Command.Split(' ').Last()) || _ReadsSkipped.ContainsKey(found.Command.Split(' ')[0])) continue;

                // A synopsis shows what may be given, not a command to run. The others read another server, or write a file here.
                if (command.Words.Any(w => w.StartsWith('[') || w.Contains('/') && w.StartsWith('-') || w == "..." || w == "--profile" || w == "--csv" || w.StartsWith("https://", StringComparison.Ordinal)) || !done.Add(command.Text)) continue;
                int missing = found.Parameters.Count(p => p.Kind == "argument" && p.Required) - command.Words.Skip(used + 1).TakeWhile(w => !w.StartsWith('-')).Count();

                // Written in the text, `armada x show` names the command; in a block it is something to run.
                if (missing > 0 && command.Example.Language.Length == 0) continue;
                HelmCliRun run = await HelmCliHarness.RunHandledAsync(command.Words.Skip(1).Where(w => !w.StartsWith("--server", StringComparison.Ordinal)).Concat(new[] { "--server", server.BaseUrl, "--token", server.AdminToken }).ToArray()).ConfigureAwait(false);
                string said = (run.StandardError + " " + run.Output).ReplaceLineEndings(" ");
                if (run.ExitCode != 0 && !Regex.IsMatch(said, "not found|no such|No .* (with|named|matches|yet)|does not exist", RegexOptions.IgnoreCase))
                    problems.Add(command.Example.Place + ": " + command.Text + " -> " + said.Substring(0, Math.Min(300, said.Length)));
            }

            AssertTrue(done.Count > 100, "the commands were run: " + done.Count);
            AssertEqual("", String.Join("\n", problems), "commands of the documents that fail");
        }

        private static Task WindowsPaths()
        {
            List<DocRequest> requests = DocExamples.Commands(DocExamples.All(), "curl").Select(DocRequest.From).Where(r => r != null && r.Path.StartsWith("/api/v1/vessels/import/", StringComparison.Ordinal)).Select(r => r!).ToList();
            foreach (DocRequest request in requests) request.UseWindowsPaths();
            AssertContains("browse?path=" + Convert.ToBase64String(Encoding.UTF8.GetBytes("C:/Users/alex/Code")).TrimEnd('='), String.Join("\n", requests.Select(r => r.PathAndQuery)));
            AssertContains("\"C:/Users/alex/Code\"", String.Join("\n", requests.Select(r => r.Body)));
            AssertFalse(requests.Any(r => r.Body?.Contains("\"/Users/", StringComparison.Ordinal) == true), "no path without a drive is left");
            return Task.CompletedTask;
        }

        private async Task RequestsRunAsync(CancellationToken token)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            Fleet fleet = await server.Server.Database.Fleets.CreateAsync(new Fleet { Name = "Examples", TenantId = "default" }, token).ConfigureAwait(false);
            List<string> problems = new List<string>();
            int sent = 0;
            foreach (DocCommand command in DocExamples.Commands(DocExamples.All(), "curl").Where(c => !IsOld(c.Example)))
            {
                DocRequest? request = DocRequest.From(command);
                if (request == null || !request.Path.StartsWith("/api/", StringComparison.Ordinal) || _RequestsSkipped.Keys.Any(k => request.Path.StartsWith(k, StringComparison.Ordinal))) continue;

                // The body is in a file or comes from the command before.
                if (request.Body != null && (request.Body.StartsWith('@') || request.IsForm)) continue;

                // The Admiral starts the runtime's CLI to check a model by name.
                if (request.Path == "/api/v1/captains" && request.Body?.Contains("\"Model\"", StringComparison.Ordinal) == true) continue;
                if (request.Body != null) request.Body = Regex.Replace(request.Body, "flt_\\w+", fleet.Id);
                if (OperatingSystem.IsWindows()) request.UseWindowsPaths();
                using HttpRequestMessage message = new HttpRequestMessage(new HttpMethod(request.Method), server.BaseUrl + request.PathAndQuery);
                if (request.Body != null) message.Content = new StringContent(request.Body, Encoding.UTF8, "application/json");
                sent++;
                HttpResponseMessage answer;
                try
                {
                    answer = await server.AuthClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                }
                catch (TaskCanceledException)
                {
                    problems.Add(command.Example.Place + ": " + request.Method + " " + request.PathAndQuery + " -> no answer");
                    continue;
                }

                using HttpResponseMessage disposed = answer;
                int status = (int)answer.StatusCode;

                // 404 and 409 answer about the record, whose id is an example; 403 and 422 about the person or the state.
                if (status < 400 || status == 404 || status == 409 || status == 403 || status == 422) continue;
                string said = await answer.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                if (status == 400 && said.Contains("was not found", StringComparison.Ordinal)) continue;
                problems.Add(command.Example.Place + ": " + request.Method + " " + request.PathAndQuery + " -> " + status + " " + said.Substring(0, Math.Min(300, said.Length)));
            }

            AssertTrue(sent > 60, "the requests were sent: " + sent);
            AssertEqual("", String.Join("\n", problems), "requests of the documents that the Admiral does not accept");
        }

        private async Task DotNetProgramAsync(CancellationToken token)
        {
            string root = DashboardSource.RepoRoot();
            string source = (await File.ReadAllTextAsync(Path.Combine(root, "src", "Test.Shared", "Infrastructure", "Docs", "SdkSample.cs"), token).ConfigureAwait(false)).Replace("\r\n", "\n");
            string compiled = String.Join("\n", source.Split("// <sample>\n")[1].Split("// </sample>")[0].Split('\n').Select(l => l.Length > 12 ? l.Substring(12) : l.Trim())).Trim();
            AssertContains(compiled, Programs("docs/SDKS.md", "csharp").Single(), "the program of the page is the one in SdkSample.cs");
            E2EServerFixture server = await WithVesselAsync(token).ConfigureAwait(false);
            List<string> said = new List<string>();
            await SdkSample.RunAsync(server.BaseUrl, server.AdminToken, said.Add).ConfigureAwait(false);
            AssertContains("missions are complete", String.Join("\n", said));
            AssertContains("A person has to do this", String.Join("\n", said));
        }

        private async Task TypeScriptProgramsAsync(CancellationToken token)
        {
            E2EServerFixture server = await WithVesselAsync(token).ConfigureAwait(false);
            string page = String.Join("\n", Programs("docs/SDKS.md", "ts"));
            AssertContains("A person has to do this", await RunNodeAsync(page, server, token).ConfigureAwait(false));

            // The examples of the README in the order of the page, up to the ones that are a fragment of an application.
            string readme = String.Join("\n", Programs("sdk/typescript/README.md", "ts").Take(3));
            AssertContains("Docs engineer is one of", await RunNodeAsync(readme, server, token).ConfigureAwait(false));
        }

        private static List<string> Programs(string page, string language)
        {
            return DocExamples.All().Where(e => e.Page == page && e.Language == language).Select(e => e.Text).ToList();
        }

        private async Task<E2EServerFixture> WithVesselAsync(CancellationToken token)
        {
            E2EServerFixture server = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            if (await server.Server.Database.Vessels.ReadByNameAsync("sdk-sample", token).ConfigureAwait(false) == null)
                await server.Server.Database.Vessels.CreateAsync(new Vessel { Name = "sdk-sample", TenantId = "default", RepoUrl = "https://example.invalid/sample.git" }, token).ConfigureAwait(false);
            return server;
        }

        private static string? FindNode()
        {
            foreach (string folder in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Where(f => f.Length > 0))
            {
                string node = Path.Combine(folder, OperatingSystem.IsWindows() ? "node.exe" : "node");
                if (!File.Exists(node)) continue;

                // 22.18 is the first release that runs TypeScript without an option.
                using Process? process = Process.Start(new ProcessStartInfo(node, "--version") { RedirectStandardOutput = true });
                string version = process?.StandardOutput.ReadToEnd().Trim().TrimStart('v') ?? "";
                process?.WaitForExit();
                return Version.TryParse(version, out Version? found) && found >= new Version(22, 18) ? node : null;
            }

            return null;
        }

        private static async Task<string> RunNodeAsync(string program, E2EServerFixture server, CancellationToken token)
        {
            // Beside the package, so that it finds the package by its name; the condition takes its source and not a build.
            string folder = Path.Combine(DashboardSource.RepoRoot(), "sdk", "typescript");
            string file = Path.Combine(folder, ".docs-example-" + Guid.NewGuid().ToString("N") + ".mts");
            await File.WriteAllTextAsync(file, program, token).ConfigureAwait(false);
            try
            {
                ProcessStartInfo start = new ProcessStartInfo(_Node!) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add("--conditions=armada-source");
                start.ArgumentList.Add(file);
                start.Environment["ARMADA_URL"] = server.BaseUrl;
                start.Environment["ARMADA_TOKEN"] = server.AdminToken;
                start.Environment["ARMADA_EMAIL"] = "admin@armada";
                start.Environment["ARMADA_PASSWORD"] = TestAdmin.Password;
                using Process process = Process.Start(start)!;
                Task<string> output = process.StandardOutput.ReadToEndAsync(token);
                Task<string> errors = process.StandardError.ReadToEndAsync(token);
                using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(60));
                try
                {
                    await process.WaitForExitAsync(limit.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    process.Kill(true);
                    throw;
                }

                AssertEqual(0, process.ExitCode, await errors.ConfigureAwait(false));
                return await output.ConfigureAwait(false);
            }
            finally
            {
                File.Delete(file);
            }
        }

        #endregion
    }
}
