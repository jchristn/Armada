namespace Armada.Runtimes.Logins
{
    using System.Diagnostics;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>Read the local login's visible models without opening a thread or running a turn.</summary>
    public static class CodexModelCatalog
    {
        private static readonly SemaphoreSlim Slots = new(2);
        private static readonly HashSet<string> Levels = Enum.GetValues<ReasoningEffortEnum>()
            .Select(level => ReasoningEffortTranslator.ToCodexReasoningEffort(level))
            .OfType<string>().ToHashSet(StringComparer.Ordinal);

        /// <summary>Query the installed CLI without opening a turn.</summary>
        public static async Task<List<CodexModelOption>> ReadAsync(RuntimeLogin? login, CancellationToken token)
        {
            if (login != null && (login.Runtime != AgentRuntimeEnum.Codex || !String.IsNullOrEmpty(login.HarborId)))
                throw new ArgumentException("Select a Codex login on the local host.");
            ProcessStartInfo start = new(OperatingSystem.IsWindows() ? "codex.exe" : "codex")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
            };
            if (login != null && login.Mode != RuntimeLoginModeEnum.HostDefault)
            {
                if (String.IsNullOrEmpty(login.ConfigDirectory) || !Directory.Exists(login.ConfigDirectory))
                    throw new ArgumentException("The login directory is unavailable.");
                start.Environment["CODEX_HOME"] = login.ConfigDirectory;
                start.ArgumentList.Add("-c");
                start.ArgumentList.Add("cli_auth_credentials_store=\"file\"");
            }
            start.ArgumentList.Add("app-server");
            start.ArgumentList.Add("--listen");
            start.ArgumentList.Add("stdio://");
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(TimeSpan.FromSeconds(15));
            await Slots.WaitAsync(limit.Token).ConfigureAwait(false);
            try
            {
                using Process child = Process.Start(start) ?? throw new IOException();
                try
                {
                    child.BeginErrorReadLine();
                    await RequestAsync(child, 1, "initialize", new { clientInfo = new { name = "armada", version = "1.7.0" } }, limit.Token).ConfigureAwait(false);
                    await child.StandardInput.WriteLineAsync("{\"method\":\"initialized\"}").ConfigureAwait(false);
                    List<CodexModelOption> models = new();
                    string? cursor = null;
                    int id = 2;
                    do
                    {
                        JsonNode page = await RequestAsync(child, id++, "model/list", new { includeHidden = false, cursor }, limit.Token).ConfigureAwait(false);
                        foreach (JsonNode? item in page["data"]!.AsArray())
                        {
                            string? model = item?["model"]?.GetValue<string>();
                            if (String.IsNullOrWhiteSpace(model) || item!["hidden"]?.GetValue<bool>() == true) continue;
                            string[] efforts = (item["supportedReasoningEfforts"]?.AsArray() ?? new JsonArray())
                                .Select(e => e?["reasoningEffort"]?.GetValue<string>()).OfType<string>()
                                .Where(Levels.Contains).Distinct().ToArray();
                            models.Add(new CodexModelOption(model, item["displayName"]?.GetValue<string>() ?? model,
                                efforts, item["defaultReasoningEffort"]?.GetValue<string>()));
                        }
                        cursor = page["nextCursor"]?.GetValue<string>();
                    } while (!String.IsNullOrEmpty(cursor));
                    child.StandardInput.Close();
                    return models;
                }
                finally
                {
                    if (!child.HasExited && !child.WaitForExit(250)) child.Kill(true);
                }
            }
            finally { Slots.Release(); }
        }

        private static async Task<JsonNode> RequestAsync(Process child, int id, string method, object parameters, CancellationToken token)
        {
            string request = JsonSerializer.Serialize(new { id, method, @params = parameters });
            await child.StandardInput.WriteLineAsync(request.AsMemory(), token).ConfigureAwait(false);
            while (await child.StandardOutput.ReadLineAsync(token).ConfigureAwait(false) is string line)
            {
                JsonNode? message = JsonNode.Parse(line);
                if (message?["id"]?.ToString() != id.ToString()) continue;
                return message["result"] ?? throw new InvalidDataException();
            }
            throw new EndOfStreamException();
        }
    }
}
