namespace Test.Shared.Infrastructure.Scenarios
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The to-do app that the example product-development builds: its files, piece by piece, and whether it works. It needs
    /// Node.js with npm.
    /// </summary>
    public static class TodoApp
    {
        /// <summary>
        /// Name of the organization that builds it.
        /// </summary>
        public const string Organization = "product-development";

        private static readonly string[] _Pieces = { "work/1-accounts", "work/2-todos", "work/3-enter" };
        private static readonly TimeSpan _Patience = TimeSpan.FromSeconds(90);

        /// <summary>
        /// A skip reason when Node.js or npm is missing, else null.
        /// </summary>
        /// <returns>The reason, or null.</returns>
        public static string? SkipReason()
        {
            return Find("node") == null || Find("npm") == null ? "Node.js with npm is not on PATH (the finished to-do app runs on it)." : null;
        }

        /// <summary>
        /// Check that a repository holds the finished app and nothing else.
        /// </summary>
        /// <param name="folder">A clone of it.</param>
        public static void AssertFinished(string folder)
        {
            Dictionary<string, string> expected = OrganizationLibrary.Files(Organization, "start");
            foreach (string piece in _Pieces)
                foreach (string part in new[] { "/build", "/test" })
                    foreach (KeyValuePair<string, string> file in OrganizationLibrary.Files(Organization, piece + part)) expected[file.Key] = file.Value;
            List<string> held = Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/')).Where(f => !f.StartsWith(".git/", StringComparison.Ordinal)).ToList();
            AssertEqual(String.Join("\n", expected.Keys.Order(StringComparer.Ordinal)), String.Join("\n", held.Order(StringComparer.Ordinal)), "the files of the repository");
            foreach (KeyValuePair<string, string> file in expected) AssertEqual(file.Value, File.ReadAllText(Path.Combine(folder, file.Key)).Replace("\r\n", "\n"), file.Key);
        }

        /// <summary>
        /// Build the app piece by piece, run its tests after each, start it and use it as two people.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public static async Task CheckAsync(CancellationToken token = default)
        {
            string folder = TestTemp.NewDirectory("todo-app");
            foreach (string piece in _Pieces)
            {
                foreach (string part in new[] { "/build", "/test" })
                {
                    foreach (KeyValuePair<string, string> file in OrganizationLibrary.Files(Organization, piece + part))
                    {
                        string path = Path.Combine(folder, file.Key);
                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        await File.WriteAllTextAsync(path, file.Value, token).ConfigureAwait(false);
                    }
                }

                await TestAsync(folder, piece, token).ConfigureAwait(false);
            }

            using Process app = Process.Start(Command(folder, "start"))!;
            try
            {
                Task<string> errors = app.StandardError.ReadToEndAsync(token);
                using CancellationTokenSource patience = CancellationTokenSource.CreateLinkedTokenSource(token);
                patience.CancelAfter(_Patience);
                string? address = null;
                while (address == null)
                {
                    string? line = await app.StandardOutput.ReadLineAsync(patience.Token).ConfigureAwait(false);
                    if (line == null) throw new InvalidOperationException("npm start ended: " + await errors.ConfigureAwait(false));
                    if (Regex.Match(line, "^Open (http://127\\.0\\.0\\.1:[0-9]+)$") is Match found && found.Success) address = found.Groups[1].Value;
                }

                await UseAsync(new Uri(address), token).ConfigureAwait(false);
            }
            finally
            {
                app.Kill(true);
                await app.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }

        private static async Task TestAsync(string folder, string piece, CancellationToken token)
        {
            using Process tests = Process.Start(Command(folder, "test"))!;
            Task<string> errors = tests.StandardError.ReadToEndAsync(token);
            Task<string> output = tests.StandardOutput.ReadToEndAsync(token);
            using CancellationTokenSource patience = CancellationTokenSource.CreateLinkedTokenSource(token);
            patience.CancelAfter(_Patience);
            try
            {
                await tests.WaitForExitAsync(patience.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                tests.Kill(true);
                throw;
            }

            AssertEqual(0, tests.ExitCode, "npm test after " + piece + ":\n" + await output.ConfigureAwait(false) + await errors.ConfigureAwait(false));
        }

        private static async Task UseAsync(Uri address, CancellationToken token)
        {
            using HttpClient ann = new HttpClient { BaseAddress = address, Timeout = _Patience };
            using HttpClient ben = new HttpClient { BaseAddress = address, Timeout = _Patience };
            AssertContains("<title>To-do</title>", await ann.GetStringAsync("/", token).ConfigureAwait(false));
            await AskAsync(ann, HttpMethod.Post, "/api/accounts", "{\"email\":\"ann@example.com\",\"password\":\"correct horse\"}", HttpStatusCode.Created, token).ConfigureAwait(false);
            await AskAsync(ben, HttpMethod.Post, "/api/accounts", "{\"email\":\"ben@example.com\",\"password\":\"battery staple\"}", HttpStatusCode.Created, token).ConfigureAwait(false);

            string first = (string)(await AskAsync(ann, HttpMethod.Post, "/api/todos", "{\"text\":\"Buy milk\"}", HttpStatusCode.Created, token).ConfigureAwait(false))!["id"]!;
            string second = (string)(await AskAsync(ben, HttpMethod.Post, "/api/todos", "{\"text\":\"Call the plumber\"}", HttpStatusCode.Created, token).ConfigureAwait(false))!["id"]!;
            await AskAsync(ann, HttpMethod.Put, "/api/todos/" + first, "{\"text\":\"Buy bread\"}", HttpStatusCode.OK, token).ConfigureAwait(false);

            await AskAsync(ben, HttpMethod.Put, "/api/todos/" + first, "{\"text\":\"Mine\"}", HttpStatusCode.NotFound, token).ConfigureAwait(false);
            await AskAsync(ben, HttpMethod.Delete, "/api/todos/" + first, null, HttpStatusCode.NotFound, token).ConfigureAwait(false);
            await AskAsync(ann, HttpMethod.Put, "/api/todos/" + second, "{\"text\":\"Mine\"}", HttpStatusCode.NotFound, token).ConfigureAwait(false);
            await AskAsync(ann, HttpMethod.Delete, "/api/todos/" + second, null, HttpStatusCode.NotFound, token).ConfigureAwait(false);
            AssertEqual("Buy bread", await ListAsync(ann, token).ConfigureAwait(false), "the list of the first person");
            AssertEqual("Call the plumber", await ListAsync(ben, token).ConfigureAwait(false), "the list of the second person");

            await AskAsync(ann, HttpMethod.Delete, "/api/todos/" + first, null, HttpStatusCode.OK, token).ConfigureAwait(false);
            await AskAsync(ben, HttpMethod.Delete, "/api/todos/" + second, null, HttpStatusCode.OK, token).ConfigureAwait(false);
            AssertEqual("", await ListAsync(ann, token).ConfigureAwait(false) + await ListAsync(ben, token).ConfigureAwait(false), "both lists at the end");
        }

        private static async Task<string> ListAsync(HttpClient person, CancellationToken token)
        {
            JsonNode? todos = await AskAsync(person, HttpMethod.Get, "/api/todos", null, HttpStatusCode.OK, token).ConfigureAwait(false);
            return String.Join(", ", todos!.AsArray().Select(t => (string?)t!["text"]));
        }

        private static async Task<JsonNode?> AskAsync(HttpClient person, HttpMethod method, string path, string? body, HttpStatusCode expected, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, path);
            if (body != null) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await person.SendAsync(request, token).ConfigureAwait(false);
            string answer = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(expected, response.StatusCode, method + " " + path + ": " + answer);
            return JsonNode.Parse(answer);
        }

        private static string? Find(string command)
        {
            return HarborRuntimeDetector.ResolveOnPath(command, Environment.GetEnvironmentVariable("PATH"), OperatingSystem.IsWindows());
        }

        // npm keeps what it writes in a folder of the test and asks no server for a newer version.
        private static ProcessStartInfo Command(string folder, string script)
        {
            string npm = Find("npm")!;
            ProcessStartInfo start = OperatingSystem.IsWindows() ? new ProcessStartInfo("cmd.exe") : new ProcessStartInfo(npm);
            if (OperatingSystem.IsWindows())
            {
                start.ArgumentList.Add("/c");
                start.ArgumentList.Add(npm);
            }

            start.ArgumentList.Add(script);
            start.WorkingDirectory = folder;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            start.UseShellExecute = false;
            start.Environment["npm_config_cache"] = Path.Combine(folder, ".npm");
            start.Environment["npm_config_update_notifier"] = "false";
            start.Environment["PORT"] = "0";
            start.Environment["TODO_DATA"] = Path.Combine(folder, "data.json");
            return start;
        }
    }
}
