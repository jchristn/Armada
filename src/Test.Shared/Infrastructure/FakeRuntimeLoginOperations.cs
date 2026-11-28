namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// In-memory <see cref="IRuntimeLoginOperations"/> for API tests: verify records a signed-in observation with a fixed
    /// example.com account, sign-in returns fixed commands, discover returns one candidate, adopt creates the login through
    /// the real service, and import verifies. Never touches a real CLI or credential. Thread safe.
    /// </summary>
    public sealed class FakeRuntimeLoginOperations : IRuntimeLoginOperations
    {
        #region Public-Members

        /// <summary>
        /// Account email every verification observes. Default <c>personal@example.com</c>.
        /// </summary>
        public string AccountEmail { get; set; } = "personal@example.com";

        /// <summary>
        /// Verifications performed.
        /// </summary>
        public int Verifications => _Verifications;

        #endregion

        #region Private-Members

        private readonly RuntimeLoginService _Logins;
        private int _Verifications = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate over the real login service.
        /// </summary>
        /// <param name="logins">Login service.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logins"/> is null.</exception>
        public FakeRuntimeLoginOperations(RuntimeLoginService logins)
        {
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLogin> VerifyAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            Interlocked.Increment(ref _Verifications);
            return await _Logins.RecordObservationAsync(tenantId, loginId, new RuntimeLoginObservation
            {
                Status = RuntimeLoginStatusEnum.SignedIn,
                AccountEmail = AccountEmail,
                AccountPlan = "max",
                HostPlatform = HostPlatformEnum.Linux,
                LoginExpiresUtc = DateTime.UtcNow.AddDays(30)
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<RuntimeLoginSignIn> GetSignInAsync(string? tenantId, string loginId, CancellationToken token = default)
        {
            RuntimeLogin login = await _Logins.ReadAsync(tenantId, loginId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Runtime login " + loginId + " was not found.");
            return new RuntimeLoginSignIn
            {
                LoginId = login.Id,
                HostPlatform = HostPlatformEnum.Linux,
                ConfigDirectory = login.ConfigDirectory,
                Commands = new List<RuntimeLoginShellCommand>
                {
                    new RuntimeLoginShellCommand { Shell = HostShellEnum.Posix, Command = "CLAUDE_CONFIG_DIR=" + (login.ConfigDirectory ?? TestLoginPaths.HostForm("personal")) + " claude /login" }
                },
                Notes = new List<string> { "Confirm the account in the browser." }
            };
        }

        /// <inheritdoc />
        public Task<List<RuntimeLoginCandidate>> DiscoverAsync(string? tenantId, string? harborId, CancellationToken token = default)
        {
            return Task.FromResult(new List<RuntimeLoginCandidate>
            {
                new RuntimeLoginCandidate
                {
                    Runtime = AgentRuntimeEnum.Codex,
                    HarborId = harborId,
                    Mode = RuntimeLoginModeEnum.ConfigDirectory,
                    ConfigDirectory = TestLoginPaths.HostForm("codex-a"),
                    Status = RuntimeLoginStatusEnum.SignedIn,
                    AccountEmail = "codex-a@example.com"
                }
            });
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> AdoptAsync(string? tenantId, RuntimeLoginAdoptRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            RuntimeLogin login = new RuntimeLogin
            {
                TenantId = tenantId,
                Name = request.Name,
                Runtime = request.Runtime,
                HarborId = request.HarborId,
                Mode = request.Mode,
                ConfigDirectory = request.ConfigDirectory
            };
            RuntimeLogin created = await _Logins.CreateAsync(login, token).ConfigureAwait(false);
            return await VerifyAsync(tenantId, created.Id, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<RuntimeLogin> ImportAsync(string? tenantId, string loginId, RuntimeLoginImportRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await VerifyAsync(tenantId, loginId, token).ConfigureAwait(false);
        }

        #endregion
    }
}
