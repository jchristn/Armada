namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;

    /// <summary>
    /// The Harbor's side of a release (AG-8.22). It works only in directories it made itself, reads a key on its own host, takes
    /// the key out of everything it answers, and begins each push once.
    /// </summary>
    public sealed class HarborReleaseHandler : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Folder under the docks folder that holds the directories of releases.
        /// </summary>
        public const string FolderName = "_releases";

        /// <summary>
        /// Most bytes of one part of a file.
        /// </summary>
        public const int MaxPart = 4 * 1024 * 1024;

        /// <summary>
        /// Stops the process of a mission on this Harbor. It answers whether one was running.
        /// </summary>
        public Func<string, CancellationToken, Task<bool>>? StopMission { get; set; } = null;

        #endregion

        #region Private-Members

        private const int _MaxFiles = 200000;
        private static readonly Regex _Script = new Regex(@"\Apublish-\d+\.(sh|cmd)\z", RegexOptions.CultureInvariant);
        private readonly ISecretProvider _Secrets;
        private readonly HarborDockManager _Docks;
        private readonly HarborPushLedger _Ledger;
        private readonly IHostCommandExecutor _Commands;
        private readonly RegistryHttp _Http;
        private readonly ConcurrentDictionary<string, HarborReleaseWork> _Work = new ConcurrentDictionary<string, HarborReleaseWork>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="secrets">The secrets this Harbor reads.</param>
        /// <param name="settings">Settings of the requests to registries.</param>
        /// <param name="docks">Finds repositories and names the docks folder.</param>
        /// <param name="ledger">The pushes that began here.</param>
        /// <param name="commands">Runs commands here, or null for this computer's own.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public HarborReleaseHandler(ISecretProvider secrets, ArmadaSettings settings, HarborDockManager docks, HarborPushLedger ledger, IHostCommandExecutor? commands = null)
        {
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            ArgumentNullException.ThrowIfNull(settings);
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            _Commands = commands ?? new LocalHostCommandExecutor();
            _Http = new RegistryHttp(settings);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Carry out one step. It never throws for a step it cannot do: the answer says why.
        /// </summary>
        /// <param name="request">The step.</param>
        /// <param name="token">Cancellation token. A push that began does not stop for it.</param>
        /// <returns>The answer, without the key.</returns>
        /// <exception cref="ArgumentNullException">request is null.</exception>
        public async Task<HarborReleaseResult> HandleAsync(HarborReleaseRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            HarborReleaseResult result;
            try
            {
                result = await DoAsync(request, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is ArgumentException || ex is ReleaseBlockedException || ex is GitCommandException || ex is TimeoutException || ex is System.ComponentModel.Win32Exception)
            {
                result = Refuse(Clean(ex.Message));
            }

            result.RequestId = request.RequestId;
            result.Windows = OperatingSystem.IsWindows();
            return result;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Http.Dispose();
        }

        #endregion

        #region Private-Methods

        private static HarborReleaseResult Refuse(string error)
        {
            return new HarborReleaseResult { Error = error };
        }

        private static string Clean(string? text)
        {
            return SecretRedactor.Redact(DeliveredSecrets.Redact(text ?? "") ?? "");
        }

        private async Task<HarborReleaseResult> DoAsync(HarborReleaseRequest request, CancellationToken token)
        {
            string root = Path.Combine(_Docks.DocksDirectory(), FolderName);
            Directory.CreateDirectory(root);
            LocalReleaseHost host = new LocalReleaseHost(root, _Commands);
            switch (request.Operation)
            {
                case HarborReleaseOperationEnum.Open:
                    return new HarborReleaseResult { Path = await _Docks.OpenForReleaseAsync(request.VesselId ?? "", request.VesselName ?? "", request.RepoUrl, request.DefaultBranch ?? "main", token).ConfigureAwait(false) };
                case HarborReleaseOperationEnum.CreateDirectory:
                    string made = Path.Combine(root, HarborRepositoryLocator.SafeName(request.ReleaseId ?? ""), HarborRepositoryLocator.SafeName(request.Folder ?? ""));
                    await StopWorkAsync(made).ConfigureAwait(false);
                    return new HarborReleaseResult { Path = await host.CreateDirectoryAsync(request.ReleaseId ?? "", request.Folder ?? "", token).ConfigureAwait(false) };
                case HarborReleaseOperationEnum.RemoveDirectory:
                    string gone = DirectoryOf(request, false);
                    await StopWorkAsync(gone).ConfigureAwait(false);
                    await host.RemoveDirectoryAsync(gone, token).ConfigureAwait(false);
                    return new HarborReleaseResult();
                case HarborReleaseOperationEnum.List:
                    List<string> files = await host.ListAsync(DirectoryOf(request, false), token).ConfigureAwait(false);
                    return files.Count > _MaxFiles ? Refuse("The directory holds more than " + _MaxFiles + " files.") : new HarborReleaseResult { Files = files };
                case HarborReleaseOperationEnum.Read:
                    return await ReadAsync(FileOf(DirectoryOf(request, false), request.FileName), request.Offset, token).ConfigureAwait(false);
                case HarborReleaseOperationEnum.Write:
                    return await WriteAsync(FileOf(DirectoryOf(request, true), request.FileName), request.Offset, request.Data ?? Array.Empty<byte>(), token).ConfigureAwait(false);
                case HarborReleaseOperationEnum.Run:
                    return await RunAsync(host, request, token).ConfigureAwait(false);
                case HarborReleaseOperationEnum.Stage:
                    string workspace = DirectoryOf(request, true);
                    await StageAsync(workspace, request).ConfigureAwait(false);
                    return new HarborReleaseResult { Path = workspace };
                case HarborReleaseOperationEnum.Check:
                    string compared = DirectoryOf(request, true);
                    return new HarborReleaseResult { Difference = PublishWorkspace.Difference(compared, StepsOf(compared, request).Single()) };
                case HarborReleaseOperationEnum.Clear:
                    Clear(request);
                    return new HarborReleaseResult();
                case HarborReleaseOperationEnum.Push:
                    return await PushAsync(host, request, token).ConfigureAwait(false);
                case HarborReleaseOperationEnum.DeleteTag:
                    return await DeleteTagAsync(request, token).ConfigureAwait(false);
                case HarborReleaseOperationEnum.Settle:
                    return await SettleAsync(request, token).ConfigureAwait(false);
                default:
                    return Refuse("This Harbor does not know the step " + request.Operation + ". Update it.");
            }
        }

        // A directory that this Harbor made for a release, or the workspace of a run, and nothing above, beside or linked out of it.
        private string DirectoryOf(HarborReleaseRequest request, bool workspace)
        {
            string directory = request.Directory ?? "";
            if (!Path.IsPathFullyQualified(directory)) throw new ArgumentException("The step names no directory of this Harbor.");
            foreach (string folder in workspace ? new[] { FolderName, HarborScratchDirectories.FolderName } : new[] { FolderName })
            {
                string root = Path.Combine(_Docks.DocksDirectory(), folder);
                if (Directory.Exists(root) && ManagedPaths.IsStrictlyUnder(directory, root)) return WorkspaceFileEngine.ResolveContainedPath(root, Path.GetRelativePath(root, directory));
            }

            throw new UnauthorizedAccessException("Refused: " + directory + " is not a directory of a release on this Harbor.");
        }

        private static string FileOf(string directory, string? file)
        {
            if (String.IsNullOrWhiteSpace(file)) throw new ArgumentException("The step names no file.");
            return WorkspaceFileEngine.ResolveContainedPath(directory, file);
        }

        private static List<PublishStep> StepsOf(string directory, HarborReleaseRequest request)
        {
            List<PublishStep> steps = request.Steps ?? new List<PublishStep>();
            if (steps.Count == 0) throw new ArgumentException("The step names no file to push.");
            foreach (PublishStep step in steps)
            {
                if (!_Script.IsMatch(step.Script)) throw new ArgumentException("Refused: " + step.Script + " is not a script of a Publish stage.");
                FileOf(directory, step.FileName);
            }

            return steps;
        }

        private async Task StopWorkAsync(string directory)
        {
            if (!_Work.TryGetValue(directory, out HarborReleaseWork? work)) return;
            if (work.Push) throw new InvalidOperationException("A push still runs in " + directory + ".");
            await work.StopAsync().ConfigureAwait(false);
        }

        private static async Task<HarborReleaseResult> ReadAsync(string path, long offset, CancellationToken token)
        {
            if (!File.Exists(path)) return new HarborReleaseResult();
            await using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            stream.Seek(offset, SeekOrigin.Begin);
            byte[] data = new byte[(int)Math.Clamp(stream.Length - offset, 0, MaxPart)];
            await stream.ReadExactlyAsync(data, token).ConfigureAwait(false);
            return new HarborReleaseResult { Data = data, Size = stream.Length };
        }

        private static async Task<HarborReleaseResult> WriteAsync(string path, long offset, byte[] data, CancellationToken token)
        {
            await using FileStream stream = new FileStream(path, offset == 0 ? FileMode.Create : FileMode.Open, FileAccess.Write, FileShare.None);
            if (stream.Length != offset) throw new InvalidOperationException("The parts of " + Path.GetFileName(path) + " did not arrive in order.");
            stream.Seek(offset, SeekOrigin.Begin);
            await stream.WriteAsync(data, token).ConfigureAwait(false);
            return new HarborReleaseResult { Size = stream.Length };
        }

        private async Task<HarborReleaseResult> RunAsync(LocalReleaseHost host, HarborReleaseRequest request, CancellationToken token)
        {
            string directory = DirectoryOf(request, false);
            if (String.IsNullOrWhiteSpace(request.Command)) return Refuse("The step names no command.");
            HarborReleaseWork work = new HarborReleaseWork(false, token);
            if (!_Work.TryAdd(directory, work)) return Refuse("Another command still runs in " + directory + ".");
            SecretResolution? key = null;
            try
            {
                if (request.Secret != null)
                {
                    key = await KeyAsync(request, token).ConfigureAwait(false);
                    if (key.Value == null) return new HarborReleaseResult { Error = key.Message, KeyProblem = true };
                }

                HostCommandResult ran = await host.RunAsync(new ReleaseHostCommand
                {
                    Command = request.Command, Directory = directory, TimeoutMs = request.TimeoutMs, Environment = request.Environment, Registry = request.Registry, ForPush = request.ForPush, Key = key?.Value == null ? null : new ReleaseKey(key.Value)
                }, work.Token).ConfigureAwait(false);
                return new HarborReleaseResult { Outputs = new List<HarborReleaseOutput> { OutputOf("", ran) } };
            }
            finally
            {
                _Work.TryRemove(directory, out _);
                work.Ended();
                await ReleaseAsync(request, key).ConfigureAwait(false);
            }
        }

        private static HarborReleaseOutput OutputOf(string name, HostCommandResult ran)
        {
            return new HarborReleaseOutput { Name = name, ExitCode = ran.ExitCode, TimedOut = ran.TimedOut, StandardOutput = End(Clean(ran.StandardOutput)), StandardError = End(Clean(ran.StandardError)) };
        }

        private static string End(string text)
        {
            return text.Length <= ReleaseCommands.MaxOutput ? text : text.Substring(text.Length - ReleaseCommands.MaxOutput);
        }

        // The value is null when the key may not be used, and the message says why.
        private async Task<SecretResolution> KeyAsync(HarborReleaseRequest request, CancellationToken token)
        {
            SecretReference reference = request.Secret!;
            if (!_Secrets.Handles(reference)) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.WrongHost, "The key is not one this Harbor reads.");
            SecretResolution key = await _Secrets.ResolveAsync(reference, new SecretResolutionContext { TenantId = request.TenantId, RunId = RunOf(request) }, token).ConfigureAwait(false);
            if (!key.IsAvailable || key.Value == null) return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, key.Message ?? "The key could not be read.");
            if (key.Value.Trim().Length < DeliveredSecretForms.MinLength)
            {
                // A leased key ends here, since nobody gets it.
                await _Secrets.ReleaseAsync(key, CancellationToken.None).ConfigureAwait(false);
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, "The key is too short to be kept out of an answer, so it is not used.");
            }

            DeliveredSecrets.Register(RunOf(request), key.Value, reference.SecretId);
            return key;
        }

        private async Task ReleaseAsync(HarborReleaseRequest request, SecretResolution? key)
        {
            if (key == null) return;
            DeliveredSecrets.EndRun(RunOf(request));
            if (key.Value != null) await _Secrets.ReleaseAsync(key, CancellationToken.None).ConfigureAwait(false);
        }

        private static string RunOf(HarborReleaseRequest request)
        {
            return "release-" + (request.RunId ?? request.RequestId) + "-" + request.RequestId;
        }

        private void Clear(HarborReleaseRequest request)
        {
            // A workspace that was reclaimed meanwhile holds nothing any more.
            if (!String.IsNullOrEmpty(request.Directory) && Directory.Exists(request.Directory)) PublishWorkspace.Clear(DirectoryOf(request, true));
        }

        private static async Task StageAsync(string directory, HarborReleaseRequest request)
        {
            if (request.Registry == null) throw new ArgumentException("The step names no registry.");
            PublishWorkspace.Clear(directory);
            await PublishWorkspace.WriteAsync(directory, request.Registry, StepsOf(directory, request), step => File.ReadAllBytesAsync(Path.Combine(directory, step.FileName))).ConfigureAwait(false);
        }

        private async Task<HarborReleaseResult> PushAsync(LocalReleaseHost host, HarborReleaseRequest request, CancellationToken token)
        {
            string directory = DirectoryOf(request, false);
            PackageRegistry registry = request.Registry ?? throw new ArgumentException("The step names no registry.");
            string pushId = String.IsNullOrWhiteSpace(request.PushId) ? throw new ArgumentException("The step names no push.") : request.PushId;
            if (RegistryHttp.FolderOf(registry.Url) != null) return Refuse("A Harbor does not push into a folder.");
            List<PublishStep> steps = StepsOf(directory, request);
            bool image = registry.Kind == RegistryKindEnum.Oci;
            HarborReleaseWork work = new HarborReleaseWork(true, CancellationToken.None);
            if (!_Work.TryAdd(directory, work)) return Refuse("Another command still runs in " + directory + ".");
            SecretResolution? key = null;
            try
            {
                // Everything that can fail before the registry hears of the push comes before the record of it.
                OciLayout? layout = null;
                if (image)
                {
                    byte[] data = await File.ReadAllBytesAsync(Path.Combine(directory, steps[0].FileName), token).ConfigureAwait(false);
                    if (!String.Equals(ReleaseArtifactDigests.Sha256(data), steps[0].Sha256, StringComparison.Ordinal)) return Refuse(steps[0].FileName + " is not the file that was verified.");
                    layout = ReleaseArtifactDigests.ReadLayout(data);
                }
                else
                {
                    await StageAsync(directory, request).ConfigureAwait(false);
                }

                if (request.Secret != null)
                {
                    key = await KeyAsync(request, token).ConfigureAwait(false);
                    if (key.Value == null) return new HarborReleaseResult { Error = key.Message, KeyProblem = true };
                }

                // Only commands outlive a Harbor that stops. Requests end with it.
                HarborPushRecord? known = _Ledger.TryBegin(pushId, image ? TimeSpan.Zero : TimeSpan.FromMilliseconds((long)request.TimeoutMs * steps.Count));
                if (known != null) return new HarborReleaseResult { Pushes = new List<HarborPushRecord> { known }, StillRunning = known.State == HarborPushStateEnum.Running };
                CrashPoints.Hit(CrashPointNames.HarborPushBegun);

                // From here on the push runs to its end. A lost link does not stop it in the middle.
                bool succeeded = false;
                HarborReleaseResult result = new HarborReleaseResult();
                try
                {
                    if (layout != null) result.Outputs.Add(await PushImageAsync(registry, request, pushId, layout, key?.Value).ConfigureAwait(false));
                    else await PushFilesAsync(host, directory, request, registry, pushId, steps, key?.Value, result).ConfigureAwait(false);
                    succeeded = result.Outputs.Count > 0 && result.Outputs.All(o => o.ExitCode == 0 && !o.TimedOut);
                    CrashPoints.Hit(CrashPointNames.HarborPushEnded);
                }
                catch (Exception ex)
                {
                    // It began, so nothing that goes wrong now may read as a push that never did.
                    result.Outputs.Add(new HarborReleaseOutput { Name = request.Package ?? "", ExitCode = 1, StandardOutput = Clean(ex.Message) });
                }

                result.Pushes.Add(Ended(pushId, succeeded));
                try { await host.RemoveDirectoryAsync(directory).ConfigureAwait(false); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // It holds the released files and no key. The next push makes it again.
                }

                return result;
            }
            finally
            {
                _Work.TryRemove(directory, out _);
                work.Ended();
                await ReleaseAfterPushAsync(request, key).ConfigureAwait(false);
            }
        }

        // A key whose lease cannot be ended does not change the answer of the push (O-31): once the ledger has the push, an
        // error here would read as a push that failed, and the Admiral could push the same files again. The lease runs out
        // at its own end.
        private async Task ReleaseAfterPushAsync(HarborReleaseRequest request, SecretResolution? key)
        {
            try
            {
                await ReleaseAsync(request, key).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // The handler has no log of its own; the provider's lease ends when its time is up.
            }
        }

        private HarborPushRecord Ended(string pushId, bool succeeded)
        {
            try
            {
                return _Ledger.End(pushId, succeeded);
            }
            catch (InvalidOperationException)
            {
                // The file still says that it began. After a restart its end counts as unknown, and the registry is asked.
                return new HarborPushRecord { PushId = pushId, State = succeeded ? HarborPushStateEnum.Succeeded : HarborPushStateEnum.Failed };
            }
        }

        private async Task PushFilesAsync(LocalReleaseHost host, string directory, HarborReleaseRequest request, PackageRegistry registry, string pushId, List<PublishStep> steps, string? key, HarborReleaseResult result)
        {
            foreach (PublishStep step in steps)
            {
                HostCommandResult ran = await host.RunAsync(new ReleaseHostCommand
                {
                    Command = (OperatingSystem.IsWindows() ? ".\\" : "./") + step.Script, Directory = directory, TimeoutMs = request.TimeoutMs, Registry = registry, ForPush = true, Key = key == null ? null : new ReleaseKey(key)
                }, CancellationToken.None).ConfigureAwait(false);
                result.Outputs.Add(OutputOf(step.FileName, ran));
                if (!ran.Success) return;
                _Ledger.Part(pushId, step.FileName);
            }
        }

        private async Task<HarborReleaseOutput> PushImageAsync(PackageRegistry registry, HarborReleaseRequest request, string pushId, OciLayout layout, string? key)
        {
            HarborReleaseOutput output = new HarborReleaseOutput { Name = request.Package ?? "" };
            try
            {
                await new OciRegistryClient(_Http, registry, request.Package ?? "", key).PushAsync(layout, request.Version ?? "", platform =>
                {
                    _Ledger.Part(pushId, platform.Name);
                    return Task.CompletedTask;
                }, CancellationToken.None).ConfigureAwait(false);
                output.StandardOutput = "Pushed " + layout.RootDigest + (layout.Platforms.Count == 0 ? "" : " with " + String.Join(", ", layout.Platforms.Select(p => p.Name))) + ".";
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is InvalidDataException || ex is TaskCanceledException || ex is IOException)
            {
                output.ExitCode = 1;
                output.StandardOutput = Clean(ex.Message) + (ex is HttpRequestException http && http.StatusCode.HasValue ? " (" + (int)http.StatusCode.Value + ")" : "");
            }

            return output;
        }

        private async Task<HarborReleaseResult> DeleteTagAsync(HarborReleaseRequest request, CancellationToken token)
        {
            PackageRegistry registry = request.Registry ?? throw new ArgumentException("The step names no registry.");
            SecretResolution? key = request.Secret == null ? null : await KeyAsync(request, token).ConfigureAwait(false);
            try
            {
                if (key != null && key.Value == null) return new HarborReleaseResult { Error = key.Message, KeyProblem = true };
                RegistryResponse answer = await new OciRegistryClient(_Http, registry, request.Package ?? "", key?.Value).DeleteTagAsync(request.Version ?? "", token).ConfigureAwait(false);
                return new HarborReleaseResult { Outputs = new List<HarborReleaseOutput> { new HarborReleaseOutput { Name = request.Package ?? "", ExitCode = answer.Success || answer.Status == 404 ? 0 : 1, StandardOutput = "The registry answered " + answer.Status + "." } } };
            }
            finally
            {
                await ReleaseAsync(request, key).ConfigureAwait(false);
            }
        }

        private async Task<HarborReleaseResult> SettleAsync(HarborReleaseRequest request, CancellationToken token)
        {
            HarborReleaseResult result = new HarborReleaseResult();
            foreach (string pushId in request.PushIds ?? new List<string>()) result.Pushes.Add(_Ledger.Close(pushId));
            if (!String.IsNullOrEmpty(request.MissionId) && StopMission != null && await StopMission(request.MissionId, token).ConfigureAwait(false)) result.StillRunning = true;
            Clear(request);
            result.StillRunning |= result.Pushes.Any(p => p.State == HarborPushStateEnum.Running);
            return result;
        }

        #endregion
    }
}
