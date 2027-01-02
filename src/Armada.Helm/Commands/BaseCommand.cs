namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Net.Sockets;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;
    using Armada.Tui.Screens.ChatSetup;

    /// <summary>
    /// Base command providing typed API client to the Admiral API.
    /// Talks to the Admiral chosen by --server/--profile, ARMADA_SERVER_URL, the active profile, or the local default
    /// (see <see cref="AdmiralTargetResolver"/>). Falls back to an embedded in-process Admiral only when no
    /// server was named and the local Admiral is not reachable; never in place of a named one.
    /// Auto-initializes settings on first use.
    /// </summary>
    public abstract class BaseCommand<TSettings> : AsyncCommand<TSettings> where TSettings : CommandSettings
    {
        #region Private-Members

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Converters = { new OpenEnumConverterFactory() }
        };
        private static readonly JsonSerializerOptions _ResponseJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            Converters = { new OpenEnumConverterFactory() }
        };
        private const int _ApiTimeoutMs = 100000;
        private ArmadaClient? _ApiClient;
        private LastAnswerHandler? _ApiAnswer;
        private HttpMessageHandler? _Handler;
        private HttpClient? _Client;
        private bool _ServerReady = false;
        private ArmadaSettings? _CachedSettings;
        private bool _AutoInitDone = false;
        private AdmiralTargetRequest _TargetRequest = new AdmiralTargetRequest();
        private AdmiralTarget? _Target;
        private bool _TargetNoticeShown = false;
        private bool _Json = false;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Capture the targeting options (--server, --token, --profile) before the command runs.
        /// </summary>
        /// <param name="context">Command context.</param>
        /// <param name="settings">Settings.</param>
        /// <returns>Validation result.</returns>
        public override ValidationResult Validate(CommandContext context, TSettings settings)
        {
            if (settings is TargetSettings ts)
            {
                _TargetRequest = new AdmiralTargetRequest { Server = ts.Server, Token = ts.Token, Profile = ts.Profile };
                _Json = settings is OutputSettings output && output.Json;
            }

            return base.Validate(context, settings);
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Commands that act only on this machine's Admiral (its process, settings file, or data) return their name and
        /// the reason; they are refused with <see cref="AdmiralTargetErrorEnum.LocalOnlyCommand"/> when a remote target is
        /// selected, instead of silently acting on the local Admiral. Null (the default) for remote-capable commands.
        /// </summary>
        protected virtual LocalOnlyCommandInfo? LocalOnly
        {
            get { return null; }
        }

        /// <summary>
        /// The Admiral this command talks to, resolved once per command (flag, environment, active profile, local).
        /// Throws <see cref="AdmiralTargetException"/> for a bad URL or profile, and for a local-only command with a
        /// remote target.
        /// </summary>
        /// <returns>Target.</returns>
        protected AdmiralTarget GetTarget()
        {
            if (_Target != null) return _Target;
            ArmadaSettings local = LoadLocalSettings();
            AdmiralTargetResolver resolver = AdmiralTargetResolver.CreateDefault(local.AdmiralPort);
            AdmiralTarget target = resolver.ResolveAsync(_TargetRequest).GetAwaiter().GetResult();
            LocalOnlyCommandInfo? localOnly = LocalOnly;
            if (localOnly != null && !target.IsLocal)
            {
                throw new AdmiralTargetException(
                    AdmiralTargetErrorEnum.LocalOnlyCommand,
                    "'armada " + localOnly.CommandName + "' acts only on this machine's Admiral (" + localOnly.Reason + "), but the target is "
                    + target.Describe() + ". Remove --server/--profile, unset " + AdmiralTargetResolver.ServerUrlEnvironmentVariable
                    + ", pass --profile local, or run 'armada profile use local'.",
                    localOnly.CommandName);
            }

            _Target = target;
            ShowTargetNotice(target);
            return target;
        }

        /// <summary>
        /// Resolve the target now, so a local-only command is refused before it touches anything.
        /// </summary>
        protected void RequireTarget()
        {
            GetTarget();
        }

        /// <summary>
        /// True when the resolved target is this machine's Admiral.
        /// </summary>
        /// <returns>True for local.</returns>
        protected bool IsLocalTarget()
        {
            return GetTarget().IsLocal;
        }

        /// <summary>
        /// Check if JSON output mode is enabled.
        /// </summary>
        protected bool IsJsonMode(TSettings settings)
        {
            if (settings is OutputSettings output) return output.Json;
            return false;
        }

        /// <summary>
        /// Build pagination querystring parameters from settings.
        /// </summary>
        protected string BuildPaginationQuery(TSettings settings)
        {
            List<string> parts = new List<string>();
            if (settings is BaseSettings bs)
            {
                if (bs.MaxResults.HasValue) parts.Add("maxResults=" + bs.MaxResults.Value);
                if (bs.Skip.HasValue) parts.Add("skip=" + bs.Skip.Value);
                if (!String.IsNullOrEmpty(bs.ContinuationToken)) parts.Add("continuationToken=" + Uri.EscapeDataString(bs.ContinuationToken));
            }
            return parts.Count > 0 ? string.Join("&", parts) : "";
        }

        /// <summary>
        /// Append pagination query params to a path.
        /// </summary>
        protected string AppendPagination(string path, TSettings settings)
        {
            string pq = BuildPaginationQuery(settings);
            if (string.IsNullOrEmpty(pq)) return path;
            return path + (path.Contains("?") ? "&" : "?") + pq;
        }

        /// <summary>
        /// Write an object as JSON to stdout.
        /// </summary>
        protected void WriteJson(object? value)
        {
            string json = JsonSerializer.Serialize(value, _JsonOptions);
            Console.WriteLine(json);
        }

        /// <summary>
        /// Write a server response as JSON the way the Admiral sends it: null fields are left out, so request-only
        /// fields (for example a login's API key input) never appear as <c>null</c>.
        /// </summary>
        /// <param name="value">Response object.</param>
        protected void WriteResponseJson(object? value)
        {
            string json = JsonSerializer.Serialize(value, _ResponseJsonOptions);
            Console.WriteLine(json);
        }

        /// <summary>
        /// Asks the person for their password when an act needs fresh proof that they are present. It asks on the terminal
        /// only: with --json or a pipe the act is refused instead.
        /// </summary>
        protected virtual IElevationPrompt ElevationPrompt
        {
            get { return new TerminalElevationPrompt(_Json); }
        }

        /// <summary>
        /// Get the base URL of the target Admiral (see <see cref="GetTarget"/>).
        /// </summary>
        protected string GetBaseUrl()
        {
            return GetTarget().BaseUrl;
        }

        /// <summary>
        /// The local Admiral's base URL (<c>http://127.0.0.1:&lt;admiralPort&gt;</c>), whatever the target.
        /// </summary>
        /// <returns>URL.</returns>
        protected string GetLocalBaseUrl()
        {
            return AdmiralTargetResolver.LocalBaseUrl((_CachedSettings ?? LoadLocalSettings()).AdmiralPort);
        }

        /// <summary>
        /// Create a short-lived HTTP client carrying the target's credential, for the server control endpoints (stop,
        /// restart), which always require an admin credential. It checks no contract: a CLI of one release must be able to
        /// stop an Admiral of another to update it.
        /// </summary>
        /// <param name="timeout">Request timeout.</param>
        /// <returns>HTTP client; the caller disposes it.</returns>
        protected HttpClient CreateAdminHttpClient(TimeSpan timeout)
        {
            HttpClient client = new HttpClient { Timeout = timeout };
            GetTarget().ApplyCredentials(client.DefaultRequestHeaders);
            return client;
        }

        /// <summary>
        /// Get cached local settings, loading from disk on first access. Auto-initializes the local settings file
        /// when no config file exists and the target is the local Admiral.
        /// </summary>
        protected ArmadaSettings GetSettings()
        {
            if (_CachedSettings != null) return _CachedSettings;

            _CachedSettings = LoadLocalSettings();

            if (!_AutoInitDone && GetTarget().IsLocal)
            {
                _AutoInitDone = true;
                AutoInitializeIfNeeded(_CachedSettings);
            }

            return _CachedSettings;
        }

        /// <summary>
        /// The shared HTTP client for the target, with its credential headers applied.
        /// </summary>
        /// <returns>Client.</returns>
        protected HttpClient GetHttpClient()
        {
            if (_Client != null) return _Client;
            AdmiralTarget target = GetTarget();
            HttpClient client = new HttpClient(GetHandler());
            target.ApplyCredentials(client.DefaultRequestHeaders);
            _Client = client;
            return client;
        }

        /// <summary>
        /// Get the typed API client for the target, initializing if needed. Send requests through
        /// <see cref="CallAsync{T}(Func{ArmadaClient, Task{T}})"/>, which reports their failures.
        /// </summary>
        /// <returns>Client.</returns>
        protected ArmadaClient GetApiClient()
        {
            if (_ApiClient == null)
            {
                _ApiAnswer = new LastAnswerHandler(GetHandler());
                _ApiClient = CreateApiClient(_ApiTimeoutMs, _ApiAnswer);
            }

            return _ApiClient;
        }

        /// <summary>
        /// Create a typed API client that carries the target's credential.
        /// </summary>
        /// <param name="timeoutMs">Timeout of one request, in milliseconds.</param>
        /// <param name="handler">HTTP handler; null uses the client's own, which also checks the contract.</param>
        /// <returns>Client; the caller disposes it.</returns>
        protected ArmadaClient CreateApiClient(int timeoutMs, HttpMessageHandler? handler = null)
        {
            AdmiralTarget target = GetTarget();
            ArmadaClientOptions options = new ArmadaClientOptions(target.BaseUrl);
            if (CredentialTokens.IsSession(target.Token)) options.Token = target.Token;
            else options.BearerToken = target.Token;

            options.UserAgent = "Armada.Helm";
            options.TimeoutMs = timeoutMs;
            return new ArmadaClient(options, handler);
        }

        /// <summary>
        /// Send requests with the typed API client, one after the other, and return their result.
        /// </summary>
        /// <typeparam name="T">Result type.</typeparam>
        /// <param name="call">The call.</param>
        /// <returns>The result of the call; null also when the Admiral answered with a JSON null.</returns>
        /// <exception cref="ArgumentNullException">call is null.</exception>
        /// <exception cref="HttpRequestException">The Admiral refused the request (with its status code) or did not answer.</exception>
        /// <exception cref="JsonException">The answer is empty or not the expected JSON.</exception>
        protected async Task<T?> CallAsync<T>(Func<ArmadaClient, Task<T?>> call) where T : class
        {
            T? result = null;
            await CallAsync(async client => { result = await call(client).ConfigureAwait(false); }).ConfigureAwait(false);
            // The client returns null for an empty answer too. That is a failure here, not "nothing found".
            if (result == null && _ApiAnswer?.Body != null && String.IsNullOrWhiteSpace(_ApiAnswer.Body)) return JsonSerializer.Deserialize<T>(_ApiAnswer.Body, _JsonOptions);
            return result;
        }

        /// <summary>
        /// Send requests with the typed API client, for a route without a result.
        /// </summary>
        /// <param name="call">The call.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">call is null.</exception>
        /// <exception cref="HttpRequestException">The Admiral refused the request (with its status code) or did not answer.</exception>
        protected async Task CallAsync(Func<ArmadaClient, Task> call)
        {
            ArgumentNullException.ThrowIfNull(call);
            ArmadaClient client = GetApiClient();
            _ApiAnswer?.Forget();
            try
            {
                await call(client).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                throw ApiFailure(ex);
            }
        }

        /// <summary>
        /// Ensure the Admiral is reachable. For the local Admiral, ensures a default fleet exists, and starts the embedded
        /// server if needed when nobody named a server (<see cref="AdmiralTarget.MayStartServer"/>). For any other target, only checks reachability: it never starts a local server and
        /// never creates data implicitly.
        /// </summary>
        /// <exception cref="AdmiralTargetException">Unreachable, for a named server that does not answer.</exception>
        protected async Task EnsureServerAsync()
        {
            if (_ServerReady) return;

            AdmiralTarget target = GetTarget();
            bool healthy = await GetApiClient().HealthCheckAsync().ConfigureAwait(false);
            if (!healthy && target.IsLocal && !target.MayStartServer)
            {
                throw new AdmiralTargetException(
                    AdmiralTargetErrorEnum.Unreachable,
                    "Cannot reach " + target.DescribeAdmiral() + ": GET /api/v1/status/health failed. Nothing was started, because this address was given. "
                    + "Start this machine's Admiral with: armada server start");
            }

            if (!target.IsLocal)
            {
                if (!healthy)
                {
                    throw new AdmiralTargetException(
                        AdmiralTargetErrorEnum.Unreachable,
                        "Cannot reach " + target.DescribeAdmiral() + ": GET /api/v1/status/health failed. Check the URL, that the Admiral listens on a "
                        + "non-loopback rest.hostname (or sits behind your proxy), and the firewall. Armada never starts a local server for a remote target.");
                }

                _ServerReady = true;
                return;
            }

            if (!healthy)
            {
                Notice("[dim]Admiral not running -- starting embedded server...[/]");
                await EmbeddedServer.StartAsync().ConfigureAwait(false);

                string? notice = FirstSignInNotice.Read((_CachedSettings ?? LoadLocalSettings()).DataDirectory);
                if (notice != null) Console.Error.WriteLine("armada: " + notice);
            }

            // Mark server as available (whether external or embedded)
            // to prevent re-checking on every API call.
            _ServerReady = true;

            // Ensure default fleet exists
            await EnsureDefaultFleetAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Ensure a default fleet exists, creating one if needed.
        /// </summary>
        protected async Task EnsureDefaultFleetAsync()
        {
            try
            {
                EnumerationResult<Fleet>? fleetResult = await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false);
                List<Fleet>? fleets = fleetResult?.Objects;
                if (fleets != null && fleets.Count > 0) return;

                // Create default fleet
                Fleet? defaultFleet = await PostAsync<Fleet>("/api/v1/fleets", new
                {
                    Name = Constants.DefaultFleetName,
                    Description = "Default fleet (auto-created)"
                }).ConfigureAwait(false);

                if (defaultFleet != null)
                {
                    Notice($"[dim]Created default fleet.[/]");
                }
            }
            catch
            {
                // Best-effort; don't block command execution
            }
        }

        /// <summary>
        /// Ensure at least one captain exists, auto-creating if needed.
        /// Returns the list of captains (may be empty if creation failed).
        /// </summary>
        protected async Task<List<Captain>> EnsureCaptainsAsync()
        {
            EnumerationResult<Captain>? captainResult = await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false);
            List<Captain>? captains = captainResult?.Objects;
            if (captains != null && captains.Count > 0) return captains;

            // Runtime detection looks at this machine's PATH, which says nothing about the remote Admiral or its
            // Harbors, so never auto-create captains on a remote target.
            if (!IsLocalTarget())
            {
                HelmConsole.Error.MarkupLine("[red]No captains on " + Markup.Escape(GetTarget().Describe()) + ".[/]");
                AnsiConsole.MarkupLine("[dim]Add one there with: armada captain add <name> --runtime <runtime> (it runs on the Admiral's host or a Harbor).[/]");
                return new List<Captain>();
            }

            // Auto-detect runtime
            ArmadaSettings settings = GetSettings();
            Armada.Core.Enums.AgentRuntimeEnum runtimeValue = Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode;

            if (!string.IsNullOrEmpty(settings.DefaultRuntime))
            {
                if (!AgentRuntimeParser.TryParse(settings.DefaultRuntime, out runtimeValue))
                {
                    HelmConsole.Error.MarkupLine("[red]DefaultRuntime setting: " + Markup.Escape(AgentRuntimeParser.DescribeInvalid(settings.DefaultRuntime)) + "[/]");
                    return new List<Captain>();
                }

                if (runtimeValue == Armada.Core.Enums.AgentRuntimeEnum.Mux)
                {
                    AnsiConsole.MarkupLine("[yellow]DefaultRuntime is set to Mux, but Armada cannot auto-create a Mux captain without a named endpoint.[/]");
                    AnsiConsole.MarkupLine("[dim]Create one explicitly with: armada captain add <name> --runtime mux --mux-endpoint <endpoint-name>[/]");
                    return new List<Captain>();
                }
            }
            else
            {
                Armada.Core.Enums.AgentRuntimeEnum? detected = RuntimeDetectionService.DetectDefaultRuntime();
                if (detected == null)
                {
                    HelmConsole.Error.MarkupLine("[red]No agent runtimes found on PATH.[/]");
                    AnsiConsole.MarkupLine($"[dim]Install Claude Code: {RuntimeDetectionService.GetInstallHint(Armada.Core.Enums.AgentRuntimeEnum.ClaudeCode)}[/]");
                    AnsiConsole.MarkupLine($"[dim]Install Codex:       {RuntimeDetectionService.GetInstallHint(Armada.Core.Enums.AgentRuntimeEnum.Codex)}[/]");
                    AnsiConsole.MarkupLine($"[dim]Install Mux:         {RuntimeDetectionService.GetInstallHint(Armada.Core.Enums.AgentRuntimeEnum.Mux)}[/]");
                    return new List<Captain>();
                }

                if (detected.Value == Armada.Core.Enums.AgentRuntimeEnum.Mux)
                {
                    AnsiConsole.MarkupLine("[yellow]Mux was detected, but Armada cannot auto-create a Mux captain without a named endpoint.[/]");
                    AnsiConsole.MarkupLine("[dim]Create one explicitly with: armada captain add <name> --runtime mux --mux-endpoint <endpoint-name>[/]");
                    return new List<Captain>();
                }

                runtimeValue = detected.Value;
            }

            // Create a captain
            Captain? captain = await PostAsync<Captain>("/api/v1/captains", new
            {
                Name = "captain-1",
                Runtime = runtimeValue
            }).ConfigureAwait(false);

            if (captain != null)
            {
                AnsiConsole.MarkupLine($"[dim]Auto-created captain-1 ({runtimeValue}).[/]");
                return new List<Captain> { captain };
            }

            return new List<Captain>();
        }

        /// <summary>
        /// Resolve a vessel from the current working directory, or auto-register it.
        /// </summary>
        /// <param name="repoPath">Optional explicit repo path or URL. If null, uses CWD.</param>
        /// <returns>Vessel ID if resolved, null otherwise.</returns>
        protected async Task<string?> ResolveOrRegisterVesselAsync(string? repoPath = null)
        {
            string directory = repoPath ?? Directory.GetCurrentDirectory();

            // If it's a URL, handle inline registration
            if (directory.StartsWith("http://") || directory.StartsWith("https://") || directory.StartsWith("git@"))
            {
                return await RegisterVesselFromUrlAsync(directory).ConfigureAwait(false);
            }

            // Resolve "." to CWD
            if (directory == ".") directory = Directory.GetCurrentDirectory();

            // Check if it's a git repo
            if (!GitInference.IsGitRepository(directory))
            {
                HelmConsole.Error.MarkupLine($"[red]Not a git repository:[/] {Markup.Escape(directory)}");
                return null;
            }

            string? remoteUrl = GitInference.GetRemoteUrl(directory);
            string root = GitInference.GetRepoRoot(directory) ?? directory;

            // Check existing vessels
            EnumerationResult<Vessel>? vesselResult = await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false);
            List<Vessel>? vessels = vesselResult?.Objects;
            if (vessels != null && vessels.Count > 0)
            {
                Vessel? match = null;

                // Match by remote URL
                if (!string.IsNullOrEmpty(remoteUrl))
                {
                    match = EntityResolver.ResolveVesselByRemoteUrl(vessels, remoteUrl);
                }

                // A repository without a matching remote can still be the registered working folder of a vessel.
                if (match == null && IsLocalTarget())
                {
                    match = vessels.Find(v => IsSameFolder(v.WorkingDirectory, directory) || IsSameFolder(v.WorkingDirectory, root));
                }

                if (match != null)
                {
                    // Backfill WorkingDirectory if it's missing and we're in a git repo. A local path means nothing to a
                    // remote Admiral, so only the local Admiral gets it.
                    if (IsLocalTarget() && string.IsNullOrEmpty(match.WorkingDirectory))
                    {
                        match.WorkingDirectory = root;
                        try { await PutAsync<Vessel>($"/api/v1/vessels/{match.Id}", match).ConfigureAwait(false); }
                        catch { }
                    }

                    return match.Id;
                }
            }

            // Auto-register
            if (string.IsNullOrEmpty(remoteUrl))
            {
                HelmConsole.Error.MarkupLine("[red]No git remote 'origin' found.[/] Register a vessel manually with [green]armada vessel add[/], or name a registered one with [green]--vessel <name>[/].");
                return null;
            }

            // The first repository of an Admiral, and one named with --repo, is registered without a question. Any other
            // is asked about: the person may have meant a vessel that is registered already.
            if (repoPath == null && vessels != null && vessels.Count > 0 && !ConfirmNewRepository(root, remoteUrl, vessels))
                return null;

            return await RegisterVesselFromUrlAsync(remoteUrl).ConfigureAwait(false);
        }

        private static bool ConfirmNewRepository(string root, string remoteUrl, List<Vessel> vessels)
        {
            HelmConsole.Error.MarkupLine("[gold1]This repository is not registered with Armada:[/] " + Markup.Escape(root) + " (" + Markup.Escape(remoteUrl) + ")");
            if (AnsiConsole.Profile.Capabilities.Interactive && !Console.IsInputRedirected)
            {
                if (AnsiConsole.Confirm("Register it and go on?")) return true;
            }

            HelmConsole.Error.MarkupLine("[red]Nothing was dispatched.[/] To register this repository, add [green]--repo .[/] to the command. To work on a registered one, add [green]--vessel <name>[/]:");
            foreach (Vessel vessel in vessels.Take(10)) HelmConsole.Error.MarkupLine("  - " + Markup.Escape(vessel.Name) + " (" + Markup.Escape(vessel.Id) + ")");
            if (vessels.Count > 10) HelmConsole.Error.MarkupLine("  and " + (vessels.Count - 10) + " more: [green]armada vessel list[/]");
            return false;
        }

        private static bool IsSameFolder(string? registered, string directory)
        {
            if (String.IsNullOrWhiteSpace(registered)) return false;
            StringComparison comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            return String.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(registered)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)), comparison);
        }

        /// <summary>
        /// Read the last lines of a session log through the REST API (used for remote targets, whose log files live on
        /// the Admiral's host).
        /// </summary>
        /// <param name="kind"><c>missions</c> or <c>captains</c>.</param>
        /// <param name="id">Mission or captain id.</param>
        /// <param name="lineCount">Lines to return from the end.</param>
        /// <returns>The page; <see cref="RemoteLogResponse.TotalLines"/> is the log length.</returns>
        protected async Task<RemoteLogResponse> GetRemoteLogTailAsync(string kind, string id, int lineCount)
        {
            RemoteLogResponse? probe = await GetAsync<RemoteLogResponse>("/api/v1/" + kind + "/" + Uri.EscapeDataString(id) + "/log?lines=1&offset=0").ConfigureAwait(false);
            int total = probe?.TotalLines ?? 0;
            int count = Math.Max(1, lineCount);
            int offset = Math.Max(0, total - count);
            RemoteLogResponse? page = await GetRemoteLogPageAsync(kind, id, offset, count).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Read a page of a session log through the REST API.
        /// </summary>
        /// <param name="kind"><c>missions</c> or <c>captains</c>.</param>
        /// <param name="id">Mission or captain id.</param>
        /// <param name="offset">First line (0-based).</param>
        /// <param name="lineCount">Maximum lines.</param>
        /// <returns>The page.</returns>
        protected async Task<RemoteLogResponse> GetRemoteLogPageAsync(string kind, string id, int offset, int lineCount)
        {
            RemoteLogResponse? page = await GetAsync<RemoteLogResponse>("/api/v1/" + kind + "/" + Uri.EscapeDataString(id) + "/log?lines=" + Math.Max(1, lineCount) + "&offset=" + Math.Max(0, offset)).ConfigureAwait(false);
            return page ?? new RemoteLogResponse();
        }

        /// <summary>
        /// How the freeze with an ID ends, for the person who runs the command.
        /// </summary>
        /// <param name="id">Freeze ID.</param>
        /// <returns>Markup; when the freeze cannot be read, where to see who may release it.</returns>
        protected async Task<string> ReleaseHintAsync(string id)
        {
            const string unread = "[green]armada freeze list[/] says who may release it.";
            try
            {
                FreezeDetail? detail = await GetAsync<FreezeDetail>("/api/v1/freezes/" + Uri.EscapeDataString(id)).ConfigureAwait(false);
                return detail == null ? unread : MemberHints.Release(detail.Freeze);
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is HttpRequestException)
            {
                return unread;
            }
        }

        /// <summary>
        /// The signed-in user when they have no administrator rights, so that a hint names a step they may take.
        /// </summary>
        /// <returns>The user, or null for an administrator and when the Admiral does not say.</returns>
        protected async Task<UserMaster?> ReadMemberAsync()
        {
            try
            {
                UserMaster? user = (await GetAsync<WhoAmIResult>("/api/v1/whoami").ConfigureAwait(false))?.User;
                return user == null || user.IsAdmin || user.IsTenantAdmin ? null : user;
            }
            catch (Exception ex) when (ex is AdmiralTargetException || ex is HttpRequestException)
            {
                return null;
            }
        }

        /// <summary>
        /// Send a GET request and deserialize the response.
        /// </summary>
        protected async Task<T?> GetAsync<T>(string path) where T : class
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().GetAsync(GetBaseUrl() + path).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "GET " + path).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        /// <summary>
        /// Send a GET request and read the bytes of the response.
        /// </summary>
        /// <param name="path">Route path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The bytes.</returns>
        protected async Task<byte[]> DownloadAsync(string path, CancellationToken token = default)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            using (HttpResponseMessage response = await GetHttpClient().GetAsync(GetBaseUrl() + path, token).ConfigureAwait(false))
            {
                if (!response.IsSuccessStatusCode) throw await FailAsync(response, "GET " + path).ConfigureAwait(false);
                return await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Every row of a paged GET list, read page by page, for a command that looks a name up, acts on all rows or counts
        /// them. A command that shows a list reads one page and says how to read the rest.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="path">Route path, with filters but without paging parameters.</param>
        /// <returns>One result that holds all rows.</returns>
        protected async Task<EnumerationResult<T>> GetAllAsync<T>(string path)
        {
            string separator = path.Contains('?') ? "&" : "?";
            List<T> all = await ArmadaPaging.ReadAllAsync(new PagedQuery(), (query, ct) =>
                GetAsync<EnumerationResult<T>>(path + separator + String.Join("&", PagingArguments.Parts(query)))).ConfigureAwait(false);
            return new EnumerationResult<T> { Objects = all, TotalRecords = all.Count };
        }

        /// <summary>
        /// Every row of a paged <c>POST .../enumerate</c> route, read 1000 at a time (each request returns one page).
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="path">Route path.</param>
        /// <param name="query">Filters, or null for none. Its paging is set here.</param>
        /// <returns>All rows, or null when the first page could not be read.</returns>
        protected async Task<List<T>?> EnumerateAllAsync<T>(string path, PagedQuery? query = null)
        {
            List<T> all = new List<T>();
            object? filters = query;
            query ??= new PagedQuery();
            query.MaxResults = CollectionLimits.MaxPageSize;
            for (int read = 0; read < 100; read++)
            {
                EnumerationResult<T>? page = await PostAsync<EnumerationResult<T>>(path, filters ?? new { query.MaxResults, query.ContinuationToken }).ConfigureAwait(false);
                if (page == null) return read == 0 ? null : all;
                all.AddRange(page.Objects);
                if (!query.MoveNext(page)) break;
            }

            return all;
        }

        /// <summary>
        /// Send a POST request with a body and deserialize the response.
        /// </summary>
        protected async Task<T?> PostAsync<T>(string path, object body) where T : class
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().PostAsJsonAsync(GetBaseUrl() + path, body, _JsonOptions).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "POST " + path).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        /// <summary>
        /// Create a mission with <c>POST /api/v1/missions</c>. The Admiral replies with the bare mission when a captain
        /// took it and with <c>{ Mission, Warning }</c> when the mission stays Pending; both shapes are read, so the
        /// caller always gets the server's created mission (never a default-constructed one) and the warning.
        /// </summary>
        /// <param name="body">Mission request body.</param>
        /// <returns>The created mission and optional warning, or null when the reply had no body.</returns>
        protected async Task<MissionDispatchResult?> CreateMissionAsync(object body)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().PostAsJsonAsync(GetBaseUrl() + "/api/v1/missions", body, _JsonOptions).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "POST /api/v1/missions").ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return MissionDispatchResult.Parse(json);
        }

        /// <summary>
        /// Send a POST request without a body.
        /// </summary>
        protected async Task PostAsync(string path)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().PostAsync(GetBaseUrl() + path, null).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "POST " + path).ConfigureAwait(false);
        }

        /// <summary>
        /// Request local shutdown and wait until the health endpoint refuses a connection.
        /// </summary>
        /// <param name="stopRequest">The existing authenticated stop request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True only when the local health endpoint refuses connections.</returns>
        protected async Task<bool> StopLocalServerAndWaitAsync(Func<Task> stopRequest, CancellationToken token)
        {
            using (HttpClient client = CreateAdminHttpClient(TimeSpan.FromSeconds(3)))
            {
                string healthUrl = GetBaseUrl() + "/api/v1/status/health";
                if (await HealthEndpointRefusesConnectionAsync(client, healthUrl, token).ConfigureAwait(false)) return true;

                try
                {
                    await stopRequest().ConfigureAwait(false);
                }
                catch
                {
                    return false;
                }

                long deadline = System.Diagnostics.Stopwatch.GetTimestamp() + (long)(30 * System.Diagnostics.Stopwatch.Frequency);
                while (System.Diagnostics.Stopwatch.GetTimestamp() < deadline && !token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250), token).ConfigureAwait(false);
                    if (await HealthEndpointRefusesConnectionAsync(client, healthUrl, token).ConfigureAwait(false)) return true;
                }

                return false;
            }
        }

        private static async Task<bool> HealthEndpointRefusesConnectionAsync(HttpClient client, string url, CancellationToken token)
        {
            try
            {
                using (HttpResponseMessage response = await client.GetAsync(url, token).ConfigureAwait(false))
                {
                    return false;
                }
            }
            catch (HttpRequestException ex) when (HasConnectionRefused(ex))
            {
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool HasConnectionRefused(Exception exception)
        {
            for (Exception? current = exception; current != null; current = current.InnerException)
            {
                if (current is SocketException socket && socket.SocketErrorCode == SocketError.ConnectionRefused) return true;
            }

            return false;
        }

        /// <summary>
        /// Send a PUT request with a body and deserialize the response.
        /// </summary>
        protected async Task<T?> PutAsync<T>(string path, object body) where T : class
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().PutAsJsonAsync(GetBaseUrl() + path, body, _JsonOptions).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "PUT " + path).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        /// <summary>
        /// Send a DELETE request.
        /// </summary>
        protected async Task DeleteAsync(string path)
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().DeleteAsync(GetBaseUrl() + path).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "DELETE " + path).ConfigureAwait(false);
        }

        /// <summary>
        /// Send a DELETE request and deserialize the response body, for routes that report what they removed.
        /// </summary>
        /// <typeparam name="T">Response type.</typeparam>
        /// <param name="path">Route path.</param>
        /// <returns>The response, or null when the body was empty.</returns>
        protected async Task<T?> DeleteWithResultAsync<T>(string path) where T : class
        {
            await EnsureServerAsync().ConfigureAwait(false);
            HttpResponseMessage response = await GetHttpClient().DeleteAsync(GetBaseUrl() + path).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
                throw await FailAsync(response, "DELETE " + path).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        /// <summary>
        /// The names behind IDs of employees, people, vessels, fleets and captains. Reads only the kinds that occur; what the
        /// caller may not read keeps its ID.
        /// </summary>
        /// <param name="ids">IDs; null and empty ones are ignored.</param>
        /// <returns>The names.</returns>
        /// <exception cref="ArgumentNullException">When ids is null.</exception>
        protected async Task<EntityNames> ReadNamesAsync(IEnumerable<string?> ids)
        {
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            List<string> wanted = ids.Where(id => !String.IsNullOrEmpty(id)).Select(id => id!).ToList();
            EntityNames names = new EntityNames();
            if (Has(wanted, Constants.EmployeeIdPrefix))
                await KeepAsync(names, async () => await EnumerateAllAsync<Employee>("/api/v1/employees/enumerate").ConfigureAwait(false), (Employee e) => e.Id, e => e.Name).ConfigureAwait(false);
            if (Has(wanted, Constants.UserIdPrefix) || wanted.Contains(Constants.DefaultUserId))
                await KeepAsync(names, async () => (await GetAllAsync<UserMaster>("/api/v1/users").ConfigureAwait(false)).Objects, (UserMaster u) => u.Id, u => u.Email).ConfigureAwait(false);
            if (Has(wanted, Constants.VesselIdPrefix))
                await KeepAsync(names, async () => (await GetAllAsync<Vessel>("/api/v1/vessels").ConfigureAwait(false)).Objects, (Vessel v) => v.Id, v => v.Name).ConfigureAwait(false);
            if (Has(wanted, Constants.FleetIdPrefix))
                await KeepAsync(names, async () => (await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false)).Objects, (Fleet f) => f.Id, f => f.Name).ConfigureAwait(false);
            if (Has(wanted, Constants.RegistryIdPrefix))
                await KeepAsync(names, async () => await EnumerateAllAsync<PackageRegistry>("/api/v1/registries/enumerate").ConfigureAwait(false), (PackageRegistry r) => r.Id, r => r.Name).ConfigureAwait(false);
            if (Has(wanted, Constants.ChatLinkIdPrefix))
                await KeepAsync(names, async () => await EnumerateAllAsync<ChatLink>("/api/v1/chat/links/enumerate").ConfigureAwait(false), (ChatLink l) => l.Id, l => ChatWords.Channel(OrganizationWords.English, l.ChannelId, l.ChannelName)).ConfigureAwait(false);
            if (Has(wanted, Constants.ChatConnectionIdPrefix))
                await KeepAsync(names, async () => await EnumerateAllAsync<ChatConnection>("/api/v1/chat/connections/enumerate").ConfigureAwait(false), (ChatConnection c) => c.Id, c => c.Name).ConfigureAwait(false);
            if (Has(wanted, Constants.CaptainIdPrefix))
                await KeepAsync(names, async () => (await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false)).Objects, (Captain c) => c.Id, c => c.Name).ConfigureAwait(false);
            return names;
        }

        /// <summary>
        /// The id of a person named by id or email.
        /// </summary>
        /// <param name="user">User id, or an email.</param>
        /// <returns>The id.</returns>
        /// <exception cref="ArgumentException">Thrown when nobody, or more than one person, has the email.</exception>
        protected async Task<string> ReadUserIdAsync(string user)
        {
            string wanted = user.Trim();
            if (wanted.StartsWith(Constants.UserIdPrefix, StringComparison.Ordinal) || !wanted.Contains('@')) return wanted;
            UserMaster[] found = (await GetAllAsync<UserMaster>("/api/v1/users").ConfigureAwait(false)).Objects.Where(u => String.Equals(u.Email, wanted, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (found.Length != 1) throw new ArgumentException((found.Length == 0 ? "Nobody has the email " : "More than one person has the email ") + wanted + ". Use the user ID.");
            return found[0].Id;
        }

        /// <summary>
        /// Ask a yes/no question on the terminal, or, when there is none to ask on (standard input redirected, or no
        /// interactive console), print that <c>--yes</c> is needed and decline.
        /// </summary>
        /// <param name="question">Question, as Spectre markup.</param>
        /// <param name="action">What the command would do, for the message, for example "remove runtime login work".</param>
        /// <returns>True to go ahead.</returns>
        protected static bool ConfirmOrExplain(string question, string action)
        {
            if (!AnsiConsole.Profile.Capabilities.Interactive || Console.IsInputRedirected)
            {
                HelmConsole.Error.MarkupLine("[red]Not confirmed: there is no terminal to ask whether to " + Markup.Escape(action) + ". Pass --yes (-y) to go ahead without a prompt.[/]");
                return false;
            }

            return AnsiConsole.Confirm(question);
        }

        /// <summary>
        /// The account each login named in an employee's captain priorities and tier-up ladder runs as (the login name
        /// when no account was observed), by login ID. A login the caller cannot read, or that was deleted, is left out.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>Accounts by login ID; empty when no row names a login.</returns>
        /// <exception cref="ArgumentNullException">When employee is null.</exception>
        protected async Task<Dictionary<string, string>> EmployeeLoginAccountsAsync(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            Dictionary<string, string> accounts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            IEnumerable<EmployeeCaptainPriority> rows = employee.CaptainPriorities.Concat(employee.Ladder);
            foreach (EmployeeCaptainPriority row in rows)
            {
                if (String.IsNullOrEmpty(row.LoginId) || accounts.ContainsKey(row.LoginId)) continue;
                try
                {
                    RuntimeLogin? login = await GetAsync<RuntimeLogin>("/api/v1/runtime-logins/" + Uri.EscapeDataString(row.LoginId)).ConfigureAwait(false);
                    if (login != null) accounts[row.LoginId] = RuntimeLoginRendering.Identity(login);
                }
                catch (Exception failure) when (failure is HttpRequestException || failure is AdmiralTargetException { ErrorCode: AdmiralTargetErrorEnum.Forbidden })
                {
                    // The list still shows the copyable login ID.
                }
            }

            return accounts;
        }

        /// <summary>
        /// Find a runtime login by ID (<c>rlg_</c>) or by name. A name must match exactly one login (without regard to
        /// case), optionally of one runtime; otherwise the error says why and lists the candidates.
        /// </summary>
        /// <param name="idOrName">Login ID or name.</param>
        /// <param name="runtime">Only logins of this runtime, when matching by name.</param>
        /// <returns>The login, or the reason none was found.</returns>
        protected async Task<RuntimeLoginLookup> FindRuntimeLoginAsync(string idOrName, AgentRuntimeEnum? runtime = null)
        {
            RuntimeLoginLookup lookup = new RuntimeLoginLookup();
            string value = (idOrName ?? "").Trim();
            if (value.Length == 0)
            {
                lookup.Error = "A login ID or name is required.";
                return lookup;
            }

            if (value.StartsWith(Constants.RuntimeLoginIdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                lookup.Login = await GetAsync<RuntimeLogin>("/api/v1/runtime-logins/" + Uri.EscapeDataString(value)).ConfigureAwait(false);
                if (lookup.Login == null) lookup.Error = "Runtime login not found: " + value;
                return lookup;
            }

            string path = "/api/v1/runtime-logins?name=" + Uri.EscapeDataString(value)
                + (runtime.HasValue ? "&runtime=" + runtime.Value : "");
            EnumerationResult<RuntimeLogin>? page = await GetAllAsync<RuntimeLogin>(path).ConfigureAwait(false);
            List<RuntimeLogin> rows = page?.Objects ?? new List<RuntimeLogin>();
            List<RuntimeLogin> exact = rows.Where(l => String.Equals(l.Name, value, StringComparison.OrdinalIgnoreCase)).ToList();
            if (exact.Count == 1)
            {
                lookup.Login = exact[0];
                return lookup;
            }

            if (exact.Count == 0)
            {
                lookup.Error = "No runtime login named '" + value + "'" + (runtime.HasValue ? " for " + runtime.Value : "") + ". List them with 'armada runtime-login list'.";
                return lookup;
            }

            lookup.Error = "More than one runtime login is named '" + value + "' (" + String.Join(", ", exact.Select(l => l.Id + " " + l.Runtime + " on " + (l.HarborId ?? "Admiral")))
                + "). Use the login ID.";
            return lookup;
        }

        /// <summary>
        /// Turn the captain target options into a <see cref="CaptainTarget"/>, resolving captain and login names. No
        /// target option means default routing (a null target and no error). <c>--strict</c> defaults on for
        /// <c>--login</c> and <c>--runtime</c> and off for <c>--captain</c>.
        /// </summary>
        /// <param name="settings">Target options.</param>
        /// <returns>The target, or the reason the options were refused.</returns>
        /// <exception cref="ArgumentNullException">When settings is null.</exception>
        protected async Task<CaptainTargetBuildResult> BuildCaptainTargetAsync(CaptainTargetSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            CaptainTargetBuildResult result = new CaptainTargetBuildResult();
            bool hasCaptain = !String.IsNullOrWhiteSpace(settings.Captain);
            bool hasLogin = !String.IsNullOrWhiteSpace(settings.Login);
            bool hasRuntime = !String.IsNullOrWhiteSpace(settings.Runtime);
            int kinds = (hasCaptain ? 1 : 0) + (hasLogin ? 1 : 0) + (hasRuntime ? 1 : 0);
            if (settings.Strict && settings.NoStrict)
            {
                result.Error = "Use --strict or --no-strict, not both.";
                return result;
            }

            if (kinds > 1)
            {
                result.Error = "Name one of --captain, --login or --runtime.";
                return result;
            }

            if (!String.IsNullOrWhiteSpace(settings.Model) && !hasRuntime)
            {
                result.Error = "--model applies with --runtime (a captain or login already fixes its model).";
                return result;
            }

            CaptainSelectionStrategyEnum? strategy = null;
            if (!String.IsNullOrWhiteSpace(settings.Strategy))
            {
                if (!CaptainTargetText.TryParseStrategy(settings.Strategy, out CaptainSelectionStrategyEnum parsed))
                {
                    result.Error = "Unknown --strategy '" + settings.Strategy + "'. Use one of: " + CaptainTargetText.AcceptedStrategies + ".";
                    return result;
                }

                strategy = parsed;
            }

            if (kinds == 0)
            {
                if (strategy.HasValue || settings.Strict || settings.NoStrict)
                    result.Error = "--strategy, --strict and --no-strict need --captain, --login or --runtime.";
                return result;
            }

            CaptainTarget target = new CaptainTarget { Strategy = strategy };
            if (hasCaptain)
            {
                string value = settings.Captain!.Trim();
                EnumerationResult<Captain>? page = await GetAllAsync<Captain>("/api/v1/captains").ConfigureAwait(false);
                List<Captain> captains = page?.Objects ?? new List<Captain>();
                Captain? captain = value.StartsWith(Constants.CaptainIdPrefix, StringComparison.OrdinalIgnoreCase)
                    ? captains.FirstOrDefault(c => c.Id.Equals(value, StringComparison.OrdinalIgnoreCase))
                    : captains.FirstOrDefault(c => c.Name.Equals(value, StringComparison.OrdinalIgnoreCase));
                if (captain == null && value.StartsWith(Constants.CaptainIdPrefix, StringComparison.OrdinalIgnoreCase))
                {
                    // A captain beyond the first page, or one the server checks itself: send the ID as given.
                    target.CaptainId = value;
                }
                else if (captain == null)
                {
                    result.Error = "Captain not found: " + value + ". List them with 'armada captain list'.";
                    return result;
                }
                else
                {
                    target.CaptainId = captain.Id;
                    result.DisplayName = captain.Name;
                }

                target.Kind = CaptainTargetKindEnum.Captain;
                target.Strict = settings.Strict;
            }
            else if (hasLogin)
            {
                RuntimeLoginLookup lookup = await FindRuntimeLoginAsync(settings.Login!).ConfigureAwait(false);
                if (lookup.Login == null)
                {
                    result.Error = lookup.Error;
                    return result;
                }

                target.Kind = CaptainTargetKindEnum.Login;
                target.LoginId = lookup.Login.Id;
                target.Strict = !settings.NoStrict;
                result.DisplayName = lookup.Login.Name + (String.IsNullOrEmpty(lookup.Login.AccountEmail) ? "" : " (" + lookup.Login.AccountEmail + ")");
            }
            else
            {
                if (!AgentRuntimeParser.TryParse(settings.Runtime, out AgentRuntimeEnum runtime))
                {
                    result.Error = AgentRuntimeParser.DescribeInvalid(settings.Runtime);
                    return result;
                }

                target.Kind = CaptainTargetKindEnum.Runtime;
                target.Runtime = runtime;
                target.Model = String.IsNullOrWhiteSpace(settings.Model) ? null : settings.Model.Trim();
                target.Strict = !settings.NoStrict;
            }

            result.Target = target;
            return result;
        }

        #endregion

        #region Private-Methods

        // Every command first checks that the Admiral is on this CLI's contract major; a mismatch ends the command with
        // a message that says which side to update.
        private HttpMessageHandler GetHandler()
        {
            if (_Handler == null)
            {
                AdmiralTarget target = GetTarget();
                _Handler = new ArmadaContractHandler(() => target.BaseUrl, new ElevationHandler(target, ElevationPrompt, new HttpClientHandler()));
            }

            return _Handler;
        }

        // A refused request becomes an HttpRequestException that keeps the status code and carries the server's own
        // explanation (the error envelope's Message, plus Data.Code when present), never a raw JSON body. Scripts read these
        // texts, and HelmErrorHandler picks the exit code by the exception.
        private Exception ApiFailure(ArmadaApiException ex)
        {
            if (ex.IsTimeout)
            {
                return new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout of "
                    + (_ApiTimeoutMs / 1000) + " seconds elapsing.", ex);
            }

            string? body = _ApiAnswer?.Body;
            // No answer (not reachable, or a contract mismatch found before sending), or a success that could not be read.
            if (body == null || (ex.StatusCode >= 200 && ex.StatusCode < 300)) return ex.InnerException ?? ex;

            HttpStatusCode status = (HttpStatusCode)ex.StatusCode;
            string start = body.TrimStart();
            bool json = start.StartsWith("{", StringComparison.Ordinal);
            ApiErrorEnvelope? envelope = null;
            if (json)
            {
                try { envelope = JsonSerializer.Deserialize<ApiErrorEnvelope>(body, _JsonOptions); }
                catch (JsonException) { envelope = null; }
            }

            string? message = envelope?.Message;
            if (String.IsNullOrWhiteSpace(message))
            {
                bool plainText = start.Length > 0 && body.Length <= 300 && !json && !start.StartsWith("<", StringComparison.Ordinal);
                message = plainText ? body.Trim() : (String.IsNullOrWhiteSpace(_ApiAnswer?.ReasonPhrase) ? status.ToString() : _ApiAnswer.ReasonPhrase) + ".";
            }

            string? code = envelope?.Data?.Code;
            return new HttpRequestException(message.TrimEnd() + " (HTTP " + ex.StatusCode + (String.IsNullOrWhiteSpace(code) ? "" : ", " + code) + ")", ex, status);
        }

        // Under --json standard output carries one document and nothing else.
        private void Notice(string markup)
        {
            (_Json ? HelmConsole.Error : AnsiConsole.Console).MarkupLine(markup);
        }

        private async Task<Exception> FailAsync(HttpResponseMessage response, string description)
        {
            AdmiralTarget target = GetTarget();
            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                string? act = await ActRefusalAsync(response).ConfigureAwait(false);
                if (act != null) return new AdmiralTargetException(AdmiralTargetErrorEnum.Forbidden, "HTTP 403 on " + description + ": " + act);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                return CredentialError(target, response.StatusCode, description);
            return await HelmHttpError.FromResponseAsync(response, description).ConfigureAwait(false);
        }

        private async Task<string?> ActRefusalAsync(HttpResponseMessage response)
        {
            await response.Content.LoadIntoBufferAsync().ConfigureAwait(false);
            Armada.Core.Client.ApiErrorEnvelope? body;
            try
            {
                body = JsonSerializer.Deserialize<Armada.Core.Client.ApiErrorEnvelope>(await response.Content.ReadAsStringAsync().ConfigureAwait(false), _JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }

            string? code = body?.Data?.Code;
            if (String.Equals(code, ActRefusal.ElevationRequired, StringComparison.Ordinal))
                return "this needs your password, and armada asks for it on a terminal only: not with --json, and not while its input is a pipe. Run it in a terminal (a secret's value then comes from --from-file or a prompt), or do it signed in to the dashboard.";
            if (String.Equals(code, ActRefusal.PersonOnly, StringComparison.Ordinal))
                return "only a signed-in person can do this, and no token can. Sign in with: armada login";
            return RefusalCause(code, body?.Message);
        }

        /// <summary>
        /// What the Admiral says about a refusal, which knows its cause better than "ask for the needed role" does, or null when it says only that the act is not permitted.
        /// </summary>
        /// <param name="code">Code of the refusal, if it has one.</param>
        /// <param name="message">Message of the refusal.</param>
        /// <returns>The cause, or null.</returns>
        internal static string? RefusalCause(string? code, string? message)
        {
            if (String.IsNullOrEmpty(message)) return null;
            if (!String.IsNullOrEmpty(code)) return message + " (" + code + ")";
            return String.Equals(message, "You do not have permission to perform this action", StringComparison.Ordinal) ? null : message;
        }

        /// <summary>
        /// The typed error for a 401 or 403 from an Admiral, naming the target and where the credential came from.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="status">401 or 403.</param>
        /// <param name="description">Request description.</param>
        /// <returns>Exception.</returns>
        internal static AdmiralTargetException CredentialError(AdmiralTarget target, HttpStatusCode status, string description)
        {
            if (status == HttpStatusCode.Forbidden)
            {
                return new AdmiralTargetException(
                    AdmiralTargetErrorEnum.Forbidden,
                    "HTTP 403 on " + description + ": " + target.DescribeAdmiral() + " accepted the credential (" + target.DescribeCredential()
                    + ") but its user may not do this. Ask an administrator for the needed role, or use a credential of a user who has it.");
            }

            if (!target.HasCredential)
            {
                return new AdmiralTargetException(
                    AdmiralTargetErrorEnum.Unauthorized,
                    "HTTP 401 on " + description + ": " + target.DescribeAdmiral() + " requires a credential and none was sent. Sign in with 'armada login', pass --token <token>, or set "
                    + AdmiralTargetResolver.TokenEnvironmentVariable + ".");
            }

            return new AdmiralTargetException(
                AdmiralTargetErrorEnum.Unauthorized,
                "HTTP 401 on " + description + ": " + target.DescribeAdmiral() + " rejected the credential (" + target.DescribeCredential()
                + "). It may be wrong, revoked or expired. Sign in again with 'armada login', or pass a personal token with --token.");
        }

        private static ArmadaSettings LoadLocalSettings()
        {
            return ArmadaSettings.LoadAsync().GetAwaiter().GetResult();
        }

        private void ShowTargetNotice(AdmiralTarget target)
        {
            if (_TargetNoticeShown) return;
            _TargetNoticeShown = true;
            if (!target.IsLocal && target.Source != AdmiralTargetSourceEnum.Flag)
                Console.Error.WriteLine("armada: target is " + target.Describe());
            if (target.SendsCredentialInsecurely)
                Console.Error.WriteLine("armada: warning: sending a credential over plain HTTP to " + target.BaseUrl + "; put the Admiral behind a TLS-terminating proxy and use https://.");
        }

        /// <summary>
        /// Auto-initialize settings on first use if no settings file exists.
        /// </summary>
        private void AutoInitializeIfNeeded(ArmadaSettings settings)
        {
            if (File.Exists(ArmadaSettings.DefaultSettingsPath)) return;

            // First run: save defaults silently
            settings.InitializeDirectories();
            settings.SaveAsync().GetAwaiter().GetResult();
            Notice($"[dim]Initialized Armada config at {Markup.Escape(ArmadaSettings.DefaultSettingsPath)}[/]");
        }

        /// <summary>
        /// Register a vessel from a git remote URL.
        /// </summary>
        private async Task<string?> RegisterVesselFromUrlAsync(string repoUrl)
        {
            string name = GitInference.InferVesselName(repoUrl);
            string branch = "main";

            // Try to detect default branch from local repo if in one
            string cwd = Directory.GetCurrentDirectory();
            if (GitInference.IsGitRepository(cwd))
            {
                branch = GitInference.GetDefaultBranch(cwd);
            }

            // Get default fleet
            EnumerationResult<Fleet>? fleetResult = await GetAllAsync<Fleet>("/api/v1/fleets").ConfigureAwait(false);
            string? fleetId = fleetResult?.Objects?.FirstOrDefault()?.Id;

            Vessel? vessel = await PostAsync<Vessel>("/api/v1/vessels", new
            {
                Name = name,
                RepoUrl = repoUrl,
                FleetId = fleetId,
                DefaultBranch = branch,
                WorkingDirectory = IsLocalTarget() && GitInference.IsGitRepository(cwd) ? cwd : (string?)null
            }).ConfigureAwait(false);

            if (vessel != null)
            {
                AnsiConsole.MarkupLine($"[dim]Auto-registered vessel '{Markup.Escape(vessel.Name)}' from {Markup.Escape(repoUrl)}[/]");
                return vessel.Id;
            }

            return null;
        }

        private static bool Has(List<string> ids, string prefix)
        {
            return ids.Any(id => id.StartsWith(prefix, StringComparison.Ordinal));
        }

        private static async Task KeepAsync<T>(EntityNames names, Func<Task<List<T>?>> read, Func<T, string> id, Func<T, string> name)
        {
            try
            {
                foreach (T row in await read().ConfigureAwait(false) ?? new List<T>()) names.ById[id(row)] = name(row);
            }
            catch (Exception failure) when (failure is HttpRequestException || failure is AdmiralTargetException { ErrorCode: AdmiralTargetErrorEnum.Forbidden })
            {
                // A caller who may not read them sees the IDs.
            }
        }

        #endregion
    }
}
