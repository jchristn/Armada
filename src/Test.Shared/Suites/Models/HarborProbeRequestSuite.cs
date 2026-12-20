namespace Test.Shared.Suites.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <see cref="HarborProbeRequest.ToHostCommandRequest"/>: the command a Harbor probe runs and audits. A request body
    /// can set fields to JSON null, which deserializes to null despite the non-nullable declarations; the probe route
    /// used to pass a null argument list straight through (the CS8601 warning at that assignment).
    /// </summary>
    public sealed class HarborProbeRequestSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Models.HarborProbeRequest";

        private static readonly JsonSerializerOptions _RouteJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("defaults_run_git_version", "An empty probe body runs git --version in the Harbor's default directory", TestTags.Positive, () =>
            {
                HostCommandRequest command = Parse("{}").ToHostCommandRequest();
                AssertEqual("git", command.Executable);
                AssertEqual("--version", String.Join(" ", command.Arguments));
                AssertEqual(String.Empty, command.WorkingDirectory);
                AssertEqual(15000, command.TimeoutMs);
            }));

            cases.Add(Case("json_nulls_mean_defaults", "JSON null for executable, arguments, or working directory means the default, never a null command field", TestTags.Negative, () =>
            {
                HarborProbeRequest probe = Parse("{\"executable\":null,\"arguments\":null,\"workingDirectory\":null}");
                AssertNull(probe.Arguments, "the body really does deserialize a null argument list");

                HostCommandRequest command = probe.ToHostCommandRequest();
                AssertEqual("git", command.Executable);
                AssertNotNull(command.Arguments, "arguments are never null");
                AssertEqual("--version", String.Join(" ", command.Arguments));
                AssertNotNull(command.WorkingDirectory, "working directory is never null");
                AssertEqual(String.Empty, command.WorkingDirectory);
            }));

            cases.Add(Case("explicit_command_is_kept", "An explicit executable, arguments, working directory, and timeout are passed through; the argument list is copied", TestTags.Positive, () =>
            {
                HarborProbeRequest probe = Parse("{\"executable\":\" gh \",\"arguments\":[\"auth\",\"status\"],\"workingDirectory\":\"/repo\",\"timeoutMs\":5000}");
                HostCommandRequest command = probe.ToHostCommandRequest();
                AssertEqual("gh", command.Executable);
                AssertEqual("auth status", String.Join(" ", command.Arguments));
                AssertEqual("/repo", command.WorkingDirectory);
                AssertEqual(5000, command.TimeoutMs);

                command.Arguments.Add("--extra");
                AssertEqual(2, probe.Arguments.Count, "the command owns its argument list");

                HostCommandRequest noArgs = Parse("{\"executable\":\"hostname\",\"arguments\":[]}").ToHostCommandRequest();
                AssertEqual(0, noArgs.Arguments.Count, "an explicit empty list stays empty");
            }));

            cases.Add(Case("timeout_is_bounded", "A probe's timeout must be from 1 to 60000 milliseconds; zero, negative and longer are refused", TestTags.Negative, () =>
            {
                foreach (int timeout in new[] { 0, -1, 60001, Int32.MaxValue })
                {
                    string? reason = HarborProbeCommands.Refuse(Parse("{\"timeoutMs\":" + timeout + "}"));
                    AssertNotNull(reason, "timeout " + timeout);
                    AssertContains("60000", reason!);
                }
            }));

            cases.Add(Case("only_listed_commands_run", "A probe refuses a command off the list, a path to a listed executable, extra arguments and a working directory", TestTags.Negative, () =>
            {
                string[] bodies =
                {
                    "{\"executable\":\"sh\",\"arguments\":[\"-c\",\"id\"]}",
                    "{\"executable\":\"git\",\"arguments\":[\"status\"]}",
                    "{\"executable\":\"/usr/bin/git\",\"arguments\":[\"--version\"]}",
                    "{\"executable\":\"git\",\"arguments\":[\"--version\",\"-c\"]}",
                    "{\"executable\":\"gh\",\"arguments\":[\"auth status\"]}",
                    "{\"executable\":\"hostname\",\"arguments\":[]}",
                    "{\"workingDirectory\":\"/repo\"}"
                };
                foreach (string body in bodies) AssertNotNull(HarborProbeCommands.Refuse(Parse(body)), body);
            }));

            cases.Add(Case("listed_commands_run", "The default probe, each listed command and the longest timeout are accepted", TestTags.Positive, () =>
            {
                AssertNull(HarborProbeCommands.Refuse(Parse("{}")), "git --version");
                AssertNull(HarborProbeCommands.Refuse(Parse("{\"timeoutMs\":60000}")), "the longest timeout");
                AssertNull(HarborProbeCommands.Refuse(Parse("{\"executable\":null,\"arguments\":null,\"workingDirectory\":null}")), "JSON nulls mean the default");
                foreach (string line in HarborProbeCommands.Allowed)
                {
                    List<string> words = new List<string>(line.Split(' '));
                    HarborProbeRequest probe = new HarborProbeRequest { Executable = words[0], Arguments = words.GetRange(1, words.Count - 1), TimeoutMs = 1 };
                    AssertNull(HarborProbeCommands.Refuse(probe), line);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Harbor Probe Request",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static HarborProbeRequest Parse(string json)
        {
            HarborProbeRequest? probe = JsonSerializer.Deserialize<HarborProbeRequest>(json, _RouteJsonOptions);
            AssertNotNull(probe, "probe body parsed");
            return probe!;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
