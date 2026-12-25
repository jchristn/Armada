namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using SyslogLogging;

    /// <summary>
    /// A Harbor of a <see cref="ReleaseRig"/> that has the checkout of its repository and can hold the registry key. Only its store of
    /// secrets is a test double; its release handler, dock manager and job runner are the real ones.
    /// </summary>
    public sealed class ReleaseHarbor : IDisposable
    {
        /// <summary>
        /// Identifier of the Harbor.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// Everything this Harbor keeps.
        /// </summary>
        public string Root { get; }

        /// <summary>
        /// Stops this Harbor at a point of its code.
        /// </summary>
        public ReleaseCrash Crash { get; } = new ReleaseCrash();

        /// <summary>
        /// Every request and answer about a release, as it crossed the link.
        /// </summary>
        public ConcurrentQueue<string> Crossed { get; } = new ConcurrentQueue<string>();

        /// <summary>
        /// The steps that were asked for.
        /// </summary>
        public ConcurrentQueue<HarborReleaseOperationEnum> Steps { get; } = new ConcurrentQueue<HarborReleaseOperationEnum>();

        /// <summary>
        /// Runs after a step and before its answer leaves, or null.
        /// </summary>
        public Func<HarborReleaseRequest, Task>? BeforeAnswer { get; set; } = null;

        /// <summary>
        /// Capability flags this Harbor does not send, as an older one.
        /// </summary>
        public HashSet<string> Without { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// The clock of its record of pushes.
        /// </summary>
        public SettableTimeProvider Clock { get; } = new SettableTimeProvider();

        private static readonly Regex _Mission = new Regex("(msn|swk)_[a-z0-9]+_[A-Za-z0-9]+", RegexOptions.CultureInvariant);
        private readonly ReleaseRig _Rig;
        private readonly LoggingModule _Logging = LocalLogging.Create(true);
        private readonly HostSecretStore _Store;
        private InProcessHarbor? _Link = null;
        private HarborReleaseHandler? _Handler = null;

        private ReleaseHarbor(ReleaseRig rig, string id)
        {
            _Rig = rig;
            Id = id;
            Root = TestTemp.NewDirectory("release-harbor");
            _Logging.Settings.EnableConsole = false;
            string held = Path.Combine(Root, "held");
            Directory.CreateDirectory(held);
            _Store = new HostSecretStore(held, new SecretProtector(new MasterKeyProvider(new MemoryCredentialStore(), "held", Path.Combine(held, "held.key"))));
        }

        /// <summary>
        /// Register a Harbor of the default tenant and connect it.
        /// </summary>
        /// <param name="rig">The rig.</param>
        /// <returns>The Harbor.</returns>
        public static Task<ReleaseHarbor> StartAsync(ReleaseRig rig)
        {
            return StartAsync(rig, "hbr_release", Constants.DefaultTenantId);
        }

        /// <summary>
        /// Register a Harbor and connect it.
        /// </summary>
        /// <param name="rig">The rig.</param>
        /// <param name="id">Identifier.</param>
        /// <param name="tenantId">Tenant that owns it, or null for a shared one.</param>
        /// <param name="without">Capability flags it does not send.</param>
        /// <returns>The Harbor.</returns>
        public static async Task<ReleaseHarbor> StartAsync(ReleaseRig rig, string id, string? tenantId, params string[] without)
        {
            ArgumentNullException.ThrowIfNull(rig);
            ReleaseHarbor harbor = new ReleaseHarbor(rig, id);
            harbor.Without.UnionWith(without);
            await rig.Server.Server!.Database.Harbors.CreateAsync(new Harbor { Id = id, Name = id, TenantId = tenantId, UserId = tenantId == null ? null : Constants.DefaultUserId }).ConfigureAwait(false);
            await harbor.ConnectAsync().ConfigureAwait(false);
            return harbor;
        }

        /// <summary>
        /// Make the registry key of the rig a secret that only this Harbor holds.
        /// </summary>
        /// <param name="name">Name of the secret.</param>
        /// <returns>The secret.</returns>
        public async Task<Secret> HoldKeyAsync(string name = "harbor-key")
        {
            Secret secret = await _Rig.Server.Server!.Components!.SecretStore.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = name, Kind = SecretKindEnum.RegistryKey, HarborId = Id }, null, Constants.DefaultUserId).ConfigureAwait(false);
            await _Store.ApplyAsync(new HarborHeldSecretList { Secrets = new List<HarborHeldSecretInfo> { new HarborHeldSecretInfo { SecretId = secret.Id, Name = name } } }).ConfigureAwait(false);
            await _Store.SetAsync(name, ReleaseRig.Canary, null).ConfigureAwait(false);
            return secret;
        }

        /// <summary>
        /// Connect, as a Harbor that just started does. Only its files are left of an earlier run.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task ConnectAsync()
        {
            HarborDockSettings settings = new HarborDockSettings { DocksDirectory = Path.Combine(Root, "docks"), ReposDirectory = Path.Combine(Root, "repos") };
            settings.Repositories.Add(new HarborRepositoryMapping { Vessel = _Rig.Repository.Vessel.Id, Path = _Rig.Repository.WorkingDirectory });
            SecretProviderSet providers = HeldSecretProvider.ForHarbor(Id, _Store, new[] { Root }, (tenant, request, token) => throw new InvalidOperationException("no vault here"));
            SecretMaterialBuilder secrets = new SecretMaterialBuilder(providers);
            LocalHostCommandExecutor commands = new LocalHostCommandExecutor { Secrets = secrets };
            HarborDockManager docks = new HarborDockManager(() => settings, _Logging, commands);
            ArmadaSettings own = new ArmadaSettings();
            own.Publishing.LoopbackOnly = true;
            HarborReleaseHandler handler = new HarborReleaseHandler(providers, own, docks, new HarborPushLedger(Path.Combine(Root, "release-pushes.json"), Clock), commands);
            HarborRegistryProbeHandler probes = new HarborRegistryProbeHandler(providers, own);
            AgentRuntimeFactory runtimes = new AgentRuntimeFactory(_Logging);
            runtimes.Override(AgentRuntimeEnum.ClaudeCode, () => _Rig.Captains.OnHarbor(_Logging, CaptainOf));
            LocalHarborJobRunner jobs = new LocalHarborJobRunner(_Logging, runtimes, Path.Combine(Root, "scratch")) { Secrets = secrets };
            List<string> capabilities = new List<string> { "ClaudeCode", "git" };
            _Handler = handler;
            _Link = await InProcessHarbor.ConnectAsync(_Rig.Server.Server!.HarborConnections, Id, (await _Rig.Server.Server.Database.Harbors.ReadAsync(Id).ConfigureAwait(false))!.TenantId, Constants.DefaultUserId, runtimes, capabilities, _Logging, commands, jobs, docks, configure: client =>
            {
                handler.StopMission = client.StopMissionAsync;
                client.RegistryProbes = probes.HandleAsync;
                client.CommitChecks = new HarborCommitCheckHandler(providers).HandleAsync;
                client.Releases = (request, token) => AnswerAsync(handler, request, token);
            }, without: Without).ConfigureAwait(false);
        }

        /// <summary>
        /// Close the link. What runs here goes on.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task DropAsync()
        {
            InProcessHarbor? link = _Link;
            _Link = null;
            if (link != null) await link.DisconnectAsync().ConfigureAwait(false);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            DropAsync().GetAwaiter().GetResult();
            _Handler?.Dispose();
        }

        // A Harbor is not told the captain's name, so the test looks up whose mission it is.
        private string CaptainOf(string text)
        {
            Armada.Core.Database.DatabaseDriver database = _Rig.Server.Server!.Database;
            foreach (Match match in _Mission.Matches(text))
            {
                string? id = match.Value.StartsWith("swk_", StringComparison.Ordinal) ? database.ScratchWorkspaces.ReadAsync(Constants.DefaultTenantId, match.Value).GetAwaiter().GetResult()?.MissionId : match.Value;
                Mission? mission = id == null ? null : database.Missions.ReadAsync(id).GetAwaiter().GetResult();
                if (mission?.CaptainId != null) return database.Captains.ReadAsync(mission.CaptainId).GetAwaiter().GetResult()!.Name;
            }

            throw new InvalidOperationException("no captain has a mission in " + text);
        }

        private async Task<HarborReleaseResult> AnswerAsync(HarborReleaseHandler handler, HarborReleaseRequest request, CancellationToken token)
        {
            using IDisposable crashes = Armada.Core.Services.CrashPoints.Install(Crash);
            Steps.Enqueue(request.Operation);
            Crossed.Enqueue(JsonSerializer.Serialize(request));
            HarborReleaseResult result = await handler.HandleAsync(request, token).ConfigureAwait(false);
            Crossed.Enqueue(JsonSerializer.Serialize(result));
            if (BeforeAnswer != null) await BeforeAnswer(request).ConfigureAwait(false);
            return result;
        }
    }
}
