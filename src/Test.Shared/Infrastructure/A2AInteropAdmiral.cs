namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Suites.A2A;

    /// <summary>
    /// An Admiral for A2A clients written outside this solution (AG-4.19): free ports, a temporary data directory, and one
    /// exposed executive behind a scripted captain, so no model is called. scripts/common/a2a-interop starts it with
    /// <c>Test.Automated --serve-a2a-admiral &lt;file&gt;</c>.
    ///
    /// A message says what the captain does, with the last directive in its text:
    /// <c>[[say some words]]</c> answers them; <c>[[wait 5]]</c> answers after that many seconds;
    /// <c>[[propose any-unique-id]]</c> proposes work outside the executive's authority the first time that id is seen, and
    /// answers once it was decided. Anything else is answered with <see cref="DefaultAnswer"/>.
    /// </summary>
    public static class A2AInteropAdmiral
    {
        #region Public-Members

        /// <summary>
        /// What a message without a directive is answered with.
        /// </summary>
        public const string DefaultAnswer = "Hello from the scripted captain.";

        #endregion

        #region Private-Members

        private static readonly Regex _Directive = new Regex(@"\[\[(say|wait|propose) ([^\]]*)\]\]", RegexOptions.Compiled);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the Admiral, write how to reach it to a file, and keep it running until the input ends or sends a line.
        /// </summary>
        /// <param name="path">File to write <see cref="A2AInteropAdmiralInfo"/> to. It appears complete or not at all.</param>
        /// <param name="input">Input to wait on, normally the console's. The caller closes it to stop the server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="path"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="input"/> is null.</exception>
        public static async Task ServeAsync(string path, TextReader input, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            ArgumentNullException.ThrowIfNull(input);
            using A2AWorld world = await A2AWorld.StartAsync("a2a-interop").ConfigureAwait(false);
            Vessel vessel = (await LiveServerSetup.CreateVesselAsync(world.Client, "a2a-interop", LandingModeEnum.None).ConfigureAwait(false)).Vessel;
            ConcurrentDictionary<string, bool> proposed = new ConcurrentDictionary<string, bool>(StringComparer.Ordinal);
            world.Organization.Play(world.Captain.Name, run => ScriptFor(run, vessel.Id, proposed));
            AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, true, true, "Session");
            A2APeerRegistration peer = await world.Server.Server!.Components.Peers.RegisterAsync(admin, new A2APeerRequest { Name = "interop", Employees = new List<string> { world.Executive.Id } }).ConfigureAwait(false);

            A2AInteropAdmiralInfo info = new A2AInteropAdmiralInfo
            {
                BaseUrl = world.Server.BaseUrl,
                TenantUrl = world.TenantUrl,
                AgentUrl = world.AgentUrl,
                McpUrl = "http://127.0.0.1:" + world.Server.Settings.McpPort + "/mcp",
                EmployeeId = world.Executive.Id,
                AdminToken = world.Server.Admin.Token,
                AdminSession = world.Server.Admin.Session,
                AdminElevation = world.Server.Admin.Elevation,
                ElevationHeader = ElevationService.HeaderName,
                OutsiderToken = world.OutsiderToken,
                PeerToken = peer.Credential,
                VesselId = vessel.Id
            };
            string partial = path + ".partial";
            await File.WriteAllTextAsync(partial, JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false), token).ConfigureAwait(false);
            File.Move(partial, path, true);
            await input.ReadLineAsync(token).ConfigureAwait(false);
            foreach (string error in world.Organization.Errors) Console.Error.WriteLine("scripted captain: " + error);
        }

        #endregion

        #region Private-Methods

        private static ScriptedCaptainScript ScriptFor(ScriptedCaptainRun run, string vesselId, ConcurrentDictionary<string, bool> proposed)
        {
            MatchCollection directives = _Directive.Matches(run.Prompt);
            if (run.IsMission || directives.Count == 0) return new ScriptedCaptainScript().Say(DefaultAnswer);
            Match last = directives[directives.Count - 1];
            string argument = last.Groups[2].Value.Trim();
            switch (last.Groups[1].Value)
            {
                case "say":
                    return new ScriptedCaptainScript().Say(argument);
                case "wait":
                    int seconds = Int32.TryParse(argument, out int parsed) ? Math.Clamp(parsed, 0, 300) : 1;
                    return new ScriptedCaptainScript().WaitFor(Task.Delay(TimeSpan.FromSeconds(seconds), run.Token)).Say("Waited " + seconds + " seconds.");
                default:
                    if (!proposed.TryAdd(argument, true)) return new ScriptedCaptainScript().Say("Continued after the decision.");
                    object work = new { title = "scripted", vesselId, missions = new[] { new { title = "one", description = "do one thing" } } };
                    return new ScriptedCaptainScript().Call("dispatch", work).Say("I proposed the work.");
            }
        }

        #endregion
    }
}
