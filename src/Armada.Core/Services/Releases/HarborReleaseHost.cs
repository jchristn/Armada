namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;

    /// <summary>
    /// Releases on a connected Harbor, over its link (AG-8.22). Only the names of keys and redacted output cross it.
    /// </summary>
    public sealed class HarborReleaseHost : IReleaseHost, IHostCommandExecutor
    {
        #region Private-Members

        private const int _StepMs = 120000;
        private const int _OpenMs = 900000;
        private const int _GraceMs = 60000;
        private readonly HarborConnectionManager _Harbors;
        private readonly RemoteHostCommandExecutor _Git;
        private readonly string _HarborId;
        private readonly string _TenantId;
        private readonly int _CommandMs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harbors">Connected Harbors.</param>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="tenantId">Tenant of the release. The caller checked that the Harbor is its own.</param>
        /// <param name="windows">Whether the Harbor runs on Windows.</param>
        /// <param name="commandMinutes">Minutes one command may run.</param>
        /// <exception cref="ArgumentNullException">An argument is null or empty.</exception>
        public HarborReleaseHost(HarborConnectionManager harbors, string harborId, string tenantId, bool windows, int commandMinutes)
        {
            _Harbors = harbors ?? throw new ArgumentNullException(nameof(harbors));
            _HarborId = String.IsNullOrWhiteSpace(harborId) ? throw new ArgumentNullException(nameof(harborId)) : harborId;
            _TenantId = tenantId ?? throw new ArgumentNullException(nameof(tenantId));
            _Git = new RemoteHostCommandExecutor(harbors, harborId);
            _CommandMs = commandMinutes * 60000;
            Windows = windows;
        }

        #endregion

        #region Public-Members

        /// <inheritdoc />
        public string? HarborId => _HarborId;

        /// <inheritdoc />
        public bool Windows { get; }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The Harbor's repository of a vessel, with the newest commits and tags.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The repository.</returns>
        public async Task<ReleaseRepository> OpenAsync(Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            HarborReleaseResult opened = await MustAsync(new HarborReleaseRequest
            {
                Operation = HarborReleaseOperationEnum.Open, VesselId = vessel.Id, VesselName = vessel.Name, RepoUrl = vessel.RepoUrl, DefaultBranch = vessel.DefaultBranch
            }, _OpenMs, token).ConfigureAwait(false);
            return new ReleaseRepository(opened.Path!, this, this);
        }

        /// <summary>
        /// Run git on the Harbor.
        /// </summary>
        /// <param name="request">The command.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ReleaseHostAwayException">Thrown when the Harbor cannot be reached.</exception>
        public async Task<HostCommandResult> RunAsync(HostCommandRequest request, CancellationToken token = default)
        {
            try
            {
                return await _Git.RunAsync(request, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                throw Away(ex.Message);
            }
        }

        /// <inheritdoc />
        public async Task<string> CreateDirectoryAsync(string releaseId, string folder, CancellationToken token = default)
        {
            return (await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.CreateDirectory, ReleaseId = releaseId, Folder = folder }, _StepMs, token).ConfigureAwait(false)).Path!;
        }

        /// <inheritdoc />
        public Task RemoveDirectoryAsync(string directory, CancellationToken token = default)
        {
            return MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.RemoveDirectory, Directory = directory }, _StepMs, token);
        }

        /// <inheritdoc />
        public async Task<List<string>> ListAsync(string directory, CancellationToken token = default)
        {
            return (await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.List, Directory = directory }, _StepMs, token).ConfigureAwait(false)).Files ?? new List<string>();
        }

        /// <inheritdoc />
        public async Task<byte[]?> ReadAsync(string directory, string file, CancellationToken token = default)
        {
            byte[]? data = null;
            int at = 0;
            do
            {
                HarborReleaseResult part = await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Read, Directory = directory, FileName = file, Offset = at }, _StepMs, token).ConfigureAwait(false);
                if (part.Data == null) return null;
                data ??= new byte[part.Size];
                if (part.Size != data.Length || part.Data.Length > data.Length - at || part.Data.Length == 0 && at < data.Length) throw new InvalidOperationException(file + " changed while it was read.");
                part.Data.CopyTo(data, at);
                at += part.Data.Length;
            }
            while (at < data.Length);
            return data;
        }

        /// <inheritdoc />
        public async Task WriteAsync(string directory, string file, byte[] data, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(data);
            int at = 0;
            do
            {
                byte[] part = data.AsSpan(at, Math.Min(HarborReleaseHandler.MaxPart, data.Length - at)).ToArray();
                await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Write, Directory = directory, FileName = file, Offset = at, Data = part }, _StepMs, token).ConfigureAwait(false);
                at += part.Length;
            }
            while (at < data.Length);
        }

        /// <inheritdoc />
        public async Task<HostCommandResult> RunAsync(ReleaseHostCommand command, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(command);
            if (command.Key?.Value != null) throw new ArgumentException("The value of a key is not sent to a Harbor.", nameof(command));
            int timeout = command.TimeoutMs > 0 ? command.TimeoutMs : _CommandMs;
            HarborReleaseResult result = await MustAsync(new HarborReleaseRequest
            {
                Operation = HarborReleaseOperationEnum.Run, Directory = command.Directory, Command = command.Command, TimeoutMs = timeout, Environment = command.Environment,
                Registry = command.Registry, ForPush = command.ForPush, Secret = command.Key?.Held, RunId = command.RunId
            }, timeout + _GraceMs, token).ConfigureAwait(false);
            HarborReleaseOutput output = result.Outputs.Single();
            return new HostCommandResult { ExitCode = output.ExitCode, StandardOutput = output.StandardOutput, StandardError = output.StandardError, TimedOut = output.TimedOut };
        }

        /// <summary>
        /// Write the scripts and the home directory of a Publish stage next to its files.
        /// </summary>
        /// <param name="workspace">The workspace of the mission.</param>
        /// <param name="registry">The registry.</param>
        /// <param name="steps">The steps, whose files are there.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public Task StageAsync(string workspace, PackageRegistry registry, List<PublishStep> steps, CancellationToken token = default)
        {
            return MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Stage, Directory = workspace, Registry = registry, Steps = steps }, _StepMs, token);
        }

        /// <summary>
        /// Compare a script and its file with what Armada wrote.
        /// </summary>
        /// <param name="workspace">The workspace of the mission.</param>
        /// <param name="step">The step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What differs, or null.</returns>
        public async Task<string?> DifferenceAsync(string workspace, PublishStep step, CancellationToken token = default)
        {
            return (await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Check, Directory = workspace, Steps = new List<PublishStep> { step } }, _StepMs, token).ConfigureAwait(false)).Difference;
        }

        /// <summary>
        /// Remove the scripts and the home directory of a Publish stage that ended.
        /// </summary>
        /// <param name="workspace">The workspace of the mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public Task ClearAsync(string workspace, CancellationToken token = default)
        {
            return MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Clear, Directory = workspace }, _StepMs, token);
        }

        /// <summary>
        /// Push the files of one publish intent. The Harbor begins each push once, also when it is asked again.
        /// </summary>
        /// <param name="push">The push.</param>
        /// <returns>What came of it. Its Error says that nothing was begun.</returns>
        /// <exception cref="ReleaseHostAwayException">Thrown when no answer came. The push may have begun.</exception>
        public Task<HarborReleaseResult> PushAsync(HarborReleaseRequest push)
        {
            ArgumentNullException.ThrowIfNull(push);
            push.Operation = HarborReleaseOperationEnum.Push;
            push.TimeoutMs = _CommandMs;
            return SendAsync(push, _CommandMs * (push.Steps?.Count ?? 1) + _GraceMs, CancellationToken.None);
        }

        /// <summary>
        /// Delete the tag of a container image.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="version">Version.</param>
        /// <param name="key">The key, or null.</param>
        /// <param name="runId">The release it is for.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the registry answered.</returns>
        public async Task<HarborReleaseOutput> DeleteTagAsync(PackageRegistry registry, string package, string version, ReleaseKey? key, string runId, CancellationToken token = default)
        {
            return (await MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.DeleteTag, Registry = registry, Package = package, Version = version, Secret = key?.Held, RunId = runId }, _StepMs, token).ConfigureAwait(false)).Outputs.Single();
        }

        /// <summary>
        /// Close pushes, so that none of them can begin any more, and ask what became of them.
        /// </summary>
        /// <param name="pushIds">The pushes.</param>
        /// <param name="missionId">The Publish mission whose process is stopped, or null.</param>
        /// <param name="workspace">Its workspace, which loses its scripts, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the Harbor knows.</returns>
        public Task<HarborReleaseResult> SettleAsync(List<string> pushIds, string? missionId, string? workspace, CancellationToken token = default)
        {
            return MustAsync(new HarborReleaseRequest { Operation = HarborReleaseOperationEnum.Settle, PushIds = pushIds, MissionId = missionId, Directory = workspace }, _StepMs, token);
        }

        #endregion

        #region Private-Methods

        private ReleaseHostAwayException Away(string why)
        {
            return new ReleaseHostAwayException("The release waits for Harbor " + _Harbors.Describe(_HarborId) + ", where it runs: " + why);
        }

        private async Task<HarborReleaseResult> SendAsync(HarborReleaseRequest request, int timeoutMs, CancellationToken token)
        {
            request.TenantId = _TenantId;
            try
            {
                return await _Harbors.SendReleaseAsync(_HarborId, request, timeoutMs, token).ConfigureAwait(false) ?? throw Away("it did not answer in time.");
            }
            catch (InvalidOperationException ex)
            {
                throw Away(ex.Message);
            }
        }

        private async Task<HarborReleaseResult> MustAsync(HarborReleaseRequest request, int timeoutMs, CancellationToken token)
        {
            HarborReleaseResult result = await SendAsync(request, timeoutMs, token).ConfigureAwait(false);
            if (result.Error == null) return result;
            if (result.KeyProblem) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The key could not be used on Harbor " + _Harbors.Describe(_HarborId) + ": " + result.Error);
            throw new InvalidOperationException("Harbor " + _Harbors.Describe(_HarborId) + ": " + result.Error);
        }

        #endregion
    }
}
