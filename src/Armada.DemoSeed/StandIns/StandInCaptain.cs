namespace Armada.DemoSeed.StandIns
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Stands in for an agent CLI in the review environment, so that work moves without a model and costs nothing. The Admiral
    /// launches it exactly as it launches the real one: with a prompt, a working directory and a run token. It reads what it is
    /// asked, calls Armada's tools as the employee it runs for, commits to its worktree, and answers in the format of the CLI.
    /// </summary>
    public static class StandInCaptain
    {
        /// <summary>
        /// Variable that names a folder to keep each prompt in. Unset keeps none.
        /// </summary>
        public const string PromptsVariable = "STAND_IN_PROMPTS";

        private static readonly System.Text.RegularExpressions.Regex _Role = new System.Text.RegularExpressions.Regex("^Role: You are ", System.Text.RegularExpressions.RegexOptions.Multiline);

        /// <summary>
        /// Run once.
        /// </summary>
        /// <param name="harness">CLI to stand in for: claude, codex, mux or agy.</param>
        /// <param name="args">Arguments the Admiral gave.</param>
        /// <returns>Exit code.</returns>
        public static async Task<int> RunAsync(string harness, string[] args)
        {
            ArgumentNullException.ThrowIfNull(harness);
            ArgumentNullException.ThrowIfNull(args);
            if (args.Length == 0 || args.Contains("--version") || args[0] == "-v" || args[0] == "version")
            {
                Console.WriteLine(harness == "codex" ? "codex-cli 0.171.0" : harness == "claude" ? "2.1.200 (Claude Code)" : harness + " 1.0.0");
                return 0;
            }

            bool mission = !String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ARMADA_SUBMIT_DUTY"));
            string? prompt = await PromptAsync(harness, args).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(prompt))
            {
                // A question about the login or the endpoints of the CLI.
                Console.WriteLine("{\"loggedIn\":true,\"success\":true}");
                return 0;
            }

            Keep(harness, prompt);
            StandInVoice voice = new StandInVoice(harness, args);
            using StandInTools tools = StandInTools.From(args, voice);
            voice.Begin();
            try
            {
                if (mission || InRepository() || _Role.IsMatch(prompt)) await new StandInMission(prompt, tools, voice).PlayAsync().ConfigureAwait(false);
                else await new StandInTurn(prompt, tools, voice).PlayAsync().ConfigureAwait(false);
                voice.End();
                return 0;
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine("stand-in: " + ex.Message);
                return 1;
            }
        }

        // Antigravity holds no run token and is told its duty in the prompt alone.
        private static bool InRepository()
        {
            return File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ".git"));
        }

        private static async Task<string?> PromptAsync(string harness, string[] args)
        {
            string? print = args.FirstOrDefault(a => a.StartsWith("--print=", StringComparison.Ordinal));
            if (print != null) return print.Substring("--print=".Length);
            if (harness == "agy") return args.Length > 1 && args[^2] == "--print" ? args[^1] : null;
            if (harness == "mux") return args[0] == "print" ? args[args.Length - 1] : null;
            if (harness == "claude" ? !args.Contains("--print") : harness != "codex" || args[0] != "exec") return null;
            return await Console.In.ReadToEndAsync().ConfigureAwait(false);
        }

        private static void Keep(string harness, string prompt)
        {
            string? folder = Environment.GetEnvironmentVariable(PromptsVariable);
            if (String.IsNullOrEmpty(folder)) return;
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, DateTime.UtcNow.ToString("HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture) + "-" + harness + ".txt"),
                "cwd " + Directory.GetCurrentDirectory() + "\nduty " + Environment.GetEnvironmentVariable("ARMADA_SUBMIT_DUTY") + "\n\n" + prompt);
        }
    }
}
