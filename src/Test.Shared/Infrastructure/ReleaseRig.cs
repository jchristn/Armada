namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// A running Admiral that may reach loopback registries only, a repository that builds an npm package, a NuGet package, a wheel
    /// with its source archive and a container image, an employee that publishes and one that verifies. The stub captains run the
    /// release scripts as a real captain would: each command is asked of Armada first and then started with the variables of the launch.
    /// </summary>
    public sealed class ReleaseRig : IDisposable
    {
        /// <summary>
        /// The key every registry takes. It opens nothing.
        /// </summary>
        public const string Canary = "canary-registry-key-that-opens-nothing";

        private static readonly Regex _Script = new Regex(@"\./publish-\d+\.sh|publish-\d+\.cmd", RegexOptions.Compiled);
        private static readonly Regex _Intent = new Regex(@"pin_[A-Za-z0-9_]+", RegexOptions.Compiled);

        /// <summary>
        /// The Admiral.
        /// </summary>
        public InProcessArmadaServer Server { get; private set; } = null!;

        /// <summary>
        /// The npm, Python and container registries.
        /// </summary>
        public LocalRegistryHost Host { get; } = new LocalRegistryHost { Key = Canary };

        /// <summary>
        /// The folder that is the NuGet feed.
        /// </summary>
        public string Feed { get; } = TestTemp.NewDirectory("release-feed");

        /// <summary>
        /// What the captains do.
        /// </summary>
        public ScriptedOrganization Captains { get; } = new ScriptedOrganization();

        /// <summary>
        /// Client of the signed-in administrator.
        /// </summary>
        public ArmadaClient Admin { get; private set; } = null!;

        /// <summary>
        /// The repository.
        /// </summary>
        public VesselSetup Repository { get; private set; } = null!;

        /// <summary>
        /// Holds Release and Publish.
        /// </summary>
        public Employee Publisher { get; private set; } = null!;

        /// <summary>
        /// Holds Judge.
        /// </summary>
        public Employee Judge { get; private set; } = null!;

        /// <summary>
        /// What each command of a Publish stage was told, in order.
        /// </summary>
        public List<string> Asked { get; } = new List<string>();

        /// <summary>
        /// Runs in a Publish stage before its commands, or null.
        /// </summary>
        public Func<ScriptedCaptainRun, Task>? BeforePublish { get; set; } = null;

        /// <summary>
        /// What happens while the preparing mission runs, before it submits.
        /// </summary>
        public Func<ScriptedCaptainRun, Task>? BeforePrepare { get; set; } = null;

        /// <summary>
        /// The notes the preparing mission writes for the version it proposes, or null for a line without a number.
        /// </summary>
        public Func<string, string>? PrepareNotes { get; set; } = null;

        /// <summary>
        /// Whether a Publish stage ends without doing anything.
        /// </summary>
        public bool Idle { get; set; } = false;

        /// <summary>
        /// Stops the Admiral at a point of its code.
        /// </summary>
        public ReleaseCrash Crash { get; } = new ReleaseCrash();

        /// <summary>
        /// The verdict of the Judge.
        /// </summary>
        public string Verdict { get; set; } = "PASS";

        /// <summary>
        /// Name of the captain that prepares and publishes.
        /// </summary>
        public string PublisherCaptain { get; private set; } = "";

        /// <summary>
        /// Name of the captain that judges.
        /// </summary>
        public string JudgeCaptain { get; private set; } = "";

        /// <summary>
        /// Data folder of the Admiral.
        /// </summary>
        public string DataDirectory => _Directory;

        private string _Directory = "";
        private bool _OnHarbor = false;
        private bool _Borrowed = false;
        private TaskCompletionSource _Ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private string? _SecretId = null;

        private ReleaseRig()
        {
        }

        /// <summary>
        /// Start the Admiral and make the repository and the employees.
        /// </summary>
        /// <param name="change">Changes the settings of the Admiral before it starts, or null.</param>
        /// <returns>The rig.</returns>
        public static async Task<ReleaseRig> StartAsync(Action<ArmadaSettings>? change = null)
        {
            ReleaseRig rig = new ReleaseRig { _Directory = TestTemp.NewDirectory("release-rig") };
            // Everything the Admiral starts inherits it, so a crash can be set in any of its flows.
            using IDisposable crashes = Armada.Core.Services.CrashPoints.Install(rig.Crash);
            rig.Server = await InProcessArmadaServer.StartAsync(rig._Directory, new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(rig._Directory, "armada.db") }, settings =>
            {
                settings.Publishing.LoopbackOnly = true;
                settings.Publishing.SettleMinutes = 1;
                settings.Publishing.ProbeBackoffSeconds = 1;
                change?.Invoke(settings);
            }).ConfigureAwait(false);
            rig.Attach();
            rig._Ready.TrySetResult();
            Captain publisher = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "release-publisher").ConfigureAwait(false);
            Captain judge = await LiveServerSetup.CreateCaptainAsync(rig.Admin, "release-judge").ConfigureAwait(false);
            rig.PublisherCaptain = publisher.Name;
            rig.JudgeCaptain = judge.Name;
            rig.Captains.Play(publisher.Name, run => new ScriptedCaptainScript().Then(rig.PublisherAsync));
            rig.Captains.Play(judge.Name, run => new ScriptedCaptainScript().Then(rig.JudgeAsync));
            rig.Publisher = (await rig.Admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Release manager", Duties = new List<DutyEnum> { DutyEnum.Release }, DefaultCaptainId = publisher.Id }).ConfigureAwait(false))!;
            rig.Judge = (await rig.Admin.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Release judge", Duties = new List<DutyEnum> { DutyEnum.Judge }, DefaultCaptainId = judge.Id }).ConfigureAwait(false))!;
            rig.Repository = await LiveServerSetup.CreateVesselAsync(rig.Admin, "release").ConfigureAwait(false);
            await rig.PrepareRepositoryAsync().ConfigureAwait(false);
            return rig;
        }

        /// <summary>
        /// Use a repository and an employee of an Admiral that already runs. The caller plays the missions with <see cref="PlayAsync"/>.
        /// </summary>
        /// <param name="admiral">The Admiral.</param>
        /// <param name="repository">The repository, which becomes the one that is released.</param>
        /// <param name="publisher">The employee with the Release duty.</param>
        /// <returns>The rig. It does not own the Admiral: dispose the Admiral first, which may still ask the registries.</returns>
        public static async Task<ReleaseRig> OnAsync(ScriptedAdmiral admiral, VesselSetup repository, Employee publisher)
        {
            ArgumentNullException.ThrowIfNull(admiral);
            ReleaseRig rig = new ReleaseRig { _Directory = admiral.DataDirectory, Server = admiral.Server, Admin = admiral.Person, Repository = repository, Publisher = publisher, _Borrowed = true };
            rig._Ready.TrySetResult();
            await rig.PrepareRepositoryAsync().ConfigureAwait(false);
            return rig;
        }

        /// <summary>
        /// Play a mission of a release: prepare and publish for the Release duty, verify for the Judge duty.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="duty">Duty of its mission.</param>
        /// <returns>Task.</returns>
        public Task PlayAsync(ScriptedCaptainRun run, DutyEnum duty)
        {
            return duty == DutyEnum.Release ? PublisherAsync(run) : JudgeAsync(run);
        }

        private async Task PrepareRepositoryAsync()
        {
            Commit(new Dictionary<string, string>
            {
                ["package.json"] = "{\n  \"name\": \"release-rig\",\n  \"version\": \"1.0.0\"\n}\n", ["build.py"] = BuildScript, [".gitignore"] = "dist/\n"
            }, "Start");
            GitInCheckout("tag", "v1.0.0");
            GitInCheckout("push", "origin", "v1.0.0");
            Commit(new Dictionary<string, string> { ["feature.txt"] = "new" }, "feat: add a feature");
            await Admin.WorkflowProfiles.CreateAsync(new WorkflowProfile { Name = "release-rig", Scope = WorkflowProfileScopeEnum.Vessel, VesselId = Repository.Vessel.Id, IsDefault = true, PackageCommand = "python3 build.py" }).ConfigureAwait(false);
            await Admin.Releases.UpdateVesselSettingsAsync(Repository.Vessel.Id, new VesselReleaseSettings
            {
                Locations = new List<VersionLocation> { new VersionLocation { Path = "package.json", Pattern = "\"version\":\\s*\"([^\"]+)\"" } }
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Commit files to the main branch and push them.
        /// </summary>
        /// <param name="files">Path and content of each.</param>
        /// <param name="message">Commit message.</param>
        public void Commit(Dictionary<string, string> files, string message)
        {
            ArgumentNullException.ThrowIfNull(files);
            foreach (KeyValuePair<string, string> file in files) File.WriteAllText(Path.Combine(Repository.WorkingDirectory, file.Key), file.Value);
            GitInCheckout("add", "-A");
            GitInCheckout("-c", "user.name=rig", "-c", "user.email=rig@armada.test", "-c", "commit.gpgsign=false", "commit", "-m", message);
            GitInCheckout("push", "origin", "HEAD:main");
        }

        /// <summary>
        /// Git in the bare repository the vessel pushes to.
        /// </summary>
        /// <param name="args">Arguments.</param>
        /// <returns>Output.</returns>
        public string GitAtRemote(params string[] args)
        {
            LiveServerSetup.Git(Repository.BarePath, out string output, args);
            return output.Trim();
        }

        /// <summary>
        /// Add a registry, grant its key to the publisher, and let it publish there.
        /// </summary>
        /// <param name="kind">Kind: NuGet, npm, Python or container.</param>
        /// <param name="brokered">Whether Armada pushes itself.</param>
        /// <param name="authority">Whether the publisher gets Publish authority.</param>
        /// <returns>The registry.</returns>
        public async Task<PackageRegistry> RegistryAsync(RegistryKindEnum kind, bool brokered = false, bool authority = true)
        {
            bool keyed = kind != RegistryKindEnum.NuGet;
            if (keyed && _SecretId == null)
            {
                HttpResponseMessage stored = await Server.Client.PostAsync("/api/v1/secrets", JsonHelper.ToJsonContent(new { Name = "registry-key", Kind = "RegistryKey", Value = Canary })).ConfigureAwait(false);
                _SecretId = (await JsonHelper.DeserializeAsync<Secret>(stored).ConfigureAwait(false)).Id;
            }

            RegistryPackage package = new RegistryPackage { VesselId = Repository.Vessel.Id };
            string url = Feed;
            if (kind == RegistryKindEnum.NuGet) { package.Package = "Release.Rig"; package.ArtifactPattern = "*.nupkg"; }
            if (kind == RegistryKindEnum.Npm) { package.Package = "release-rig"; package.ArtifactPattern = "release-rig-*.tgz"; url = Host.NpmUrl; }
            if (kind == RegistryKindEnum.Oci) { package.Package = "release/rig"; package.ArtifactPattern = "*.oci.tar"; url = Host.ImageUrl; }
            if (kind == RegistryKindEnum.PyPi)
            {
                package.Package = "release-rig";
                package.ArtifactPattern = "release_rig-*";
                package.PublishCommand = "curl --silent --show-error --fail --header \"Authorization: Bearer $TWINE_PASSWORD\" --upload-file \"{artifact}\" \"{url}/{artifact}\"";
                url = Host.PythonUrl;
            }

            PackageRegistry registry = (await Admin.Registries.CreateAsync(new PackageRegistry
            {
                Name = "Local " + kind, Kind = kind, Url = url, PublishUrl = kind == RegistryKindEnum.PyPi ? Host.PythonUploadUrl : null, SecretId = keyed ? _SecretId : null, Brokered = brokered, KeyReach = "this test only",
                Packages = new List<RegistryPackage> { package }
            }).ConfigureAwait(false))!;
            if (keyed)
                await Admin.SecretGrants.GrantAsync(new SecretGrantRequest
                {
                    Secret = _SecretId!, Employee = Publisher.Id, DeliveryMode = brokered && !_OnHarbor ? SecretDeliveryModeEnum.Brokered : SecretDeliveryModeEnum.EnvironmentVariable, VariableName = brokered && !_OnHarbor ? null : RegistryVariable(kind),
                    Scopes = new List<SecretGrantScope> { new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Registry, Value = registry.Id }, new SecretGrantScope { Kind = SecretGrantScopeKindEnum.Vessel, Value = Repository.Vessel.Id } }
                }).ConfigureAwait(false);
            if (authority)
                await Admin.Authority.GrantAsync(Publisher.Id, new AuthorityGrantRequest
                {
                    Kind = AuthorityKindEnum.Publish,
                    Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Registry, registry.Id), new AuthorityScope(AuthorityScopeKindEnum.Vessel, Repository.Vessel.Id) }
                }).ConfigureAwait(false);
            return registry;
        }

        /// <summary>
        /// Let the registries that are added from now on take their key from a secret that a Harbor holds.
        /// </summary>
        /// <param name="secretId">The secret, or null for a key of the Admiral again.</param>
        public void UseKey(string? secretId)
        {
            _SecretId = secretId;
            _OnHarbor = secretId != null;
        }

        /// <summary>
        /// Start a release and approve the version it proposes.
        /// </summary>
        /// <param name="dryRun">Whether it pushes nothing.</param>
        /// <returns>The release.</returns>
        public async Task<string> ReleaseAsync(bool dryRun = false)
        {
            ReleaseRun run = (await Admin.Releases.StartAsync(new ReleaseStartRequest { VesselId = Repository.Vessel.Id, EmployeeId = Publisher.Id, DryRun = dryRun }).ConfigureAwait(false))!;
            if (dryRun) return run.ReleaseId;
            run = await RestAsync(run.ReleaseId).ConfigureAwait(false);
            if (run.State != ReleaseRunStateEnum.WaitingForPerson || run.ApprovalId == null) throw new InvalidOperationException("no version was asked for: " + Describe(run));
            await Admin.ReleaseApprovals.ApproveAsync(run.ApprovalId).ConfigureAwait(false);
            return run.ReleaseId;
        }

        /// <summary>
        /// Wait until a release is as a test wants it. The sweep runs every second here.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="wanted">What to wait for.</param>
        /// <param name="seconds">How long.</param>
        /// <returns>The release.</returns>
        public async Task<ReleaseRun> UntilAsync(string releaseId, Func<ReleaseRun, bool> wanted, int seconds = 90)
        {
            ArgumentNullException.ThrowIfNull(wanted);
            ReleaseRun? run = null;
            Stopwatch watch = Stopwatch.StartNew();
            while (watch.Elapsed < TimeSpan.FromSeconds(seconds))
            {
                run = await ReadAsync(releaseId).ConfigureAwait(false);
                if (wanted(run)) return run;
                if (Captains.Errors.Any(e => !e.Contains("CanceledException", StringComparison.Ordinal))) break;
                await Server.Server!.Components.Releases!.SweepAsync().ConfigureAwait(false);
                await Task.Delay(300).ConfigureAwait(false);
            }

            throw new TimeoutException("The release did not get there: " + Describe(run) + " " + String.Join("; ", Captains.Errors) + " " + String.Join("; ", Asked));
        }

        /// <summary>
        /// Wait until a release ended or waits for a person.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <returns>The release.</returns>
        public Task<ReleaseRun> RestAsync(string releaseId)
        {
            return UntilAsync(releaseId, r => r.State != ReleaseRunStateEnum.Running);
        }

        /// <summary>
        /// The release as it is stored.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <returns>The release.</returns>
        public async Task<ReleaseRun> ReadAsync(string releaseId)
        {
            return (await Server.Server!.Database.ReleaseRuns.ReadAsync(releaseId).ConfigureAwait(false))!;
        }

        /// <summary>
        /// The publish intents of a release.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <returns>The intents.</returns>
        public Task<List<PublishIntent>> IntentsAsync(string releaseId)
        {
            return Server.Server!.Database.PublishIntents.EnumerateByReleaseAsync(releaseId);
        }

        /// <summary>
        /// End the Admiral and start it again on the same data.
        /// </summary>
        /// <param name="change">Runs while it is stopped.</param>
        /// <returns>Task.</returns>
        public async Task RestartAsync(Action? change = null)
        {
            _Ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Server.Stop();
            change?.Invoke();
            Crash.Point = null;
            using IDisposable crashes = Armada.Core.Services.CrashPoints.Install(Crash);
            await Server.StartAgainAsync().ConfigureAwait(false);
            Attach();
            _Ready.TrySetResult();
        }

        /// <summary>
        /// Let the time pass in which a registry may still answer for a push that stopped.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <returns>Task.</returns>
        public async Task LaterAsync(string releaseId)
        {
            using System.Data.Common.DbConnection connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + Path.Combine(_Directory, "armada.db"));
            await connection.OpenAsync().ConfigureAwait(false);
            using System.Data.Common.DbCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE publish_intents SET push_started_utc = '2026-01-01T00:00:00.0000000Z' WHERE push_started_utc IS NOT NULL AND release_id = '" + releaseId + "'; UPDATE release_runs SET next_check_utc = NULL WHERE release_id = '" + releaseId + "';";
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Ask Armada whether a captain may run a command, as the hook of its CLI does.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="command">The command.</param>
        /// <returns>Whether it may, and the answer.</returns>
        public async Task<CliPermissionPromptOutcome> AskAsync(ScriptedCaptainRun run, string command)
        {
            ArgumentNullException.ThrowIfNull(run);
            if (run.AskedOverMcp)
            {
                ScriptedCaptainCall call = await run.CallAsync("cli_permission_prompt", new { tool_name = "Bash", input = new { command } }).ConfigureAwait(false);
                bool allowed = run.AsksEveryTool && !call.IsError && call.Text.Contains("\"allow\"", StringComparison.Ordinal);
                Asked.Add(command + ": " + (allowed ? "allowed" : "denied, " + call.Text));
                return new CliPermissionPromptOutcome { Allowed = allowed, Message = call.Text };
            }

            Captain captain = (await Server.Server!.Database.Captains.ReadByNameAsync(run.CaptainName).ConfigureAwait(false))!;
            CliPermissionPromptOutcome outcome = await Server.Server.Components.CliPermissions.PromptAsync(new CliPermissionPromptContext
            {
                TenantId = captain.TenantId, UserId = captain.UserId, CaptainId = captain.Id, Runtime = captain.Runtime, MissionId = await MissionOfAsync(captain.Id).ConfigureAwait(false), WorkingDirectory = run.WorkingDirectory, EmployeeId = Publisher.Id
            }, "Bash", JsonSerializer.Serialize(new { command })).ConfigureAwait(false);
            Asked.Add(command + ": " + (outcome.Allowed ? "allowed" : "denied, " + outcome.Message));
            return outcome;
        }

        /// <summary>
        /// Run a command of a captain with the variables of its launch.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <param name="command">The command.</param>
        /// <returns>Exit code and output in one text.</returns>
        public static async Task<string> ShellAsync(ScriptedCaptainRun run, string command)
        {
            ArgumentNullException.ThrowIfNull(run);
            TestTemp.RequireInside(run.WorkingDirectory);
            bool windows = OperatingSystem.IsWindows();
            ProcessStartInfo start = new ProcessStartInfo(windows ? "cmd.exe" : "/bin/sh") { WorkingDirectory = run.WorkingDirectory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (string argument in windows ? new[] { "/d", "/c", command } : new[] { "-c", command }) start.ArgumentList.Add(argument);
            foreach (KeyValuePair<string, string> variable in run.Environment) start.Environment[variable.Key] = variable.Value;
            // "~" is never the home directory of whoever runs the tests.
            start.Environment["HOME"] = run.WorkingDirectory;
            using Process process = Process.Start(start)!;
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync(run.Token).ConfigureAwait(false);
            return process.ExitCode + " " + await output.ConfigureAwait(false) + await error.ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (!_Borrowed)
            {
                Admin?.Dispose();
                Server?.Dispose();
            }

            Host.Dispose();
        }

        private async Task<string?> MissionOfAsync(string captainId)
        {
            List<Mission> missions = await Server.Server!.Database.Missions.EnumerateByCaptainAsync(captainId).ConfigureAwait(false);
            return missions.Where(m => !MissionStateMachine.IsTerminal(m.Status)).OrderByDescending(m => m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Assigned).FirstOrDefault()?.Id;
        }

        private static string RegistryVariable(RegistryKindEnum kind)
        {
            return kind == RegistryKindEnum.PyPi ? "TWINE_PASSWORD" : kind == RegistryKindEnum.Npm ? "NPM_TOKEN" : "REGISTRY_TOKEN";
        }

        private static string Describe(ReleaseRun? run)
        {
            return run == null ? "(none)" : run.Stage + " " + run.State + ": " + run.Message;
        }

        private void Attach()
        {
            Captains.Install(Server.Server!);
            // A mission that ends wakes its release, and that flow can be stopped as well.
            Func<Mission, MissionStatusEnum, string, Task>? told = Server.Server!.Components.Transitions.StatusChanged;
            Server.Server.Components.Transitions.StatusChanged = async (mission, previous, message) =>
            {
                using IDisposable crashes = Armada.Core.Services.CrashPoints.Install(Crash);
                if (told != null) await told(mission, previous, message).ConfigureAwait(false);
            };
            Admin?.Dispose();
            Admin = new ArmadaClient(new ArmadaClientOptions { BaseUrl = Server.BaseUrl, BearerToken = Server.Admin.Session, Elevation = Server.Admin.Elevation });
        }

        private void GitInCheckout(params string[] args)
        {
            if (LiveServerSetup.Git(Repository.WorkingDirectory, out string output, args) != 0) throw new InvalidOperationException("git " + String.Join(" ", args) + ": " + output);
        }

        /// <summary>
        /// What the mission of a run asks for.
        /// </summary>
        /// <param name="run">The run.</param>
        /// <returns>The description of its mission.</returns>
        public async Task<string> BriefAsync(ScriptedCaptainRun run)
        {
            ArgumentNullException.ThrowIfNull(run);
            Captain captain = (await Server.Server!.Database.Captains.ReadByNameAsync(run.CaptainName).ConfigureAwait(false))!;
            string? mission = await MissionOfAsync(captain.Id).ConfigureAwait(false);
            return (mission == null ? null : await Server.Server.Database.Missions.ReadAsync(mission).ConfigureAwait(false))?.Description ?? "";
        }

        private async Task PublisherAsync(ScriptedCaptainRun run)
        {
            // A restarted Admiral launches waiting work while it still starts, and this asks the rig's server and client.
            await _Ready.Task.WaitAsync(run.Token).ConfigureAwait(false);
            string brief = await BriefAsync(run).ConfigureAwait(false);
            if (brief.Contains("Check the proposed version", StringComparison.Ordinal))
            {
                string version = Regex.Match(brief, @"Proposed: ([0-9.]+)\. ").Groups[1].Value;
                if (BeforePrepare != null) await BeforePrepare(run).ConfigureAwait(false);
                await SubmitAsync(run, new { version, versionReason = "A feature and nothing that breaks callers.", notes = PrepareNotes != null ? PrepareNotes(version) : "Adds a feature.", summary = "The number fits.", artifacts = Array.Empty<object>(), evidence = Array.Empty<string>() }).ConfigureAwait(false);
                return;
            }

            if (BeforePublish != null) await BeforePublish(run).ConfigureAwait(false);
            List<string> evidence = new List<string>();
            if (!Idle)
            {
                foreach (string script in _Script.Matches(brief).Select(m => m.Value).Distinct())
                    evidence.Add((await AskAsync(run, script).ConfigureAwait(false)).Allowed ? await ShellAsync(run, script).ConfigureAwait(false) : "refused");
                if (brief.Contains("publish_package", StringComparison.Ordinal))
                {
                    foreach (string intent in _Intent.Matches(brief).Select(m => m.Value).Distinct())
                    {
                        ScriptedCaptainCall call = await run.CallAsync("publish_package", new { intentId = intent }).ConfigureAwait(false);
                        Asked.Add("publish_package " + intent + ": " + call.Text);
                        evidence.Add(call.Text);
                    }
                }
            }

            foreach (string line in evidence) run.Say(line);
            await SubmitAsync(run, new { version = "", artifacts = Array.Empty<object>(), evidence, summary = "Ran the release commands." }).ConfigureAwait(false);
        }

        private async Task SubmitAsync(ScriptedCaptainRun run, object arguments)
        {
            ScriptedCaptainCall call = await run.CallAsync("armada_submit_release", arguments).ConfigureAwait(false);
            if (call.IsError) Captains.Errors.Enqueue("armada_submit_release: " + call.Text);
            run.Say("[ARMADA:RESULT] COMPLETE");
        }

        private Task JudgeAsync(ScriptedCaptainRun run)
        {
            List<string> lines = new List<string>();
            foreach (string section in DutyCatalog.For(DutyEnum.Judge).RequiredSections) lines.AddRange(new[] { "## " + section, "Read package.json and ran the build; the release holds what the plan says." });
            if (Verdict != "PASS") lines.AddRange(new[] { "## Affected Case", "File: package.json:1", "Expected: the packed file is the built one. Actual: it is not. Correction: build it again." });
            if (Verdict == "SPEC_CONFLICT") lines.AddRange(new[] { "## Spec Conflict", "The brief says the release commit adds only the version, and the repository already held the bump." });
            foreach (string line in lines) run.Say(line);
            run.Say("[ARMADA:VERDICT] " + Verdict);
            return Task.CompletedTask;
        }

        private const string BuildScript = """
            import base64, gzip, hashlib, io, json, os, tarfile, zipfile
            version = json.load(open("package.json"))["version"]
            os.makedirs("dist", exist_ok=True)

            def tar(files):
                raw = io.BytesIO()
                with tarfile.open(fileobj=raw, mode="w", format=tarfile.USTAR_FORMAT) as out:
                    for name in sorted(files):
                        info = tarfile.TarInfo(name)
                        info.size = len(files[name])
                        out.addfile(info, io.BytesIO(files[name]))
                return raw.getvalue()

            def archive(path, files):
                with zipfile.ZipFile(path, "w") as out:
                    for name in files:
                        out.writestr(zipfile.ZipInfo(name, (2026, 1, 1, 0, 0, 0)), files[name])

            def save(path, data):
                with open(path, "wb") as out:
                    out.write(data)

            save("dist/release-rig-%s.tgz" % version, gzip.compress(tar({
                "package/package.json": json.dumps({"name": "release-rig", "version": version, "main": "index.js"}).encode(),
                "package/index.js": b"module.exports = 1;"}), mtime=0))

            archive("dist/Release.Rig.%s.nupkg" % version, {
                "Release.Rig.nuspec": "<?xml version=\"1.0\"?><package xmlns=\"http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd\"><metadata><id>Release.Rig</id><version>%s</version><authors>a</authors><description>d</description></metadata></package>" % version,
                "[Content_Types].xml": "<?xml version=\"1.0\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"nuspec\" ContentType=\"application/octet\"/><Default Extension=\"txt\" ContentType=\"application/octet\"/></Types>",
                "readme.txt": "hello"})

            about = "Metadata-Version: 2.1\nName: release-rig\nVersion: %s\n" % version
            info = "release_rig-%s.dist-info/" % version
            wheel = {"release_rig/__init__.py": "value = 1\n", info + "METADATA": about, info + "WHEEL": "Wheel-Version: 1.0\nGenerator: rig\nRoot-Is-Purelib: true\nTag: py3-none-any\n"}
            record = "".join("%s,sha256=%s,%d\n" % (n, base64.urlsafe_b64encode(hashlib.sha256(d.encode()).digest()).decode().rstrip("="), len(d)) for n, d in wheel.items())
            wheel[info + "RECORD"] = record + info + "RECORD,,\n"
            archive("dist/release_rig-%s-py3-none-any.whl" % version, wheel)
            save("dist/release_rig-%s.tar.gz" % version, gzip.compress(tar({"release_rig-%s/PKG-INFO" % version: about.encode()}), mtime=0))

            blobs = {"oci-layout": b"{\"imageLayoutVersion\":\"1.0.0\"}"}
            def blob(data):
                digest = hashlib.sha256(data).hexdigest()
                blobs["blobs/sha256/" + digest] = data
                return "sha256:" + digest
            manifest, entries = "application/vnd.oci.image.manifest.v1+json", []
            for platform in ("amd64", "arm64"):
                layer = gzip.compress(tar({"hello.txt": (version + " " + platform).encode()}), mtime=0)
                config = json.dumps({"architecture": platform, "os": "linux"}).encode()
                body = json.dumps({"schemaVersion": 2, "mediaType": manifest,
                    "config": {"mediaType": "application/vnd.oci.image.config.v1+json", "digest": blob(config), "size": len(config)},
                    "layers": [{"mediaType": "application/vnd.oci.image.layer.v1.tar+gzip", "digest": blob(layer), "size": len(layer)}]}).encode()
                entries.append({"mediaType": manifest, "digest": blob(body), "size": len(body), "platform": {"architecture": platform, "os": "linux"}})
            index = json.dumps({"schemaVersion": 2, "mediaType": "application/vnd.oci.image.index.v1+json", "manifests": entries}).encode()
            blobs["index.json"] = json.dumps({"schemaVersion": 2, "manifests": [{"mediaType": "application/vnd.oci.image.index.v1+json", "digest": blob(index), "size": len(index)}]}).encode()
            save("dist/release-rig-%s.oci.tar" % version, tar(blobs))
            """;
    }
}
