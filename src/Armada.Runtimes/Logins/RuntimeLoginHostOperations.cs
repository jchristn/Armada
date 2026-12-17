namespace Armada.Runtimes.Logins
{
    using System;
    using System.IO;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Runtime login operations on this host (ML-3.2, ML-3.4, ML-3.5, ML-3.11): verify, discover, prepare sign-in and
    /// import. The Admiral calls it directly for logins on the Admiral host; a Harbor sets it as
    /// <see cref="HarborLinkClient.RuntimeLoginHandler"/> to answer the <c>runtimeLogin*</c> messages. Every host failure
    /// becomes a reply with a typed <see cref="RuntimeLoginHostErrorEnum"/>; no reply carries a token or key. Thread safe
    /// once configured.
    /// </summary>
    public class RuntimeLoginHostOperations : IHarborRuntimeLoginHandler
    {
        #region Public-Members

        /// <summary>
        /// The planner (platform, settings, per-harness variables).
        /// </summary>
        public RuntimeLoginEnvironmentPlanner Planner { get; }

        /// <summary>
        /// Verifies logins.
        /// </summary>
        public RuntimeLoginProber Prober { get; }

        /// <summary>
        /// Finds login locations.
        /// </summary>
        public RuntimeLoginDiscovery Discovery { get; }

        /// <summary>
        /// Builds sign-in guidance.
        /// </summary>
        public RuntimeLoginSignInBuilder SignIn { get; }

        /// <summary>
        /// Imports credentials.
        /// </summary>
        public RuntimeLoginImporter Importer { get; }

        /// <summary>
        /// Opens sign-in terminals on this host's desktop for <c>runtimeLoginOpenTerminal</c> requests, or null (the
        /// default) when this host does not open terminals; such requests are then answered Unsupported.
        /// </summary>
        public RuntimeLoginTerminalLauncher? TerminalLauncher { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly Regex _SafeLoginId = new Regex("^[A-Za-z0-9_-]{1,128}$", RegexOptions.CultureInvariant);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for this host.
        /// </summary>
        /// <param name="planner">The planner, or null for <see cref="RuntimeLoginHost.Planner"/>.</param>
        /// <param name="leases">The host's leases, or null for <see cref="RuntimeLoginHost.Leases"/>.</param>
        /// <param name="keychainBridge">The Claude Code Keychain bridge, or null for <see cref="ClaudeKeychainBridge.Default"/>.</param>
        public RuntimeLoginHostOperations(RuntimeLoginEnvironmentPlanner? planner = null, RuntimeLoginLeases? leases = null, ClaudeKeychainBridge? keychainBridge = null)
        {
            Planner = planner ?? RuntimeLoginHost.Planner;
            RuntimeLoginLeases hostLeases = leases ?? RuntimeLoginHost.Leases;
            ClaudeKeychainBridge bridge = keychainBridge ?? ClaudeKeychainBridge.Default;
            Prober = new RuntimeLoginProber(Planner, hostLeases) { KeychainBridge = bridge };
            Discovery = new RuntimeLoginDiscovery(Prober);
            SignIn = new RuntimeLoginSignInBuilder(Planner);
            Importer = new RuntimeLoginImporter(Planner, hostLeases) { KeychainBridge = bridge };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Point every component at one executable for a harness (for example a full path, or a fake in tests).
        /// </summary>
        /// <param name="runtime">The harness.</param>
        /// <param name="executable">Command name or path.</param>
        /// <exception cref="ArgumentNullException">executable is null or empty.</exception>
        public void SetExecutable(AgentRuntimeEnum runtime, string executable)
        {
            if (String.IsNullOrWhiteSpace(executable)) throw new ArgumentNullException(nameof(executable));
            Prober.Executables[runtime] = executable;
            SignIn.Executables[runtime] = executable;
        }

        /// <summary>
        /// Read host environment variables (host default locations such as CLAUDE_CONFIG_DIR or CODEX_HOME, and keyring
        /// detection) through a lookup instead of the process environment, for tests and embedded hosts.
        /// </summary>
        /// <param name="lookup">Reads a host environment variable.</param>
        /// <exception cref="ArgumentNullException">lookup is null.</exception>
        public void SetEnvironmentLookup(Func<string, string?> lookup)
        {
            if (lookup == null) throw new ArgumentNullException(nameof(lookup));
            Prober.EnvironmentLookup = lookup;
            Importer.EnvironmentLookup = lookup;
        }

        /// <inheritdoc />
        public async Task<HarborRuntimeLoginReply> HandleAsync(HarborRuntimeLoginRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            HarborRuntimeLoginReply reply = request.CreateReply();
            reply.HostPlatform = Planner.Platform.Platform;
            try
            {
                switch (request)
                {
                    case HarborCodexModelsRequest models:
                        try
                        {
                            RuntimeLogin account = new() { Runtime = AgentRuntimeEnum.Codex, Mode = models.Mode, ConfigDirectory = models.ConfigDirectory };
                            ((HarborCodexModelsResult)reply).Models = await CodexModelCatalog.ReadAsync(account, token).ConfigureAwait(false);
                            reply.Success = true;
                        }
                        catch (Exception) when (!token.IsCancellationRequested)
                        {
                            reply.Fail(RuntimeLoginHostErrorEnum.Failed, "Unable to read Codex models on this Harbor.");
                        }
                        break;
                    case HarborRuntimeLoginProbeRequest probe:
                        await ProbeAsync(probe, (HarborRuntimeLoginProbeResult)reply, token).ConfigureAwait(false);
                        break;
                    case HarborRuntimeLoginDiscoverRequest discover:
                        ((HarborRuntimeLoginDiscoverResult)reply).Candidates = await Discovery.DiscoverAsync(discover.ManagedRoot, discover.TimeoutSeconds, token).ConfigureAwait(false);
                        reply.Success = true;
                        break;
                    case HarborRuntimeLoginSignInRequest signIn:
                        PrepareSignIn(signIn, (HarborRuntimeLoginSignInResult)reply);
                        break;
                    case HarborRuntimeLoginImportRequest import:
                        await ImportAsync(import, (HarborRuntimeLoginImportResult)reply, token).ConfigureAwait(false);
                        break;
                    case HarborRuntimeLoginOpenTerminalRequest terminal:
                        OpenTerminal(terminal, (HarborRuntimeLoginOpenTerminalResult)reply);
                        break;
                    default:
                        reply.Fail(RuntimeLoginHostErrorEnum.Unsupported, "This host does not know the runtime login request " + request.GetType().Name + "; update it.");
                        break;
                }
            }
            catch (RuntimeLoginBusyException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.Busy, ex.Message);
            }
            catch (NotSupportedException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.Unsupported, ex.Message);
            }
            catch (FileNotFoundException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.NotFound, ex.Message);
            }
            catch (InvalidDataException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.InvalidRequest, ex.Message);
            }
            catch (RuntimeLoginUnavailableException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.InvalidRequest, ex.Message);
            }
            catch (ArgumentException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.InvalidRequest, UserFacingExceptionMessage.For(ex));
            }
            catch (IOException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.InvalidRequest, ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.Failed, ex.Message);
            }

            return reply;
        }

        #endregion

        #region Private-Methods

        private async Task ProbeAsync(HarborRuntimeLoginProbeRequest request, HarborRuntimeLoginProbeResult reply, CancellationToken token)
        {
            RuntimeLoginProbeResult result = await Prober.ProbeAsync(request.Runtime, request.LoginId, request.Mode, request.ConfigDirectory, request.LastLaunchAuthFailed, request.TimeoutSeconds, token).ConfigureAwait(false);
            reply.Success = true;
            reply.Status = result.Status;
            reply.StatusDetail = result.StatusDetail;
            reply.AccountEmail = result.AccountEmail;
            reply.AccountOrganization = result.AccountOrganization;
            reply.AccountPlan = result.AccountPlan;
            reply.LoginExpiresUtc = result.LoginExpiresUtc;
            reply.ResolvedDirectory = SafeResolve(request.ConfigDirectory);
        }

        private void PrepareSignIn(HarborRuntimeLoginSignInRequest request, HarborRuntimeLoginSignInResult reply)
        {
            if (String.IsNullOrWhiteSpace(request.LoginId) || !_SafeLoginId.IsMatch(request.LoginId!))
                throw new ArgumentException("The sign-in request needs a login id of letters, digits, '_' and '-'.", nameof(request));

            string? directory = null;
            if (request.Mode != RuntimeLoginModeEnum.HostDefault)
            {
                IRuntimeLoginPlatform platform = Planner.Platform;
                if (String.IsNullOrWhiteSpace(request.ConfigDirectory))
                {
                    string root = String.IsNullOrWhiteSpace(request.ManagedRoot) ? platform.ManagedRoot : platform.ResolveDirectory(request.ManagedRoot!);
                    directory = Path.Combine(root, request.LoginId!);
                }
                else
                {
                    directory = platform.ResolveDirectory(request.ConfigDirectory!);
                }

                // UX2-T20: showing sign-in commands writes nothing. The commands create a missing directory owner-only when
                // they run, and the terminal opener creates it before it starts the sign-in.
                platform.EnsureLoginDirectoryAllowed(directory);
                reply.CreatedDirectory = false;
            }

            RuntimeLoginSignIn guidance = SignIn.Build(request.LoginId!, request.Runtime, request.Name, request.Mode, directory);
            reply.Success = true;
            reply.ConfigDirectory = directory;
            reply.Commands = guidance.Commands;
            reply.Notes = guidance.Notes;
            reply.NoteDetails = guidance.NoteDetails;
        }

        private void OpenTerminal(HarborRuntimeLoginOpenTerminalRequest request, HarborRuntimeLoginOpenTerminalResult reply)
        {
            RuntimeLoginTerminalLauncher? launcher = TerminalLauncher;
            if (launcher == null)
            {
                reply.Fail(RuntimeLoginHostErrorEnum.Unsupported, "This host does not open sign-in terminals. Run the sign-in command in a terminal on it instead.");
                return;
            }

            RuntimeLoginTerminalOutcome outcome = launcher.OpenSignIn(request.Runtime, request.Name, request.Mode, request.ConfigDirectory);
            reply.Success = true;
            reply.Opened = outcome.Opened;
            reply.Message = outcome.Opened ? null : outcome.Error;
            reply.Command = outcome.Command;
            reply.WorkingDirectory = outcome.WorkingDirectory;
        }

        private async Task ImportAsync(HarborRuntimeLoginImportRequest request, HarborRuntimeLoginImportResult reply, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(request.LoginId)) throw new ArgumentException("The import request needs a login id.", nameof(request));
            RuntimeLoginImportOutcome outcome = await Importer.ImportAsync(request.Runtime, request.LoginId!, request.Mode, request.ConfigDirectory, request.Source, request.Path, token).ConfigureAwait(false);
            reply.Success = true;
            reply.ImportedFiles = outcome.ImportedFiles;
            reply.WroteKeychainItem = outcome.WroteKeychainItem;
            reply.Warning = outcome.Warning;
        }

        private string? SafeResolve(string? directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) return null;
            try
            {
                return Planner.Platform.ResolveDirectory(directory!);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        #endregion
    }
}
