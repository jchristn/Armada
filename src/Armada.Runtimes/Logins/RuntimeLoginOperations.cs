namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The Admiral's <see cref="IRuntimeLoginOperations"/>: runs each operation on the login's host (the local
    /// <see cref="IHarborRuntimeLoginHandler"/> for the Admiral host, the <c>runtimeLogin*</c> Harbor messages for a Harbor)
    /// and records the result. Verify records the observation (adding a warning when an email-shaped name differs from the
    /// probed account, ML-3.13, and flagging logins on the same host signed in to the same account, ML-3.6), then
    /// quarantines or releases the bound captains through <see cref="RuntimeLoginCaptainGate"/>. A Harbor that is not
    /// connected makes Verify record Unreachable and the other operations throw <see cref="RuntimeLoginHostUnreachableException"/>.
    /// Thread safe when its collaborators are.
    /// </summary>
    public class RuntimeLoginOperations : IRuntimeLoginOperations
    {
        #region Public-Members

        /// <summary>
        /// Milliseconds to wait for a Harbor's reply to a probe, sign-in or import. Default 60000, minimum 1000.
        /// </summary>
        public int HarborTimeoutMs
        {
            get => _HarborTimeoutMs;
            set => _HarborTimeoutMs = value < 1000 ? 1000 : value;
        }

        /// <summary>
        /// Milliseconds to wait for a Harbor's discovery reply (it probes every candidate). Default 300000, minimum 1000.
        /// </summary>
        public int DiscoveryTimeoutMs
        {
            get => _DiscoveryTimeoutMs;
            set => _DiscoveryTimeoutMs = value < 1000 ? 1000 : value;
        }

        /// <summary>
        /// Whether a login's last launch failed to authenticate (API-key logins then verify as signed out). Default: a bound
        /// captain is quarantined for a provider auth failure.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<RuntimeLogin, CancellationToken, Task<bool>> LastLaunchAuthFailed
        {
            get => _LastLaunchAuthFailed;
            set => _LastLaunchAuthFailed = value ?? throw new ArgumentNullException(nameof(LastLaunchAuthFailed));
        }

        /// <summary>
        /// Called after Verify changed bound captains, for example to raise a dispatch wake or an event. Exceptions are
        /// logged and swallowed. Null (the default) does nothing.
        /// </summary>
        public Func<RuntimeLogin, RuntimeLoginGateResult, Task>? OnCaptainsChanged { get; set; } = null;

        /// <summary>
        /// Whether the Admiral host itself may and can open a sign-in terminal now: the host wires this to
        /// <see cref="RuntimeLoginSettings.AdmiralOpensSignInTerminal"/> (read live) and a desktop session check, and gives
        /// the local handler a terminal launcher. Default: never, so an Admiral that wires nothing reports
        /// <c>CanOpenTerminal</c> false for its own logins and refuses to open one.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public Func<bool> LocalOpensTerminals
        {
            get => _LocalOpensTerminals;
            set => _LocalOpensTerminals = value ?? throw new ArgumentNullException(nameof(LocalOpensTerminals));
        }

        /// <summary>
        /// The hosted-mode policy, or null. On a hosted Admiral (1.8.0) every operation on a login of the Admiral's own
        /// host (HarborId null) is refused with <see cref="HostedModeRefusedException"/>.
        /// </summary>
        public HostedModePolicy? Policy { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly Regex _ParameterSuffix = new Regex(@"\s*\(Parameter '[^']*'\)$", RegexOptions.CultureInvariant);
        private static readonly Regex _DuplicateWarning = new Regex("Same account as .*? on this host: quotas are shared\\.", RegexOptions.CultureInvariant);
        private readonly string _Header = "[RuntimeLoginOperations] ";
        private readonly RuntimeLoginService _Logins;
        private readonly DatabaseDriver _Database;
        private readonly RuntimeLoginSettings _Settings;
        private readonly IHarborRuntimeLoginHandler _Local;
        private readonly HarborConnectionManager? _Harbors;
        private readonly LoggingModule _Logging;
        private int _HarborTimeoutMs = 60000;
        private int _DiscoveryTimeoutMs = 300000;
        private Func<RuntimeLogin, CancellationToken, Task<bool>> _LastLaunchAuthFailed;
        private Func<bool> _LocalOpensTerminals = () => false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logins">The login service (persistence and login.changed events).</param>
        /// <param name="database">Database (captains, missions, Harbors).</param>
        /// <param name="settings">Runtime login settings (managed root, probe timeout); read on every call.</param>
        /// <param name="local">Operations on the Admiral host, normally a <see cref="RuntimeLoginHostOperations"/>.</param>
        /// <param name="harbors">Harbor links, or null when this Admiral has none (Harbor logins are then unreachable).</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public RuntimeLoginOperations(
            RuntimeLoginService logins,
            DatabaseDriver database,
            RuntimeLoginSettings settings,
            IHarborRuntimeLoginHandler local,
            HarborConnectionManager? harbors,
            LoggingModule logging)
        {
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Local = local ?? throw new ArgumentNullException(nameof(local));
            _Harbors = harbors;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _LastLaunchAuthFailed = DefaultLastLaunchAuthFailedAsync;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLogin> VerifyAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(tenantId, loginId, token).ConfigureAwait(false);
            HarborRuntimeLoginProbeRequest request = new HarborRuntimeLoginProbeRequest
            {
                RequestId = NewRequestId(),
                LoginId = login.Id,
                LoginName = login.Name,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, _Settings.IdentityDisplay),
                Runtime = login.Runtime,
                Mode = login.Mode,
                ConfigDirectory = login.ConfigDirectory,
                LastLaunchAuthFailed = login.Mode == RuntimeLoginModeEnum.ApiKey && await _LastLaunchAuthFailed(login, token).ConfigureAwait(false),
                TimeoutSeconds = _Settings.ProbeTimeoutSeconds
            };

            RuntimeLoginObservation observation;
            try
            {
                HarborRuntimeLoginReply reply = await SendAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false);
                observation = await ObserveAsync(login, reply, token).ConfigureAwait(false);
            }
            catch (RuntimeLoginHostUnreachableException ex)
            {
                observation = new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.Unreachable, StatusDetail = ex.Message };
            }
            catch (NotSupportedException ex)
            {
                observation = new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.Error, StatusDetail = ex.Message };
            }

            RuntimeLogin updated = await _Logins.RecordObservationAsync(login.TenantId, login.Id, observation, token).ConfigureAwait(false);
            await GateAsync(updated, token).ConfigureAwait(false);
            return updated;
        }

        /// <inheritdoc />
        public async Task<RuntimeLoginSignIn> GetSignInAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(tenantId, loginId, token).ConfigureAwait(false);
            HarborRuntimeLoginSignInRequest request = new HarborRuntimeLoginSignInRequest
            {
                RequestId = NewRequestId(),
                LoginId = login.Id,
                LoginName = login.Name,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, _Settings.IdentityDisplay),
                Runtime = login.Runtime,
                Name = login.Name,
                Mode = login.Mode,
                ConfigDirectory = login.ConfigDirectory,
                ManagedRoot = RequestedManagedRoot()
            };

            HarborRuntimeLoginSignInResult reply = (HarborRuntimeLoginSignInResult)Require(await SendAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false), login.Id, "sign-in");
            if (login.Mode != RuntimeLoginModeEnum.HostDefault && login.ConfigDirectory == null && !String.IsNullOrWhiteSpace(reply.ConfigDirectory))
            {
                login.ConfigDirectory = reply.ConfigDirectory;
                login = await _Logins.UpdateAsync(login.TenantId, login, token).ConfigureAwait(false);
                _Logging.Info(_Header + "assigned the directory of runtime login " + login.Id + " on " + HostLabel(login.HarborId));
            }

            RuntimeLoginSignIn signIn = new RuntimeLoginSignIn
            {
                LoginId = login.Id,
                HostPlatform = reply.HostPlatform,
                ConfigDirectory = reply.ConfigDirectory,
                CanOpenTerminal = CanOpenTerminal(login)
            };
            signIn.Commands.AddRange(reply.Commands);
            signIn.Notes.AddRange(reply.Notes);
            // A Harbor that predates note keys sends English text only; recognize what can be keyed.
            signIn.NoteDetails.AddRange(reply.NoteDetails != null && reply.NoteDetails.Count > 0
                ? reply.NoteDetails
                : reply.Notes.Select(n => RuntimeLoginSignInNotes.FromText(n)));
            return signIn;
        }

        /// <summary>
        /// Ask the login's host which directory the login uses (<see cref="RuntimeLoginService.DirectoryResolver"/>): its
        /// directory resolved on the host, or the managed directory the host assigns when it has none. Nothing is created
        /// and nothing is stored (UX2-T20). The host applies the ML-13.7 rules: a relative path, a path through a link,
        /// or a missing directory outside the host's home and managed root is refused.
        /// </summary>
        /// <param name="login">The login, not yet stored or with its new values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The absolute directory on the host, or null for a host default login.</returns>
        /// <exception cref="ArgumentNullException">login is null.</exception>
        /// <exception cref="ArgumentException">The host refused the directory; the parameter is ConfigDirectory.</exception>
        /// <exception cref="RuntimeLoginHostUnreachableException">The login's Harbor is not connected or did not answer.</exception>
        /// <exception cref="NotSupportedException">The login's Harbor does not support runtime logins.</exception>
        public async Task<string?> ResolveDirectoryAsync(RuntimeLogin login, CancellationToken token = default)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (login.Mode == RuntimeLoginModeEnum.HostDefault) return null;
            HarborRuntimeLoginSignInRequest request = new HarborRuntimeLoginSignInRequest
            {
                RequestId = NewRequestId(),
                LoginId = login.Id,
                LoginName = login.Name,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, _Settings.IdentityDisplay),
                Runtime = login.Runtime,
                Name = login.Name,
                Mode = login.Mode,
                ConfigDirectory = String.IsNullOrWhiteSpace(login.ConfigDirectory) ? null : login.ConfigDirectory,
                ManagedRoot = RequestedManagedRoot()
            };

            HarborRuntimeLoginReply reply = await SendAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false);
            if (!reply.Success && reply.ErrorKind == RuntimeLoginHostErrorEnum.InvalidRequest)
                throw new ArgumentException(_ParameterSuffix.Replace(reply.Error ?? "The login's host refused the directory.", ""), "ConfigDirectory");
            HarborRuntimeLoginSignInResult result = (HarborRuntimeLoginSignInResult)Require(reply, login.Id, "directory check");
            return String.IsNullOrWhiteSpace(result.ConfigDirectory) ? null : result.ConfigDirectory;
        }

        /// <inheritdoc />
        /// <exception cref="KeyNotFoundException">The Harbor does not exist in the tenant.</exception>
        /// <exception cref="RuntimeLoginHostUnreachableException">The Harbor is not connected or did not answer.</exception>
        /// <exception cref="NotSupportedException">The Harbor does not support runtime logins.</exception>
        public async Task<List<RuntimeLoginCandidate>> DiscoverAsync(string? tenantId, string? harborId, CancellationToken token = default)
        {
            string? host = String.IsNullOrWhiteSpace(harborId) ? null : harborId!.Trim();
            if (host != null) await RequireHarborAsync(tenantId, host, token).ConfigureAwait(false);

            HarborRuntimeLoginDiscoverRequest request = new HarborRuntimeLoginDiscoverRequest
            {
                RequestId = NewRequestId(),
                ManagedRoot = RequestedManagedRoot(),
                TimeoutSeconds = _Settings.ProbeTimeoutSeconds
            };

            HarborRuntimeLoginDiscoverResult reply = (HarborRuntimeLoginDiscoverResult)Require(await SendAsync(host, request, _DiscoveryTimeoutMs, token).ConfigureAwait(false), "", "discover");
            // ML-13.7: tenants share the Admiral host, so a directory another tenant tracks there is not offered for adoption.
            // The host default login stays offered to every tenant, as before 1.6.0.
            List<RuntimeLogin> tracked = (await LoginsOnHostAsync(host == null ? null : tenantId, host, null, null, token).ConfigureAwait(false))
                .Where(l => tenantId == null || String.Equals(l.TenantId, tenantId, StringComparison.Ordinal) || l.Mode != RuntimeLoginModeEnum.HostDefault)
                .ToList();
            StringComparison comparison = reply.HostPlatform == HostPlatformEnum.Linux ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

            List<RuntimeLoginCandidate> candidates = new List<RuntimeLoginCandidate>();
            foreach (RuntimeLoginCandidate candidate in reply.Candidates)
            {
                if (candidate == null) continue;
                bool known = tracked.Any(l => l.Runtime == candidate.Runtime && SameLocation(l, candidate, comparison));
                if (known) continue;
                candidate.HarborId = host;
                candidates.Add(candidate);
            }

            return candidates;
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">request is null.</exception>
        /// <exception cref="DuplicateEntityException">A login with that name already exists for the host and runtime.</exception>
        public async Task<RuntimeLogin> AdoptAsync(string? tenantId, RuntimeLoginAdoptRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Give the adopted login a name.", nameof(request));
            if (request.Mode == RuntimeLoginModeEnum.HostDefault && !String.IsNullOrWhiteSpace(request.ConfigDirectory))
                throw new ArgumentException("A host default candidate has no directory.", nameof(request));
            if (request.Mode != RuntimeLoginModeEnum.HostDefault && String.IsNullOrWhiteSpace(request.ConfigDirectory))
                throw new ArgumentException("A " + request.Mode + " candidate needs its directory.", nameof(request));

            string? host = String.IsNullOrWhiteSpace(request.HarborId) ? null : request.HarborId!.Trim();
            string? loginTenant = tenantId;
            if (host != null)
            {
                Harbor? harbor = await _Database.Harbors.ReadAsync(host, token).ConfigureAwait(false);
                if (harbor == null || (tenantId != null && !String.Equals(harbor.TenantId, tenantId, StringComparison.Ordinal)))
                    throw new ArgumentException("Harbor " + host + " was not found.", nameof(request));
                loginTenant = harbor.TenantId;
            }

            RuntimeLogin login = new RuntimeLogin
            {
                TenantId = loginTenant,
                Name = request.Name,
                Runtime = request.Runtime,
                HarborId = host,
                Mode = request.Mode,
                ConfigDirectory = request.Mode == RuntimeLoginModeEnum.HostDefault ? null : request.ConfigDirectory
            };

            RuntimeLogin created = await _Logins.CreateAsync(login, token).ConfigureAwait(false);
            _Logging.Info(_Header + "adopted " + created.Runtime + " login " + created.Id + " on " + HostLabel(host));
            return await VerifyAsync(tenantId, created.Id, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentNullException">request is null.</exception>
        /// <exception cref="ArgumentException">The source, path or credential is invalid on the host.</exception>
        /// <exception cref="NotSupportedException">The harness cannot be imported, or its current sign-in is kept only in an OS
        /// store (sign in instead).</exception>
        /// <exception cref="FileNotFoundException">The source does not exist on the host.</exception>
        /// <exception cref="RuntimeLoginHostUnreachableException">The Harbor is not connected or did not answer.</exception>
        public async Task<RuntimeLogin> ImportAsync(string? tenantId, string loginId, RuntimeLoginImportRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            RuntimeLogin login = await RequireAsync(tenantId, loginId, token).ConfigureAwait(false);
            await EnsureIdleAsync(login, "import a credential", token).ConfigureAwait(false);

            HarborRuntimeLoginImportRequest message = new HarborRuntimeLoginImportRequest
            {
                RequestId = NewRequestId(),
                LoginId = login.Id,
                LoginName = login.Name,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, _Settings.IdentityDisplay),
                Runtime = login.Runtime,
                Mode = login.Mode,
                ConfigDirectory = login.ConfigDirectory,
                Source = request.Source,
                Path = request.Path
            };

            HarborRuntimeLoginImportResult reply = (HarborRuntimeLoginImportResult)Require(await SendAsync(login.HarborId, message, _HarborTimeoutMs, token).ConfigureAwait(false), login.Id, "import a credential");
            _Logging.Info(_Header + "imported " + String.Join(", ", reply.ImportedFiles) + " into runtime login " + login.Id + " from " + request.Source
                + (reply.WroteKeychainItem ? " (Keychain item written)" : "") + (reply.Warning != null ? ": " + reply.Warning : ""));
            return await VerifyAsync(tenantId, login.Id, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<RuntimeLoginTerminalResult> OpenTerminalAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            RuntimeLogin login = await RequireAsync(tenantId, loginId, token).ConfigureAwait(false);
            if (login.Mode == RuntimeLoginModeEnum.ApiKey)
                throw new ArgumentException("Runtime login '" + login.Name + "' uses an API key and needs no sign-in. Set or rotate its key instead.");
            if (login.HarborId == null)
            {
                Policy?.EnsureAdmiralHostAllowed("A runtime login sign-in terminal", "Choose the Harbor the login belongs to (HarborId).");
                if (!_LocalOpensTerminals())
                    throw new NotSupportedException("The Admiral does not open sign-in terminals for its own logins: RuntimeLogins.AdmiralOpensSignInTerminal is false, or the Admiral has no desktop session. Run the sign-in command in a terminal on the Admiral host instead.");
            }
            else if (_Harbors == null || !_Harbors.IsConnected(login.HarborId))
            {
                throw new RuntimeLoginHostUnreachableException(login.HarborId, "Harbor " + login.HarborId + " is not connected, so it cannot open a sign-in terminal now.");
            }
            else if (!_Harbors.Supports(login.HarborId, HarborCapabilityFlags.RuntimeLoginTerminal))
            {
                throw new NotSupportedException("Harbor " + _Harbors.Describe(login.HarborId) + " cannot open sign-in terminals (capability '" + HarborCapabilityFlags.RuntimeLoginTerminal
                    + "'): it has no desktop session or predates 1.6.0. Run the sign-in command in a terminal on that computer instead.");
            }

            HarborRuntimeLoginOpenTerminalRequest request = new HarborRuntimeLoginOpenTerminalRequest
            {
                RequestId = NewRequestId(),
                LoginId = login.Id,
                LoginName = login.Name,
                AccountEmail = RuntimeLoginIdentity.Display(login.AccountEmail, _Settings.IdentityDisplay),
                Runtime = login.Runtime,
                Name = login.Name,
                Mode = login.Mode,
                ConfigDirectory = login.ConfigDirectory
            };

            HarborRuntimeLoginOpenTerminalResult reply = (HarborRuntimeLoginOpenTerminalResult)Require(await SendAsync(login.HarborId, request, _HarborTimeoutMs, token).ConfigureAwait(false), login.Id, "open a sign-in terminal");
            _Logging.Info(_Header + (reply.Opened ? "opened" : "could not open") + " a sign-in terminal for runtime login " + login.Id + " on " + HostLabel(login.HarborId)
                + (reply.Opened || reply.Message == null ? "" : ": " + reply.Message));
            return new RuntimeLoginTerminalResult
            {
                LoginId = login.Id,
                HarborId = login.HarborId,
                HostPlatform = reply.HostPlatform,
                Opened = reply.Opened,
                Message = reply.Opened ? null : (reply.Message ?? "The login's host did not open a terminal."),
                Command = reply.Command,
                WorkingDirectory = reply.WorkingDirectory
            };
        }

        #endregion

        #region Private-Methods

        // UX2-T20: the default root is not sent, so each host uses the root under its own data directory (the Admiral's
        // RuntimeLoginHost.Configure, a Harbor's own settings); an operator's explicit root is sent as configured.
        private string? RequestedManagedRoot()
        {
            return RuntimeLoginSettings.IsDefaultManagedRoot(_Settings.ManagedRoot) ? null : _Settings.ManagedRoot;
        }

        private bool CanOpenTerminal(RuntimeLogin login)
        {
            if (login.Mode == RuntimeLoginModeEnum.ApiKey) return false;
            if (login.HarborId == null) return (Policy == null || Policy.AdmiralHostAllowed) && _LocalOpensTerminals();
            return _Harbors != null && _Harbors.IsConnected(login.HarborId) && _Harbors.Supports(login.HarborId, HarborCapabilityFlags.RuntimeLoginTerminal);
        }

        private async Task<RuntimeLogin> RequireAsync(string? tenantId, string loginId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(loginId)) throw new ArgumentNullException(nameof(loginId));
            RuntimeLogin? login = await _Logins.ReadAsync(tenantId, loginId, token).ConfigureAwait(false);
            if (login == null) throw new KeyNotFoundException("Runtime login not found: " + loginId);
            return login;
        }

        private async Task RequireHarborAsync(string? tenantId, string harborId, CancellationToken token)
        {
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            if (harbor == null || (tenantId != null && !String.Equals(harbor.TenantId, tenantId, StringComparison.Ordinal)))
                throw new KeyNotFoundException("Harbor not found: " + harborId);
        }

        private async Task<HarborRuntimeLoginReply> SendAsync(string? harborId, HarborRuntimeLoginRequest request, int timeoutMs, CancellationToken token)
        {
            if (harborId == null)
            {
                // A hosted Admiral (1.8.0) never probes, writes or deletes login files on its own host.
                Policy?.EnsureAdmiralHostAllowed("Runtime login checks and changes", "Choose the Harbor the login belongs to (HarborId).");
                return await _Local.HandleAsync(request, token).ConfigureAwait(false);
            }
            if (_Harbors == null || !_Harbors.IsConnected(harborId))
                throw new RuntimeLoginHostUnreachableException(harborId, "Harbor " + harborId + " is not connected, so its runtime logins cannot be checked or changed now.");
            if (!_Harbors.Supports(harborId, HarborCapabilityFlags.RuntimeLogins))
                throw new NotSupportedException("Harbor " + _Harbors.Describe(harborId) + " does not support runtime logins (capability '" + HarborCapabilityFlags.RuntimeLogins + "'). Update the Harbor.");

            HarborRuntimeLoginReply? reply;
            try
            {
                reply = await _Harbors.SendRuntimeLoginAsync(harborId, request, timeoutMs, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                throw new RuntimeLoginHostUnreachableException(harborId, "Harbor " + harborId + " could not run the runtime login operation: " + ex.Message, ex);
            }

            if (reply == null)
                throw new RuntimeLoginHostUnreachableException(harborId, "Harbor " + harborId + " did not answer the runtime login request within " + (timeoutMs / 1000) + " seconds.");
            return reply;
        }

        private static HarborRuntimeLoginReply Require(HarborRuntimeLoginReply reply, string loginId, string operation)
        {
            if (reply.Success) return reply;
            string error = reply.Error ?? "The login's host could not carry out the operation.";
            switch (reply.ErrorKind)
            {
                case RuntimeLoginHostErrorEnum.Busy:
                    throw new RuntimeLoginBusyException(loginId, operation, null);
                case RuntimeLoginHostErrorEnum.InvalidRequest:
                    throw new ArgumentException(error);
                case RuntimeLoginHostErrorEnum.NotFound:
                    throw new FileNotFoundException(error);
                case RuntimeLoginHostErrorEnum.Unsupported:
                    throw new NotSupportedException(error);
                case RuntimeLoginHostErrorEnum.None:
                case RuntimeLoginHostErrorEnum.Failed:
                default:
                    throw new InvalidOperationException(error);
            }
        }

        private async Task<RuntimeLoginObservation> ObserveAsync(RuntimeLogin login, HarborRuntimeLoginReply reply, CancellationToken token)
        {
            HarborRuntimeLoginProbeResult? probe = reply as HarborRuntimeLoginProbeResult;
            if (!reply.Success || probe == null)
                return new RuntimeLoginObservation { Status = RuntimeLoginStatusEnum.Error, StatusDetail = reply.Error ?? "The login's host could not verify it.", HostPlatform = reply.HostPlatform };

            RuntimeLoginObservation observation = new RuntimeLoginObservation
            {
                Status = probe.Status,
                AccountEmail = probe.AccountEmail,
                AccountOrganization = probe.AccountOrganization,
                AccountPlan = probe.AccountPlan,
                LoginExpiresUtc = probe.LoginExpiresUtc,
                HostPlatform = probe.HostPlatform
            };

            string? mismatch = probe.Status == RuntimeLoginStatusEnum.SignedIn ? RuntimeLoginIdentity.MismatchWarning(login.Name, probe.AccountEmail) : null;
            string? duplicate = null;
            if (probe.Status == RuntimeLoginStatusEnum.SignedIn && !String.IsNullOrWhiteSpace(probe.AccountEmail))
                duplicate = await FlagDuplicatesAsync(login, probe.AccountEmail!, token).ConfigureAwait(false);
            observation.StatusDetail = RuntimeLoginIdentity.Join(probe.StatusDetail, mismatch, duplicate);
            return observation;
        }

        private async Task<string?> FlagDuplicatesAsync(RuntimeLogin login, string email, CancellationToken token)
        {
            List<RuntimeLogin> same = await LoginsOnHostAsync(login.TenantId, login.HarborId, login.Runtime, email, token).ConfigureAwait(false);
            List<RuntimeLogin> others = same.Where(l => !String.Equals(l.Id, login.Id, StringComparison.Ordinal) && RuntimeLoginIdentity.SameAccount(l.AccountEmail, email)).ToList();
            if (others.Count == 0) return null;

            foreach (RuntimeLogin other in others)
            {
                List<string> names = same.Where(l => !String.Equals(l.Id, other.Id, StringComparison.Ordinal)).Select(l => l.Name).ToList();
                if (!names.Contains(login.Name)) names.Add(login.Name);
                string? detail = RuntimeLoginIdentity.Join(StripDuplicateWarning(other.StatusDetail), RuntimeLoginIdentity.DuplicateWarning(names));
                if (String.Equals(detail, other.StatusDetail, StringComparison.Ordinal)) continue;
                RuntimeLoginObservation flag = new RuntimeLoginObservation
                {
                    Status = other.Status,
                    StatusDetail = detail,
                    ObservedUtc = other.LastVerifiedUtc ?? other.LastUpdateUtc
                };
                await _Logins.RecordObservationAsync(other.TenantId, other.Id, flag, token).ConfigureAwait(false);
            }

            _Logging.Warn(_Header + "runtime login " + login.Id + " shares its account with " + String.Join(", ", others.Select(o => o.Id)) + " on " + HostLabel(login.HarborId));
            return RuntimeLoginIdentity.DuplicateWarning(others.Select(o => o.Name));
        }

        private async Task<List<RuntimeLogin>> LoginsOnHostAsync(string? tenantId, string? harborId, AgentRuntimeEnum? runtime, string? email, CancellationToken token)
        {
            RuntimeLoginFilter filter = new RuntimeLoginFilter
            {
                HarborId = harborId,
                AdmiralHostOnly = harborId == null,
                Runtime = runtime,
                AccountEmail = email
            };

            List<RuntimeLogin> all = new List<RuntimeLogin>();
            for (int page = 1; page <= 100; page++)
            {
                EnumerationQuery query = new EnumerationQuery { PageNumber = page, PageSize = 1000 };
                EnumerationResult<RuntimeLogin> result = await _Logins.EnumerateAsync(tenantId, query, filter, token).ConfigureAwait(false);
                all.AddRange(result.Objects);
                if (result.Objects.Count == 0 || all.Count >= result.TotalRecords) break;
            }

            return all;
        }

        private async Task EnsureIdleAsync(RuntimeLogin login, string operation, CancellationToken token)
        {
            List<Captain> captains = await _Database.Captains.EnumerateByLoginAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
            List<Mission> missions = new List<Mission>();
            foreach (Captain captain in captains)
            {
                foreach (string missionId in captain.ActiveMissionIds)
                {
                    Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                    if (mission != null) missions.Add(mission);
                }
            }

            RuntimeLoginUseGuard.EnsureIdle(login.Id, operation, captains, missions);
        }

        private async Task GateAsync(RuntimeLogin login, CancellationToken token)
        {
            RuntimeLoginGateResult result = await RuntimeLoginCaptainGate.ApplyAsync(_Database, login, token).ConfigureAwait(false);
            if (result.QuarantinedCaptainIds.Count > 0)
                _Logging.Warn(_Header + "runtime login " + login.Id + " is " + login.Status + ": quarantined captain(s) " + String.Join(", ", result.QuarantinedCaptainIds));
            if (result.ReleasedCaptainIds.Count > 0)
                _Logging.Info(_Header + "runtime login " + login.Id + " verified: released captain(s) " + String.Join(", ", result.ReleasedCaptainIds));
            if (!result.Changed || OnCaptainsChanged == null) return;
            try
            {
                await OnCaptainsChanged(login, result).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "captain change handler failed for " + login.Id + ": " + ex.Message);
            }
        }

        private async Task<bool> DefaultLastLaunchAuthFailedAsync(RuntimeLogin login, CancellationToken token)
        {
            List<Captain> captains = await _Database.Captains.EnumerateByLoginAsync(login.TenantId, login.Id, token).ConfigureAwait(false);
            return captains.Any(c => c.State == CaptainStateEnum.Quarantined && c.QuarantineReason != null
                && c.QuarantineReason.StartsWith("provider auth failure", StringComparison.Ordinal));
        }

        private static bool SameLocation(RuntimeLogin login, RuntimeLoginCandidate candidate, StringComparison comparison)
        {
            if (candidate.Mode == RuntimeLoginModeEnum.HostDefault || candidate.ConfigDirectory == null)
                return login.Mode == RuntimeLoginModeEnum.HostDefault;
            if (login.ConfigDirectory == null) return false;
            return String.Equals(TrimSeparators(login.ConfigDirectory), TrimSeparators(candidate.ConfigDirectory), comparison);
        }

        private static string TrimSeparators(string path)
        {
            string trimmed = path.Trim();
            while (trimmed.Length > 1 && (trimmed.EndsWith("/", StringComparison.Ordinal) || trimmed.EndsWith("\\", StringComparison.Ordinal)))
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            return trimmed;
        }

        private static string? StripDuplicateWarning(string? detail)
        {
            if (String.IsNullOrWhiteSpace(detail)) return detail;
            string stripped = _DuplicateWarning.Replace(detail!, "").Trim();
            while (stripped.Contains("  ", StringComparison.Ordinal)) stripped = stripped.Replace("  ", " ");
            return stripped.Length == 0 ? null : stripped;
        }

        private static string NewRequestId()
        {
            return "rlq_" + Guid.NewGuid().ToString("N");
        }

        private static string HostLabel(string? harborId)
        {
            return harborId == null ? "the Admiral host" : "Harbor " + harborId;
        }

        #endregion
    }
}
