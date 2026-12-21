namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Logins;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Internal names stay out of user-facing text (UT-17): the sign-in note names the platform as people know it
    /// ("macOS", not the enum name), argument errors drop the .NET parameter suffix, and blockers and the launch event
    /// name a login by its name as well as its id.
    /// </summary>
    public sealed class UserFacingTextSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.UserFacingText";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("platform_display_names", "UT-17: host platforms read macOS, Windows and Linux, and the sign-in note uses that name", () =>
            {
                AssertEqual("macOS", HostPlatformText.Display(HostPlatformEnum.MacOs), "macOS");
                AssertEqual("Windows", HostPlatformText.Display(HostPlatformEnum.Windows), "Windows");
                AssertEqual("Linux", HostPlatformText.Display(HostPlatformEnum.Linux), "Linux");

                RuntimeLoginSignInBuilder builder = new RuntimeLoginSignInBuilder();
                RuntimeLoginSignIn signIn = builder.Build("rlg_text", AgentRuntimeEnum.ClaudeCode, "personal@example.com", RuntimeLoginModeEnum.ConfigDirectory, TestTemp.NewDirectory("ut17-login"));
                RuntimeLoginSignInNote? note = signIn.NoteDetails.FirstOrDefault(n => n.Key == RuntimeLoginSignInNotes.RunOnPlatformHost);
                if (signIn.HostPlatform == HostPlatformEnum.Unknown) return;
                AssertNotNull(note, "the run-on-host note names the platform");
                AssertEqual(HostPlatformText.Display(signIn.HostPlatform), note!.Parameters["platform"], "platform parameter is the display name");
                AssertFalse(String.Join(" ", signIn.Notes).Contains("MacOs", StringComparison.Ordinal), "no enum name in the notes: " + String.Join(" | ", signIn.Notes));
            }));

            cases.Add(Case("argument_suffix_removed", "UT-17: a REST or MCP argument error does not end with (Parameter 'x')", () =>
            {
                ArgumentException ex = new ArgumentException("Runtime login 'x' has no config directory on its host.", "login");
                AssertEqual("Runtime login 'x' has no config directory on its host.", UserFacingExceptionMessage.For(ex), "suffix removed");
                AssertFalse(McpToolError.FromException(ex).Error.Contains("(Parameter", StringComparison.Ordinal), "MCP error message");
            }));

            cases.Add(Case("logins_named_in_blockers", "UT-17: a login blocker and the captain.launched message name the login, not only its id", () =>
            {
                RuntimeLoginRoutingFact named = new RuntimeLoginRoutingFact { LoginId = "rlg_personal", Name = "personal@example.com", MaxConcurrentMissions = 1, ActiveMissionCount = 1 };
                AssertEqual("personal@example.com (rlg_personal)", named.Label, "name with the id");
                AssertEqual("rlg_gone", new RuntimeLoginRoutingFact { LoginId = "rlg_gone" }.Label, "id alone without a name");
                MissionAssignmentBlocker blocker = MissionAdmissionPipeline.LoginConcurrencyBlocker(new List<RuntimeLoginRoutingFact> { named }, Enumerable.Empty<string>());
                AssertContains("personal@example.com (rlg_personal)", blocker.Summary ?? String.Empty, "blocker summary");
                AssertTrue(blocker.Advice.Any(a => (a.Text ?? String.Empty).Contains("personal@example.com", StringComparison.Ordinal)), "advice names the login");

                AssertEqual("work (rlg_work)", AgentLifecycleHandler.LaunchLoginLabel(new CaptainLaunchedPayload { LoginId = "rlg_work", LoginName = "work" }), "launch label");
                AssertEqual("rlg_work", AgentLifecycleHandler.LaunchLoginLabel(new CaptainLaunchedPayload { LoginId = "rlg_work" }), "launch label without a name");

                // Harbor activity log: a runtime login request names the login by name and email, falling back to the id.
                AssertEqual("Personal (personal@example.com)", new Armada.Core.Harbor.HarborRuntimeLoginProbeRequest { LoginId = "rlg_p", LoginName = "Personal", AccountEmail = "personal@example.com" }.LoginLabel(), "harbor request label");
                AssertEqual("personal@example.com", new Armada.Core.Harbor.HarborRuntimeLoginProbeRequest { LoginId = "rlg_p", LoginName = "personal@example.com", AccountEmail = "personal@example.com" }.LoginLabel(), "name that is the email is not repeated");
                AssertEqual("rlg_p", new Armada.Core.Harbor.HarborRuntimeLoginProbeRequest { LoginId = "rlg_p" }.LoginLabel(), "older Admiral: id only");
                AssertEqual("this host", new Armada.Core.Harbor.HarborRuntimeLoginDiscoverRequest().LoginLabel(), "discovery is about this host");
            }));

            return new TestSuiteDescriptor(SuiteId, "User-facing text", cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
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
                tags: new List<string> { TestTags.Positive });
        }
    }
}
