namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What a process inherits (AG-8.5): nothing of Armada's own variables on either launch path, what Armada sets for the run
    /// itself, and a secret for that process alone.
    /// </summary>
    public sealed class LaunchEnvironmentSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.LaunchEnvironment";
        private const string Leak = "ARMADA_TEST_LAUNCH_LEAK";
        private const string Own = "TEST_LAUNCH_INHERITED";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Launch environments", new List<TestCaseDescriptor>
            {
                Case("strip", "Every ARMADA_ variable goes, in any case, and nothing else", TestTags.Positive, StripAsync),
                Case("strip_credentials", "A Publish stage inherits no credential of the host but what its own harness signs in with", TestTags.Negative, StripCredentialsAsync),
                Case("captain", "A captain inherits the host's environment without Armada's variables, and gets what its launch sets and its secret", TestTags.Process, CaptainAsync),
                Case("command", "A check's command inherits the same, gets its own secret, and the next command does not", TestTags.Process, CommandAsync),
                Case("names", "A grant cannot set a variable that decides which program runs or that Armada uses", TestTags.Negative, NamesAsync)
            });
        }

        private static Task StripAsync()
        {
            Dictionary<string, string?> environment = new Dictionary<string, string?> { ["ARMADA_MASTER_KEY"] = "x", ["armada_home"] = "x", ["PATH"] = "/bin", ["NOT_ARMADA_X"] = "x" };
            LaunchEnvironment.Strip(environment);
            AssertEqual("NOT_ARMADA_X,PATH", String.Join(",", environment.Keys.OrderBy(k => k, StringComparer.Ordinal)));
            return Task.CompletedTask;
        }

        private static Task StripCredentialsAsync()
        {
            Dictionary<string, string?> environment = new Dictionary<string, string?>();
            foreach (string name in new[] { "NPM_TOKEN", "github_token", "AWS_SECRET_ACCESS_KEY", "AWS_ACCESS_KEY_ID", "NUGET_API_KEY", "TWINE_PASSWORD", "GH_PAT", "SSH_AUTH_SOCK", "GOOGLE_APPLICATION_CREDENTIALS",
                "PATH", "PATHEXT", "GOPATH", "HOME", "LANG", "ANTHROPIC_API_KEY", "OPENAI_API_KEY", "CLAUDE_CODE_OAUTH_TOKEN" }) environment[name] = "x";
            LaunchEnvironment.StripCredentials(environment);
            AssertEqual("ANTHROPIC_API_KEY,CLAUDE_CODE_OAUTH_TOKEN,GOPATH,HOME,LANG,OPENAI_API_KEY,PATH,PATHEXT", String.Join(",", environment.Keys.OrderBy(k => k, StringComparer.Ordinal)));
            return Task.CompletedTask;
        }

        private static async Task CaptainAsync()
        {
            if (OperatingSystem.IsWindows()) return;
            string root = TestTemp.NewDirectory("launch-env");
            string value = SecretGrantFixture.Canary();
            string dump = Path.Combine(root, "env");
            LoggingModule logging = Quiet();
            await using SecretRunMaterial material = await MaterialAsync(root, value).ConfigureAwait(false);
            string seen = await LaunchedAsync(logging, root, dump, material).ConfigureAwait(false);
            AssertContains(Own + "=host", seen, "the host's environment stays");
            AssertFalse(seen.Contains(Leak, StringComparison.Ordinal), "Armada's own do not");
            AssertContains("ARMADA_RUN_VALUE=run", seen, "what the launch sets does arrive");
            AssertContains("TEST_KEY=" + value, seen, "the secret");

            string next = await LaunchedAsync(logging, root, dump, null).ConfigureAwait(false);
            AssertFalse(next.Contains(value, StringComparison.Ordinal), "the next process has none of it");
            AssertNull(Environment.GetEnvironmentVariable("TEST_KEY"), "nor has Armada's own process");
        }

        private static async Task CommandAsync()
        {
            if (OperatingSystem.IsWindows()) return;
            string root = TestTemp.NewDirectory("launch-env");
            string value = SecretGrantFixture.Canary();
            string proof = Path.Combine(root, "proof");
            LocalHostCommandExecutor executor = new LocalHostCommandExecutor { Secrets = new SecretMaterialBuilder(null, root) };
            Environment.SetEnvironmentVariable(Leak, "leak");
            try
            {
                HostCommandRequest request = new HostCommandRequest
                {
                    Executable = "/bin/sh", Arguments = new List<string> { "-c", "env | grep -E '^(ARMADA_|TEST_)'; printf '%s' \"$TEST_KEY\" > '" + proof + "'" }, WorkingDirectory = root, TimeoutMs = 30000,
                    Secrets = new List<HarborSecret> { new HarborSecret { GrantId = "sgr_a", TenantId = "ten_a", RunId = "chk_a", Name = "deploy", VariableName = "TEST_KEY", Value = value } }
                };
                HostCommandResult result = await executor.RunAsync(request).ConfigureAwait(false);
                AssertEqual(0, result.ExitCode, result.StandardError);
                AssertEqual(value, File.ReadAllText(proof), "the command had it");
                AssertContains("TEST_KEY=[REDACTED]", result.StandardOutput);
                AssertFalse(result.StandardOutput.Contains(Leak, StringComparison.Ordinal), "Armada's own variables stay");
                request.Secrets = null;
                result = await executor.RunAsync(request).ConfigureAwait(false);
                AssertEqual("", File.ReadAllText(proof), "the next command has none");
            }
            finally
            {
                Environment.SetEnvironmentVariable(Leak, null);
            }
        }

        private static Task NamesAsync()
        {
            foreach (string name in new[] { "PATH", "Path", "LD_PRELOAD", "DYLD_INSERT_LIBRARIES", "ARMADA_X", "NODE_OPTIONS", "HOME", "1X", "A B", "A=B", "" }) AssertNotNull(SecretVariableNames.Refuse(name), name);
            foreach (string name in new[] { "TEST_KEY", "NPM_TOKEN", "_X1" }) AssertNull(SecretVariableNames.Refuse(name), name);
            return Task.CompletedTask;
        }

        private static async Task<string> LaunchedAsync(LoggingModule logging, string root, string dump, SecretRunMaterial? material)
        {
            Environment.SetEnvironmentVariable(Leak, "leak");
            Environment.SetEnvironmentVariable(Own, "host");
            try
            {
                TestAgentRuntime runtime = new TestAgentRuntime(logging) { CommandOverride = "/bin/sh", ArgsOverride = new List<string> { "-c", "env | grep -E '^(ARMADA_|TEST_)' > '" + dump + "'" }, SecretMaterial = material };
                TaskCompletionSource<int?> exited = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
                runtime.OnProcessExited += (processId, code) => exited.TrySetResult(code);
                await runtime.StartAsync(root, "prompt", new Dictionary<string, string> { ["ARMADA_RUN_VALUE"] = "run" }).ConfigureAwait(false);
                AssertTrue(await Task.WhenAny(exited.Task, Task.Delay(30000)).ConfigureAwait(false) == exited.Task, "it ends");
                return File.ReadAllText(dump);
            }
            finally
            {
                Environment.SetEnvironmentVariable(Leak, null);
                Environment.SetEnvironmentVariable(Own, null);
            }
        }

        private static Task<SecretRunMaterial> MaterialAsync(string root, string value)
        {
            SecretDelivery delivery = new SecretDelivery { GrantId = "sgr_a", SecretName = "deploy", VariableName = "TEST_KEY", Mode = SecretDeliveryModeEnum.EnvironmentVariable };
            return new SecretMaterialBuilder(null, root).BuildAsync("ten_a", "msn_env", new List<SecretDelivery> { delivery }, new Dictionary<string, string> { ["sgr_a"] = value });
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, token => body(), tags: new List<string> { tag });
        }
    }
}
