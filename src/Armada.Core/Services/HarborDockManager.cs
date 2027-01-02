namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using SyslogLogging;

    /// <summary>
    /// The Harbor side of Harbor-hosted mission docks. Resolves a vessel to a repository on this machine (a checkout named
    /// in the Harbor's settings, a checkout discovered under its root folders, or the Harbor's own bare clone), creates
    /// mission docks as git worktrees of that repository under the Harbor's docks directory, removes them, and reads and
    /// writes files inside them for the Admiral. It also serves file operations in a vessel's checkout (Workspace, check-run
    /// artifacts, readiness), confined to the checkout this Harbor maps the vessel to or to its docks directory.
    /// A dock made from the user's checkout never touches the checkout's working tree, index, or current branch: the
    /// checkout is only fetched (remote-tracking refs), and the mission branch and worktree are added to it.
    /// </summary>
    public class HarborDockManager
    {
        #region Public-Members

        /// <summary>
        /// Where the tags of the remote are kept for releases.
        /// </summary>
        public const string ReleaseTagPrefix = "refs/armada/tags/";

        /// <summary>
        /// Opens a terminal window on this host's desktop in a folder and returns null, or returns why it could not; null
        /// when this host cannot open terminals (a headless Harbor). When set, the Harbor advertises
        /// <see cref="HarborProtocol.OpenTerminalCapability"/> and serves <see cref="HarborFileOperationEnum.OpenTerminal"/>
        /// in the checkout it maps a vessel to.
        /// </summary>
        public Func<string, string?>? TerminalLauncher { get; set; } = null;

        /// <summary>
        /// Which addresses a link check may reach from this host (AG-6.17). The default refuses loopback, private, link-local and
        /// otherwise internal addresses, because the links come from what an agent wrote.
        /// </summary>
        public Voltaic.Core.OutboundAddressPolicy LinkPolicy { get; set; } = new Voltaic.Core.OutboundAddressPolicy();

        /// <summary>
        /// The lock every git process of this manager that writes a repository's shared refs holds while it runs, its own
        /// commands and those through its <see cref="GitService"/>. Default <see cref="SharedCloneLock.Default"/>; tests set
        /// their own.
        /// </summary>
        internal SharedCloneLock CloneLock
        {
            get { return _Git.CloneLock; }
            set { _Git.CloneLock = value ?? throw new ArgumentNullException(nameof(CloneLock)); }
        }

        #endregion

        #region Private-Members

        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _RepoLocks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        private readonly string _Header = "[HarborDockManager] ";
        private readonly Func<HarborDockSettings> _Settings;
        private readonly LoggingModule _Logging;
        private readonly IHostCommandExecutor _Commands;
        private readonly HarborRepositoryLocator _Locator;
        private readonly GitService _Git;
        private readonly Dictionary<string, CachedCheckout> _CheckoutCache = new Dictionary<string, CachedCheckout>(StringComparer.Ordinal);
        private readonly object _CheckoutCacheLock = new object();
        private static readonly TimeSpan _CheckoutCacheTtl = TimeSpan.FromSeconds(15);
        private const long _DefaultReadMaxBytes = 8L * 1024L * 1024L;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Supplies the current repository and dock settings (read on every request, so edits apply
        /// without reconnecting).</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="commands">Executor for local git commands; defaults to <see cref="LocalHostCommandExecutor"/>.</param>
        public HarborDockManager(Func<HarborDockSettings> settings, LoggingModule logging, IHostCommandExecutor? commands = null)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Commands = commands ?? new LocalHostCommandExecutor();
            _Locator = new HarborRepositoryLocator(_Commands);
            _Git = new GitService(_Logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Carry out a dock request. Never throws for a request it cannot satisfy: the result says why.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result to send back.</returns>
        public async Task<HarborDockResult> HandleAsync(HarborDockRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            HarborDockResult result;
            try
            {
                HarborDockSettings settings = CurrentSettings();
                switch (request.Operation)
                {
                    case HarborDockOperationEnum.Resolve:
                        result = await ResolveAsync(settings, request, token).ConfigureAwait(false);
                        break;
                    case HarborDockOperationEnum.Provision:
                        result = await ProvisionAsync(settings, request, token).ConfigureAwait(false);
                        break;
                    case HarborDockOperationEnum.Reclaim:
                        result = await ReclaimAsync(settings, request, token).ConfigureAwait(false);
                        break;
                    case HarborDockOperationEnum.ProvisionScratch:
                    case HarborDockOperationEnum.ReclaimScratch:
                    case HarborDockOperationEnum.MeasureScratch:
                        result = HarborScratchDirectories.Handle(settings, request);
                        break;
                    case HarborDockOperationEnum.CheckLinks:
                        result = new HarborDockResult { Success = true, LinkProblems = await LinkResolver.CheckFromHereAsync(request.Links ?? new List<string>(), LinkPolicy, token).ConfigureAwait(false) };
                        break;
                    default:
                        result = new HarborDockResult { Message = "unknown dock operation " + request.Operation };
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + request.Operation + " failed for vessel " + request.VesselName + ": " + ex.ToString());
                result = new HarborDockResult { Message = ex.Message };
            }

            result.RequestId = request.RequestId;
            result.CorrelationId = request.CorrelationId;
            return result;
        }

        /// <summary>
        /// The folder that holds this Harbor's docks, scratch workspaces and release directories.
        /// </summary>
        /// <returns>The folder.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the settings name none.</exception>
        public string DocksDirectory()
        {
            return CurrentSettings().DocksDirectory;
        }

        /// <summary>
        /// The repository a release of a vessel is made from (AG-8.22), with the newest commits of its default branch. The tags of the
        /// remote are kept apart under <see cref="ReleaseTagPrefix"/>, so the tags in a person's checkout are neither trusted nor changed.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="vesselName">Its name.</param>
        /// <param name="repoUrl">Its repository address, or null.</param>
        /// <param name="defaultBranch">Its default branch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Path of the repository.</returns>
        /// <exception cref="InvalidOperationException">Thrown when this Harbor has none, it is another repository, or the remote did not answer.</exception>
        public async Task<string> OpenForReleaseAsync(string vesselId, string vesselName, string? repoUrl, string defaultBranch, CancellationToken token = default)
        {
            HarborDockSettings settings = CurrentSettings();
            HarborRepositoryLocation location = await _Locator.LocateAsync(settings, vesselId, vesselName, repoUrl, token).ConfigureAwait(false);
            if (location.Source == HarborRepositorySourceEnum.None || String.IsNullOrEmpty(location.RepositoryPath)) throw new InvalidOperationException(location.Message ?? "it has no repository of the vessel");
            if (location.CheckoutPath != null && HarborDockSettings.IsSameOrUnder(settings.DocksDirectory, location.CheckoutPath))
                throw new InvalidOperationException("its docks folder " + settings.DocksDirectory + " is inside the checkout " + location.CheckoutPath + "; choose a docks folder outside your code in Harbor > Settings > Repositories");
            string repository = location.RepositoryPath;
            SemaphoreSlim repoLock = RepositoryLock(repository);
            await repoLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (location.Source == HarborRepositorySourceEnum.Clone) await EnsureCloneAsync(repository, repoUrl!, settings, token).ConfigureAwait(false);
                HostCommandResult origin = await RunGitAsync(repository, token, "remote", "get-url", "origin").ConfigureAwait(false);
                if (!origin.Success) throw new InvalidOperationException("the repository " + repository + " has no remote named origin, so nothing can be released from it");
                if (!String.IsNullOrWhiteSpace(repoUrl) && !GitRemoteUrl.SameRepository(origin.StandardOutput.Trim(), repoUrl))
                    throw new InvalidOperationException("the repository " + repository + " is not the one of vessel " + vesselName + ": its remote is another address. Release from a checkout of the vessel's own repository");
                HostCommandResult fetch = await RunGitAsync(repository, token, "fetch", "--quiet", "--no-tags", "--prune", "origin",
                    "+refs/heads/" + defaultBranch + ":refs/remotes/origin/" + defaultBranch, "+refs/tags/*:" + ReleaseTagPrefix + "*").ConfigureAwait(false);
                if (!fetch.Success) throw new InvalidOperationException("git fetch failed: " + (fetch.TimedOut ? "it ran out of time" : SecretRedactor.Redact(fetch.StandardError.Trim())));
                return repository;
            }
            finally
            {
                repoLock.Release();
            }
        }

        /// <summary>
        /// Carry out a file request inside the Harbor's docks directory. Never throws for a request it cannot satisfy.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result to send back.</returns>
        public async Task<HarborFileResult> HandleFileAsync(HarborFileRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            HarborFileResult result = new HarborFileResult { RequestId = request.RequestId, CorrelationId = request.CorrelationId };
            try
            {
                HarborDockSettings settings = CurrentSettings();
                if (!String.IsNullOrWhiteSpace(request.Root))
                {
                    await HandleCheckoutFileAsync(settings, request, result, token).ConfigureAwait(false);
                    return result;
                }

                string path = request.Path ?? String.Empty;
                if (!Path.IsPathFullyQualified(path) || !HarborDockSettings.IsSameOrUnder(path, settings.DocksDirectory))
                {
                    result.ErrorCode = HarborFileErrorCodeEnum.Refused;
                    result.Message = "refused: " + path + " is not inside the Harbor's docks folder (" + settings.DocksDirectory + ")";
                    return result;
                }

                switch (request.Operation)
                {
                    case HarborFileOperationEnum.Stat:
                        result.IsDirectory = Directory.Exists(path);
                        result.Exists = result.IsDirectory || File.Exists(path);
                        result.Success = true;
                        break;
                    case HarborFileOperationEnum.Read:
                        result.Exists = File.Exists(path);
                        if (result.Exists) result.Content = await File.ReadAllTextAsync(path, token).ConfigureAwait(false);
                        result.Success = true;
                        break;
                    case HarborFileOperationEnum.Write:
                        string? directory = Path.GetDirectoryName(path);
                        if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                        await File.WriteAllTextAsync(path, request.Content ?? String.Empty, token).ConfigureAwait(false);
                        result.Exists = true;
                        result.Success = true;
                        break;
                    case HarborFileOperationEnum.AddGitExclude:
                        await AddGitExcludeAsync(path, request.Content ?? String.Empty, token).ConfigureAwait(false);
                        result.Success = true;
                        break;
                    default:
                        result.ErrorCode = HarborFileErrorCodeEnum.Invalid;
                        result.Message = "file operation " + request.Operation + " needs a checkout root";
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is ArgumentException || ex is WorkspaceConflictException)
            {
                result.Success = false;
                result.ErrorCode = ErrorCodeFor(ex);
                result.Message = ex.Message;
            }

            return result;
        }

        /// <summary>
        /// Map a file operation failure to the error code the Admiral reports it with.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>The code.</returns>
        public static HarborFileErrorCodeEnum ErrorCodeFor(Exception ex)
        {
            if (ex is WorkspaceConflictException) return HarborFileErrorCodeEnum.Conflict;
            if (ex is UnauthorizedAccessException) return HarborFileErrorCodeEnum.Refused;
            if (ex is FileNotFoundException || ex is DirectoryNotFoundException) return HarborFileErrorCodeEnum.NotFound;
            if (ex is InvalidOperationException || ex is ArgumentException) return HarborFileErrorCodeEnum.Invalid;
            return HarborFileErrorCodeEnum.Failed;
        }

        #endregion

        #region Private-Methods

        private HarborDockSettings CurrentSettings()
        {
            HarborDockSettings settings = _Settings() ?? throw new InvalidOperationException("it has no dock settings");
            if (String.IsNullOrWhiteSpace(settings.DocksDirectory) || !Path.IsPathFullyQualified(settings.DocksDirectory))
                throw new InvalidOperationException("its docks folder is not an absolute path; set it in Harbor > Settings > Repositories");
            if (String.IsNullOrWhiteSpace(settings.ReposDirectory) || !Path.IsPathFullyQualified(settings.ReposDirectory))
                throw new InvalidOperationException("its clones folder is not an absolute path; set it in Harbor > Settings > Repositories");
            return settings;
        }

        /// <summary>
        /// A file request in a checkout: the root must be inside the docks folder or be the checkout this Harbor maps the
        /// request's vessel to, and every path is relative to the root (Workspace rules: no absolute paths, no way out of
        /// the root, no symbolic links).
        /// </summary>
        private async Task HandleCheckoutFileAsync(HarborDockSettings settings, HarborFileRequest request, HarborFileResult result, CancellationToken token)
        {
            string root = request.Root!.Trim();
            if (!Path.IsPathFullyQualified(root))
            {
                result.ErrorCode = HarborFileErrorCodeEnum.Refused;
                result.Message = "refused: " + root + " is not an absolute path";
                return;
            }

            root = Path.GetFullPath(root);
            if (!HarborDockSettings.IsSameOrUnder(root, settings.DocksDirectory)
                && !await IsVesselCheckoutAsync(settings, request, root, token).ConfigureAwait(false))
            {
                string vessel = !String.IsNullOrWhiteSpace(request.VesselName) ? request.VesselName! : (request.VesselId ?? "(none)");
                result.ErrorCode = HarborFileErrorCodeEnum.Refused;
                result.Message = "refused: " + root + " is not this Harbor's checkout of vessel " + vessel + " and not inside its docks folder (" + settings.DocksDirectory + ")";
                return;
            }

            string path = request.Path ?? String.Empty;
            switch (request.Operation)
            {
                case HarborFileOperationEnum.Stat:
                    {
                        string full = WorkspaceFileEngine.ResolveContainedPath(root, path);
                        result.IsDirectory = Directory.Exists(full);
                        result.Exists = result.IsDirectory || File.Exists(full);
                        if (result.Exists && !result.IsDirectory)
                        {
                            FileInfo info = new FileInfo(full);
                            result.SizeBytes = info.Length;
                            result.LastWriteUtc = info.LastWriteTimeUtc;
                        }

                        result.Success = true;
                        break;
                    }
                case HarborFileOperationEnum.Read:
                    {
                        string full = WorkspaceFileEngine.ResolveContainedPath(root, path);
                        result.Exists = File.Exists(full);
                        if (result.Exists)
                        {
                            FileInfo info = new FileInfo(full);
                            long max = request.MaxBytes > 0 ? request.MaxBytes : _DefaultReadMaxBytes;
                            result.SizeBytes = info.Length;
                            result.LastWriteUtc = info.LastWriteTimeUtc;
                            if (info.Length > max) result.Truncated = true;
                            else result.Content = await File.ReadAllTextAsync(full, token).ConfigureAwait(false);
                        }

                        result.Success = true;
                        break;
                    }
                case HarborFileOperationEnum.List:
                    // The page is cut here, on the Harbor, so the reply over the link stays bounded.
                    Armada.Core.Models.PagedQuery listPage = new Armada.Core.Models.PagedQuery(request.MaxResults);
                    listPage.Skip = request.Skip;
                    result.Tree = WorkspaceFileEngine.GetTree(root, path, listPage);
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.ReadFile:
                    result.File = await WorkspaceFileEngine.GetFileAsync(root, path, token).ConfigureAwait(false);
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.SaveFile:
                    result.Saved = await WorkspaceFileEngine.SaveFileAsync(root, new Armada.Core.Models.WorkspaceSaveRequest
                    {
                        Path = path,
                        Content = request.Content ?? String.Empty,
                        ExpectedHash = request.ExpectedHash
                    }, token).ConfigureAwait(false);
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.CreateDirectory:
                    result.Entry = WorkspaceFileEngine.CreateDirectory(root, new Armada.Core.Models.WorkspaceCreateDirectoryRequest { Path = path });
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.Rename:
                    result.Entry = WorkspaceFileEngine.Rename(root, new Armada.Core.Models.WorkspaceRenameRequest { Path = path, NewPath = request.NewPath ?? String.Empty });
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.Delete:
                    result.Entry = WorkspaceFileEngine.Delete(root, path);
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.Search:
                    result.Search = await WorkspaceFileEngine.SearchAsync(root, request.Query ?? String.Empty, request.MaxResults, token).ConfigureAwait(false);
                    result.Success = true;
                    break;
                case HarborFileOperationEnum.OpenTerminal:
                    await OpenTerminalAsync(settings, request, root, path, result, token).ConfigureAwait(false);
                    break;
                default:
                    result.ErrorCode = HarborFileErrorCodeEnum.Invalid;
                    result.Message = "file operation " + request.Operation + " is not available in a checkout";
                    break;
            }
        }

        /// <summary>
        /// Open a terminal in the checkout this Harbor maps the request's vessel to (never in a dock or any other folder
        /// the Admiral names), or in a folder inside it.
        /// </summary>
        private async Task OpenTerminalAsync(HarborDockSettings settings, HarborFileRequest request, string root, string path, HarborFileResult result, CancellationToken token)
        {
            Func<string, string?>? launcher = TerminalLauncher;
            if (launcher == null)
            {
                result.ErrorCode = HarborFileErrorCodeEnum.Invalid;
                result.Message = "this Harbor cannot open terminal windows";
                return;
            }

            if (!await IsVesselCheckoutAsync(settings, request, root, token).ConfigureAwait(false))
            {
                string vessel = !String.IsNullOrWhiteSpace(request.VesselName) ? request.VesselName! : (request.VesselId ?? "(none)");
                result.ErrorCode = HarborFileErrorCodeEnum.Refused;
                result.Message = "refused: " + root + " is not this Harbor's checkout of vessel " + vessel;
                return;
            }

            string folder = String.IsNullOrWhiteSpace(path) ? root : WorkspaceFileEngine.ResolveContainedPath(root, path);
            if (!Directory.Exists(folder))
            {
                result.ErrorCode = HarborFileErrorCodeEnum.NotFound;
                result.Message = folder + " is not a folder";
                return;
            }

            string? error = launcher(folder);
            if (error != null)
            {
                result.ErrorCode = HarborFileErrorCodeEnum.Failed;
                result.Message = error;
                return;
            }

            _Logging.Info(_Header + "opened a terminal in " + folder);
            result.Exists = true;
            result.IsDirectory = true;
            result.Success = true;
        }

        private async Task<bool> IsVesselCheckoutAsync(HarborDockSettings settings, HarborFileRequest request, string root, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(request.VesselId) && String.IsNullOrWhiteSpace(request.VesselName)) return false;

            string key = (request.VesselId ?? String.Empty) + "\n" + (request.VesselName ?? String.Empty) + "\n" + (request.RepoUrl ?? String.Empty);
            string? checkout = null;
            bool cached = false;
            lock (_CheckoutCacheLock)
            {
                if (_CheckoutCache.TryGetValue(key, out CachedCheckout? entry) && entry.ExpiresUtc > DateTime.UtcNow)
                {
                    checkout = entry.CheckoutPath;
                    cached = true;
                }
            }

            if (!cached)
            {
                HarborRepositoryLocation location = await _Locator.LocateAsync(settings, request.VesselId ?? String.Empty, request.VesselName ?? String.Empty, request.RepoUrl, token).ConfigureAwait(false);
                checkout = location.CheckoutPath;
                lock (_CheckoutCacheLock)
                {
                    _CheckoutCache[key] = new CachedCheckout(checkout, DateTime.UtcNow.Add(_CheckoutCacheTtl));
                }
            }

            return !String.IsNullOrWhiteSpace(checkout) && PathCanonicalizer.AreEquivalent(checkout!, root);
        }

        private async Task<HarborDockResult> ResolveAsync(HarborDockSettings settings, HarborDockRequest request, CancellationToken token)
        {
            HarborRepositoryLocation location = await _Locator.LocateAsync(settings, request.VesselId, request.VesselName, request.RepoUrl, token).ConfigureAwait(false);
            return new HarborDockResult
            {
                Success = location.Source != HarborRepositorySourceEnum.None,
                Message = location.Message,
                Source = location.Source,
                RepositoryPath = location.RepositoryPath,
                CheckoutPath = location.CheckoutPath
            };
        }

        private async Task<HarborDockResult> ProvisionAsync(HarborDockSettings settings, HarborDockRequest request, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(request.BranchName)) return new HarborDockResult { Message = "the provision request names no branch" };
            if (String.IsNullOrWhiteSpace(request.DockName)) return new HarborDockResult { Message = "the provision request names no dock" };

            HarborRepositoryLocation location = await _Locator.LocateAsync(settings, request.VesselId, request.VesselName, request.RepoUrl, token).ConfigureAwait(false);
            if (location.Source == HarborRepositorySourceEnum.None || String.IsNullOrEmpty(location.RepositoryPath))
                return new HarborDockResult { Message = location.Message };

            string vesselFolder = HarborRepositoryLocator.SafeName(String.IsNullOrWhiteSpace(request.VesselName) ? request.VesselId : request.VesselName);
            string worktreePath = Path.Combine(settings.DocksDirectory, vesselFolder, HarborRepositoryLocator.SafeName(request.DockName!));
            if (location.CheckoutPath != null && HarborDockSettings.IsSameOrUnder(worktreePath, location.CheckoutPath))
                return new HarborDockResult { Message = "its docks folder " + settings.DocksDirectory + " is inside the checkout " + location.CheckoutPath + "; choose a docks folder outside your code in Harbor > Settings > Repositories" };

            string repositoryPath = location.RepositoryPath!;
            SemaphoreSlim repoLock = RepositoryLock(repositoryPath);
            await repoLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                string defaultBranch = String.IsNullOrWhiteSpace(request.DefaultBranch) ? "main" : request.DefaultBranch.Trim();
                string headCommit;
                if (location.Source == HarborRepositorySourceEnum.Clone)
                {
                    await EnsureCloneAsync(repositoryPath, request.RepoUrl!, settings, token).ConfigureAwait(false);
                    await RemoveStaleWorktreeAsync(repositoryPath, worktreePath, settings, token).ConfigureAwait(false);
                    Directory.CreateDirectory(Path.GetDirectoryName(worktreePath)!);
                    await _Git.CreateWorktreeAsync(repositoryPath, worktreePath, request.BranchName!, defaultBranch, token).ConfigureAwait(false);
                    try
                    {
                        headCommit = await _Git.GetHeadCommitHashAsync(worktreePath, token).ConfigureAwait(false) ?? String.Empty;
                        if (headCommit.Length == 0) throw new InvalidOperationException("the new dock " + worktreePath + " has no HEAD commit");
                    }
                    catch
                    {
                        // Nobody knows this worktree, so nobody else would free its branch.
                        await RemoveStaleWorktreeAsync(repositoryPath, worktreePath, settings, CancellationToken.None).ConfigureAwait(false);
                        throw;
                    }
                }
                else
                {
                    headCommit = await AddWorktreeFromCheckoutAsync(repositoryPath, worktreePath, request.BranchName!, defaultBranch, settings, token).ConfigureAwait(false);
                }

                if (String.IsNullOrEmpty(headCommit))
                    return new HarborDockResult { Message = "the new dock " + worktreePath + " has no HEAD commit" };

                _Logging.Info(_Header + "provisioned dock " + worktreePath + " for vessel " + request.VesselName + " from " + location.Source + " repository " + repositoryPath);
                return new HarborDockResult
                {
                    Success = true,
                    Source = location.Source,
                    RepositoryPath = repositoryPath,
                    CheckoutPath = location.CheckoutPath,
                    WorktreePath = worktreePath,
                    HeadCommit = headCommit
                };
            }
            catch (GitCommandException ex) when (GitWorktreeProvisioner.ParseBranchHolder(ex.StandardError) is string holder)
            {
                // Git's own words, which an Admiral of any version reads, with a path that is no secret of this host.
                string named = MissionBranchHolds.RelativePath(PathCanonicalizer.Canonicalize(settings.DocksDirectory), PathCanonicalizer.Canonicalize(holder));
                _Logging.Info(_Header + "branch " + request.BranchName + " is held by worktree " + holder);
                return new HarborDockResult { Message = "branch '" + request.BranchName + "' is already used by worktree at '" + named + "'" };
            }
            finally
            {
                repoLock.Release();
            }
        }

        /// <summary>
        /// Add a mission worktree to the user's checkout. Only refs are written to the checkout's repository (the fetched
        /// remote-tracking refs and the mission branch); its working tree, index, and HEAD are never touched, and no
        /// repository configuration is changed.
        /// </summary>
        private async Task<string> AddWorktreeFromCheckoutAsync(string checkout, string worktreePath, string branchName, string defaultBranch, HarborDockSettings settings, CancellationToken token)
        {
            // Bring remote-tracking refs up to date so a new branch starts from the remote's default branch. A checkout
            // without an origin, or offline, keeps its local state.
            if ((await RunGitAsync(checkout, token, "remote", "get-url", "origin").ConfigureAwait(false)).Success)
            {
                HostCommandResult fetch = await RunGitAsync(checkout, token, "fetch", "origin").ConfigureAwait(false);
                if (!fetch.Success) _Logging.Warn(_Header + "fetch failed in " + checkout + ", continuing with local state: " + fetch.StandardError.Trim());
            }

            await RemoveStaleWorktreeAsync(checkout, worktreePath, settings, token).ConfigureAwait(false);

            bool createdBranch = false;
            if (!await RefExistsAsync(checkout, "refs/heads/" + branchName, token).ConfigureAwait(false))
            {
                string? start = null;
                foreach (string candidate in new string[] { "refs/remotes/origin/" + branchName, "refs/remotes/origin/" + defaultBranch, "refs/heads/" + defaultBranch })
                {
                    if (await RefExistsAsync(checkout, candidate, token).ConfigureAwait(false))
                    {
                        start = candidate;
                        break;
                    }
                }

                if (start == null)
                    throw new InvalidOperationException("the checkout " + checkout + " has no branch " + defaultBranch + " (locally or on origin) to start mission branch " + branchName + " from");

                HostCommandResult commit = await RunGitAsync(checkout, token, "rev-parse", "--verify", start + "^{commit}").ConfigureAwait(false);
                if (!commit.Success) throw new InvalidOperationException("could not resolve " + start + " in " + checkout + ": " + commit.StandardError.Trim());

                // A commit (not a remote-tracking ref) as the start point and --no-track: no upstream configuration is written.
                await RequireGitAsync(checkout, token, "branch", "--no-track", branchName, commit.StandardOutput.Trim()).ConfigureAwait(false);
                createdBranch = true;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(worktreePath)!);
                await RequireGitAsync(checkout, token, "worktree", "add", worktreePath, branchName).ConfigureAwait(false);
                HostCommandResult head = await RunGitAsync(worktreePath, token, "rev-parse", "HEAD").ConfigureAwait(false);
                if (!head.Success) throw new InvalidOperationException("the new dock " + worktreePath + " has no HEAD: " + head.StandardError.Trim());
                return head.StandardOutput.Trim();
            }
            catch
            {
                await RunGitAsync(checkout, CancellationToken.None, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
                TryDeleteDirectory(worktreePath, settings);
                if (createdBranch) await RunGitAsync(checkout, CancellationToken.None, "branch", "-D", branchName).ConfigureAwait(false);
                throw;
            }
        }

        private async Task EnsureCloneAsync(string repositoryPath, string repoUrl, HarborDockSettings settings, CancellationToken token)
        {
            if (Directory.Exists(repositoryPath))
            {
                if (await _Git.IsBareRepositoryAsync(repositoryPath, token).ConfigureAwait(false))
                {
                    HostCommandResult origin = await RunGitAsync(repositoryPath, token, "remote", "get-url", "origin").ConfigureAwait(false);
                    if (origin.Success && !GitRemoteUrl.SameRepository(origin.StandardOutput.Trim(), repoUrl))
                        throw new InvalidOperationException("its clone " + repositoryPath + " is of " + origin.StandardOutput.Trim() + ", not " + repoUrl
                            + "; remove that folder or map the vessel to a checkout in Harbor > Settings > Repositories");

                    try
                    {
                        await _Git.FetchAsync(repositoryPath, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is GitCommandException || ex is TimeoutException)
                    {
                        _Logging.Warn(_Header + "fetch failed for " + repositoryPath + ", continuing with local state: " + ex.Message);
                    }

                    return;
                }

                // A leftover from a failed clone: only ever inside the Harbor's own repositories directory.
                if (!HarborDockSettings.IsSameOrUnder(repositoryPath, settings.ReposDirectory))
                    throw new InvalidOperationException(repositoryPath + " exists but is not a git repository");
                _Logging.Warn(_Header + "removing incomplete clone " + repositoryPath);
                DirectoryRemoval.Delete(repositoryPath);
            }

            Directory.CreateDirectory(settings.ReposDirectory);
            try
            {
                await _Git.CloneBareAsync(repoUrl, repositoryPath, token).ConfigureAwait(false);
            }
            catch (GitCommandException ex)
            {
                TryDeleteDirectory(repositoryPath, settings);
                throw new InvalidOperationException("it could not clone " + repoUrl + " (" + ex.StandardError.Trim() + ");"
                    + " check this machine's git credentials for it, or map the vessel to an existing checkout in Harbor > Settings > Repositories", ex);
            }
        }

        private async Task RemoveStaleWorktreeAsync(string repositoryPath, string worktreePath, HarborDockSettings settings, CancellationToken token)
        {
            if (Directory.Exists(worktreePath))
            {
                _Logging.Debug(_Header + "removing stale dock " + worktreePath);
                await RunGitAsync(repositoryPath, token, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
                TryDeleteDirectory(worktreePath, settings);
            }

            // Forget registrations of worktrees whose folders are gone, so their branches can be checked out again.
            await RunGitAsync(repositoryPath, token, "worktree", "prune").ConfigureAwait(false);
        }

        private async Task<HarborDockResult> ReclaimAsync(HarborDockSettings settings, HarborDockRequest request, CancellationToken token)
        {
            string worktreePath = request.WorktreePath ?? String.Empty;
            if (!Path.IsPathFullyQualified(worktreePath) || !HarborDockSettings.IsSameOrUnder(worktreePath, settings.DocksDirectory))
                return new HarborDockResult { Message = "refused: " + worktreePath + " is not inside the Harbor's docks folder (" + settings.DocksDirectory + ")" };

            // A dock is a folder of a vessel's folder. The docks folder itself or a vessel's folder holds every other dock.
            string relative = Path.GetRelativePath(Path.GetFullPath(settings.DocksDirectory), Path.GetFullPath(worktreePath));
            if (relative.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries).Count(p => p != ".") < 2)
                return new HarborDockResult { Message = "refused: " + worktreePath + " is not one dock but a folder that holds docks" };

            string? repositoryPath = String.IsNullOrWhiteSpace(request.RepositoryPath) ? null : request.RepositoryPath;
            if (repositoryPath == null && Directory.Exists(worktreePath))
            {
                HostCommandResult common = await RunGitAsync(worktreePath, token, "rev-parse", "--git-common-dir").ConfigureAwait(false);
                if (common.Success) repositoryPath = ResolveAgainst(worktreePath, common.StandardOutput.Trim());
            }

            // The same lock as a provision: a new dock never meets a branch that is half released.
            SemaphoreSlim? repoLock = repositoryPath == null ? null : RepositoryLock(repositoryPath);
            if (repoLock != null) await repoLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                return await RemoveDockAsync(settings, worktreePath, repositoryPath, token).ConfigureAwait(false);
            }
            finally
            {
                repoLock?.Release();
            }
        }

        private async Task<HarborDockResult> RemoveDockAsync(HarborDockSettings settings, string worktreePath, string? repositoryPath, CancellationToken token)
        {
            await DetachAsync(worktreePath, token).ConfigureAwait(false);
            if (repositoryPath != null && Directory.Exists(repositoryPath))
            {
                HostCommandResult remove = await RunGitAsync(repositoryPath, token, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
                if (!remove.Success && Directory.Exists(worktreePath))
                    _Logging.Debug(_Header + "git worktree remove failed for " + worktreePath + ": " + remove.StandardError.Trim());
            }

            TryDeleteDirectory(worktreePath, settings);
            if (repositoryPath != null && Directory.Exists(repositoryPath))
                await RunGitAsync(repositoryPath, token, "worktree", "prune").ConfigureAwait(false);

            if (Directory.Exists(worktreePath))
                return new HarborDockResult { Message = "could not remove " + worktreePath + " (a file in it may still be open)", WorktreePath = worktreePath };

            // Prune keeps a locked worktree, and a registration holds its branch even without a folder.
            if (repositoryPath != null && Directory.Exists(repositoryPath) && await _Git.IsWorktreeRegisteredAsync(repositoryPath, worktreePath, token).ConfigureAwait(false))
                return new HarborDockResult
                {
                    Message = "the folder " + worktreePath + " is gone, but git still has the worktree registered in " + repositoryPath + ", which holds its branch."
                        + " If it is locked, run git worktree unlock for it there",
                    WorktreePath = worktreePath
                };

            _Logging.Info(_Header + "reclaimed dock " + worktreePath);
            return new HarborDockResult { Success = true, WorktreePath = worktreePath, RepositoryPath = repositoryPath };
        }

        // Gives the branch back before the folder is removed: a folder that cannot be deleted then holds no branch. The commits
        // stay on the branch, and no file changes.
        private async Task DetachAsync(string worktreePath, CancellationToken token)
        {
            // Only a linked worktree has a .git file. Without one, git would answer for a repository around the folder.
            if (!File.Exists(Path.Combine(worktreePath, ".git"))) return;
            if (!(await RunGitAsync(worktreePath, token, "symbolic-ref", "--quiet", "HEAD").ConfigureAwait(false)).Success) return;
            HostCommandResult head = await RunGitAsync(worktreePath, token, "rev-parse", "--verify", "HEAD^{commit}").ConfigureAwait(false);
            if (!head.Success) return;
            HostCommandResult detach = await RunGitAsync(worktreePath, token, "update-ref", "--no-deref", "HEAD", head.StandardOutput.Trim()).ConfigureAwait(false);
            if (!detach.Success) _Logging.Debug(_Header + "could not detach " + worktreePath + " from its branch: " + detach.StandardError.Trim());
        }

        // One lock per repository, whether it is named by its folder or by its .git folder, and through a link or not.
        private static SemaphoreSlim RepositoryLock(string repository)
        {
            string key = Path.TrimEndingDirectorySeparator(PathCanonicalizer.Canonicalize(repository));
            if (String.Equals(Path.GetFileName(key), ".git", StringComparison.Ordinal)) key = Path.GetDirectoryName(key) ?? key;
            return _RepoLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        }

        private async Task AddGitExcludeAsync(string worktreePath, string entry, CancellationToken token)
        {
            string line = (entry ?? String.Empty).Trim();
            if (line.Length == 0) throw new ArgumentException("the exclude entry is empty");
            if (!Directory.Exists(worktreePath)) throw new InvalidOperationException(worktreePath + " does not exist");

            HostCommandResult common = await RunGitAsync(worktreePath, token, "rev-parse", "--git-common-dir").ConfigureAwait(false);
            if (!common.Success) throw new InvalidOperationException(worktreePath + " is not a git worktree: " + common.StandardError.Trim());

            string excludePath = Path.Combine(ResolveAgainst(worktreePath, common.StandardOutput.Trim()), "info", "exclude");
            await GitExcludeFile.AddEntryAsync(excludePath, line, token).ConfigureAwait(false);
        }

        private static string ResolveAgainst(string directory, string path)
        {
            return Path.IsPathRooted(path) ? Path.GetFullPath(path) : Path.GetFullPath(Path.Combine(directory, path));
        }

        private async Task<bool> RefExistsAsync(string repository, string fullRef, CancellationToken token)
        {
            HostCommandResult result = await RunGitAsync(repository, token, "show-ref", "--verify", "--quiet", fullRef).ConfigureAwait(false);
            return result.Success;
        }

        private async Task RequireGitAsync(string workingDirectory, CancellationToken token, params string[] arguments)
        {
            HostCommandResult result = await RunGitAsync(workingDirectory, token, arguments).ConfigureAwait(false);
            if (!result.Success)
                throw new GitCommandException("git", new List<string>(arguments), result.ExitCode, result.StandardOutput, result.StandardError);
        }

        private async Task<HostCommandResult> RunGitAsync(string workingDirectory, CancellationToken token, params string[] arguments)
        {
            // A git process that writes the repository's shared refs (fetch, branch, worktree add, remove, prune) holds the
            // clone's lock, as GitService's own commands do, so two docks of one repository never write its refs at once.
            if (String.IsNullOrEmpty(workingDirectory) || !Directory.Exists(workingDirectory) || !GitRefWriteClassifier.WritesSharedRefs(arguments))
                return await RunGitUnlockedAsync(workingDirectory, token, arguments).ConfigureAwait(false);
            string clone = await ClonePathAsync(workingDirectory, token).ConfigureAwait(false);
            using (SharedCloneLockHandle held = await CloneLock.AcquireAsync(clone, "git " + String.Join(" ", arguments.Take(2)), token).ConfigureAwait(false))
            {
                return await RunGitUnlockedAsync(workingDirectory, token, arguments).ConfigureAwait(false);
            }
        }

        // The repository whose refs a command in this folder writes: its common git directory, as GitService keys its lock.
        private async Task<string> ClonePathAsync(string workingDirectory, CancellationToken token)
        {
            HostCommandResult absolute = await RunGitUnlockedAsync(workingDirectory, token, "rev-parse", "--path-format=absolute", "--git-common-dir").ConfigureAwait(false);
            if (absolute.Success)
            {
                string? line = absolute.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault(l => !l.StartsWith("--", StringComparison.Ordinal));
                if (!String.IsNullOrEmpty(line) && Path.IsPathRooted(line)) return line;
            }

            HostCommandResult common = await RunGitUnlockedAsync(workingDirectory, token, "rev-parse", "--git-common-dir").ConfigureAwait(false);
            string dir = common.Success ? common.StandardOutput.Trim() : String.Empty;
            if (String.IsNullOrEmpty(dir)) return workingDirectory;
            return Path.IsPathRooted(dir) ? dir : Path.GetFullPath(Path.Combine(workingDirectory, dir));
        }

        private async Task<HostCommandResult> RunGitUnlockedAsync(string workingDirectory, CancellationToken token, params string[] arguments)
        {
            return await _Commands.RunAsync(new HostCommandRequest
            {
                Executable = "git",
                WorkingDirectory = workingDirectory,
                Arguments = new List<string>(arguments),
                TimeoutMs = 120000
            }, token).ConfigureAwait(false);
        }

        private void TryDeleteDirectory(string path, HarborDockSettings settings)
        {
            // Only the Harbor's own folders are ever deleted.
            if (!HarborDockSettings.IsSameOrUnder(path, settings.DocksDirectory) && !HarborDockSettings.IsSameOrUnder(path, settings.ReposDirectory)) return;
            try
            {
                DirectoryRemoval.Delete(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                _Logging.Warn(_Header + "could not delete " + path + ": " + ex.Message);
            }
        }

        #endregion

        #region Private-Types

        private sealed class CachedCheckout
        {
            public string? CheckoutPath { get; }

            public DateTime ExpiresUtc { get; }

            public CachedCheckout(string? checkoutPath, DateTime expiresUtc)
            {
                CheckoutPath = checkoutPath;
                ExpiresUtc = expiresUtc;
            }
        }

        #endregion
    }
}
