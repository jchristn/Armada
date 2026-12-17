namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Helm.Infrastructure;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The removal list and the notices built from it, without a server: matching a command line and a route, the
    /// WebSocket reply, the CLI message and exit code, and that a name still to be removed answers nothing.
    /// </summary>
    public sealed class RetiredSurfaceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RetiredSurface";

        private static readonly List<RetiredSurfaceEntry> _Entries = new List<RetiredSurfaceEntry>
        {
            new RetiredSurfaceEntry(RetiredSurfaceKindEnum.CliCommand, "persona list", "armada employee list", "2.0.0", "AG-1.5", true),
            new RetiredSurfaceEntry(RetiredSurfaceKindEnum.CliCommand, "persona", "armada employee", "2.0.0", "AG-1.5", true),
            new RetiredSurfaceEntry(RetiredSurfaceKindEnum.CliCommand, "mission create --persona", "--employee", "2.0.0", "AG-1.15", true),
            new RetiredSurfaceEntry(RetiredSurfaceKindEnum.Route, "GET /api/v1/vessels/{id}/branches", "POST /api/v1/vessels/{id}/branches/enumerate", "2.0.0", "AG-1.17", true),
            new RetiredSurfaceEntry(RetiredSurfaceKindEnum.CliCommand, "backlog list", "armada objective list", "2.0.0", "AG-3.17", false)
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("command_line_matches_removed_commands", "The longest removed command path wins, whatever follows it", TestTags.Positive, () =>
            {
                AssertEqual("persona list", RetiredSurface.MatchCommandLine(new[] { "persona", "list", "--json" }, _Entries)?.Name, "subcommand");
                AssertEqual("persona", RetiredSurface.MatchCommandLine(new[] { "Persona", "--help" }, _Entries)?.Name, "group help");
                AssertEqual("mission create --persona", RetiredSurface.MatchCommandLine(new[] { "mission", "create", "x", "--persona", "Judge" }, _Entries)?.Name, "option");
                AssertEqual("mission create --persona", RetiredSurface.MatchCommandLine(new[] { "mission", "create", "--persona=Judge" }, _Entries)?.Name, "option with value");
            }));

            cases.Add(Case("command_line_ignores_everything_else", "Kept commands, other options, values and names not yet removed match nothing", TestTags.Negative, () =>
            {
                AssertNull(RetiredSurface.MatchCommandLine(Array.Empty<string>(), _Entries), "no arguments");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "mission", "create", "--title", "persona" }, _Entries), "a value is not an option");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "mission", "create", "--personas" }, _Entries), "a longer option name");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "mission", "create", "--", "--persona" }, _Entries), "after the end of options");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "go", "persona", "list" }, _Entries), "a later word");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "backlog", "list" }, _Entries), "listed, not in effect");
            }));

            cases.Add(Case("cli_prints_the_replacement", "The CLI names the replacement on standard error and exits non-zero", TestTags.Positive, () =>
            {
                using StringWriter error = new StringWriter();
                int exit = HelmErrorHandler.WriteRemoved(_Entries[0], error);
                AssertTrue(exit != 0, "non-zero exit");
                AssertEqual("Error: armada persona list was removed in 2.0.0. Use armada employee list instead. See " + RetiredSurface.UpgradeGuideUrl + "." + Environment.NewLine, error.ToString(), "message");
            }));

            cases.Add(Case("arguments_and_settings_match_without_case", "A removed MCP argument belongs to its tool, and a removed setting with no replacement says so", TestTags.Positive, () =>
            {
                AssertEqual("create_captain.loginId", RetiredSurface.FindArgument("create_captain", "MuxConfigDirectory")?.Replacement, "argument");
                AssertNull(RetiredSurface.FindArgument("create_fleet", "muxConfigDirectory"), "another tool's argument");
                AssertNull(RetiredSurface.FindSetting("maxCaptains"), "a kept setting");
                RetiredSurfaceEntry idle = RetiredSurface.FindSetting("IDLECAPTAINTIMEOUTSECONDS")!;
                AssertEqual("idleCaptainTimeoutSeconds was removed in 2.0.0. Nothing replaces it: it had no effect. See " + RetiredSurface.UpgradeGuideUrl + ".",
                    RemovedNotice.FromEntry(idle).ToMessage(), "message");
            }));

            cases.Add(Case("one_entry_covers_every_command_and_tool", "An entry that is only an option matches on every command, and one that is only an argument on every tool", TestTags.Positive, () =>
            {
                AssertEqual("--page", RetiredSurface.MatchCommandLine(new[] { "fleet", "list", "--page", "2" })?.Name, "option");
                AssertEqual("--page-size", RetiredSurface.MatchCommandLine(new[] { "mission", "list", "--page-size=5" })?.Name, "option with value");
                AssertNull(RetiredSurface.MatchCommandLine(new[] { "fleet", "list", "--", "--page" }), "after the end of options");
                AssertEqual("maxResults", RetiredSurface.FindArgument("enumerate", "PageSize")?.Replacement, "argument of a tool");
                AssertEqual("pageNumber", RetiredSurface.FindArgument("pagenumber")?.Name, "argument without its tool");
                AssertEqual("--page", RetiredSurface.FindCovering(RetiredSurfaceKindEnum.CliCommand, "fleet list --page")?.Name, "option in a surface file");
                AssertEqual("pageSize", RetiredSurface.FindCovering(RetiredSurfaceKindEnum.Field, "enumerate.pageSize")?.Name, "argument in a surface file");
                AssertNull(RetiredSurface.FindCovering(RetiredSurfaceKindEnum.Field, "enumerate.maxResults"), "a kept argument");
                AssertNull(RetiredSurface.FindCovering(RetiredSurfaceKindEnum.Tool, "list_fleets.pageSize"), "another kind");
            }));

            cases.Add(Case("websocket_reply_carries_the_notice", "A removed command answers code Removed with data, and the .NET client reads it", TestTags.Positive, () =>
            {
                RetiredSurfaceEntry entry = new RetiredSurfaceEntry(RetiredSurfaceKindEnum.WebSocketCommand, "get_persona", "get_employee", "2.0.0", "AG-1.5", true);
                CommandErrorMessage reply = RoundTrip(WebSocketCommandError.Unhandled("get_persona", entry));
                AssertEqual(WebSocketCommandErrorCodeEnum.Removed, reply.ErrorCode, "code");
                AssertTrue(reply.Error != null && reply.Error.EndsWith("If an Armada app showed you this, update the app to " + Constants.ProductVersion + "."), "a person using an older app learns what to update");
                AssertEqual("get_employee", reply.Data?.Replacement, "replacement");
                AssertEqual("2.0.0", reply.Data?.RemovedIn, "release");
                AssertEqual(RetiredSurface.UpgradeGuideUrl, reply.Data?.Link, "link");
            }));

            cases.Add(Case("websocket_unknown_action_has_no_data", "An unknown command stays UnknownAction and carries no data", TestTags.Negative, () =>
            {
                WebSocketCommandError unknown = WebSocketCommandError.Unhandled("nope", null);
                AssertEqual(WebSocketCommandErrorCodeEnum.UnknownAction, unknown.Code, "code");
                AssertFalse(Serialize(unknown).Contains("\"data\"", StringComparison.Ordinal), "no data member");
            }));

            cases.Add(Case("every_name_was_in_1x", "Each removed route, tool, command, event and setting is named as the 1.0 surface file names it, once", TestTags.Positive, () =>
            {
                ApiSurfaceDocument shipped = ApiSurfaceFiles.LoadFrozen();
                Dictionary<RetiredSurfaceKindEnum, HashSet<string>> known = new Dictionary<RetiredSurfaceKindEnum, HashSet<string>>
                {
                    [RetiredSurfaceKindEnum.Route] = new HashSet<string>(shipped.Rest.Select(r => r.Method + " " + r.Route), StringComparer.Ordinal),
                    [RetiredSurfaceKindEnum.Tool] = new HashSet<string>(shipped.Mcp.Select(t => t.Name), StringComparer.Ordinal),
                    [RetiredSurfaceKindEnum.WebSocketCommand] = new HashSet<string>(shipped.WebSocket.Commands, StringComparer.Ordinal),
                    [RetiredSurfaceKindEnum.Event] = new HashSet<string>(shipped.WebSocket.Events.Select(e => e.Type), StringComparer.Ordinal),
                    [RetiredSurfaceKindEnum.Setting] = new HashSet<string>(shipped.Settings.Select(x => x.Key), StringComparer.Ordinal)
                };
                List<string> unknown = RetiredSurface.Entries
                    .Where(e => e.RetiredIn == "2.0.0" && known.TryGetValue(e.Kind, out HashSet<string>? names) && !names.Contains(e.Name))
                    .Select(e => e.Kind + " " + e.Name).ToList();
                unknown.AddRange(RetiredSurface.Entries
                    .Where(e => e.RetiredIn == "2.0.0" && e.Kind == RetiredSurfaceKindEnum.CliCommand)
                    .Where(e => !shipped.Cli.Any(c => (e.Name.StartsWith("--", StringComparison.Ordinal) && c.Parameters.Any(p => "--" + p.Name == e.Name)) || c.Command == e.Name.Split(" --")[0] || c.Command.StartsWith(e.Name + " ", StringComparison.Ordinal)))
                    .Select(e => e.Kind + " " + e.Name));
                AssertEqual(0, unknown.Count, "removed names the 1.0 surface never had: " + String.Join(", ", unknown));
                List<string> repeated = RetiredSurface.Entries.GroupBy(e => e.Kind + " " + e.Name).Where(x => x.Count() > 1).Select(x => x.Key).ToList();
                AssertEqual(0, repeated.Count, "names listed twice: " + String.Join(", ", repeated));
            }));

            cases.Add(Case("routes_match_by_template", "A removed route matches any id, without case or a trailing slash; another method does not", TestTags.Positive, () =>
            {
                AssertEqual("GET /api/v1/vessels/{id}/branches", RetiredSurface.MatchRoute("GET", "/API/v1/vessels/vsl_1/branches/", _Entries)?.Name, "template");
                AssertNull(RetiredSurface.MatchRoute("POST", "/api/v1/vessels/vsl_1/branches", _Entries), "another method");
                AssertNull(RetiredSurface.MatchRoute("GET", "/api/v1/vessels", _Entries), "a kept route");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Removal list and notices", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string Serialize(WebSocketCommandError error)
        {
            return JsonSerializer.Serialize(error, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        }

        private static CommandErrorMessage RoundTrip(WebSocketCommandError error)
        {
            return JsonSerializer.Deserialize<CommandErrorMessage>(Serialize(error), Armada.Client.ArmadaJson.Options)!;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, (CancellationToken token) =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new[] { tag });
        }

        #endregion
    }
}
