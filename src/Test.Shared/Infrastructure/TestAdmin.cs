namespace Test.Shared.Infrastructure
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server;
    using SyslogLogging;

    /// <summary>
    /// The default administrator of a test Admiral: the one place where suites get credentials from.
    /// </summary>
    public sealed class TestAdmin
    {
        #region Public-Members

        /// <summary>
        /// Password of the default administrator in every seeded test database. It opens nothing else.
        /// </summary>
        public const string Password = "test-admin-password";

        /// <summary>
        /// Personal token of the default administrator. It can do everything a token can, over REST, MCP and the socket.
        /// </summary>
        public string Token { get; private set; } = "";

        /// <summary>
        /// Session token of a dashboard sign-in, sent as X-Token.
        /// </summary>
        public string Session { get; private set; } = "";

        /// <summary>
        /// Elevation of <see cref="Session"/>.
        /// </summary>
        public string Elevation { get; private set; } = "";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Give the default administrator of a started Admiral a token and an elevated session.
        /// </summary>
        /// <param name="server">Started server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credentials.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public static Task<TestAdmin> SignInAsync(ArmadaServer server, CancellationToken token = default)
        {
            return SignInAsync(server, Constants.DefaultTenantId, Constants.DefaultUserId, token);
        }

        /// <summary>
        /// Give any user of a started Admiral a token and an elevated session.
        /// </summary>
        /// <param name="server">Started server.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">User.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credentials.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="server"/> is null.</exception>
        public static async Task<TestAdmin> SignInAsync(ArmadaServer server, string tenantId, string userId, CancellationToken token = default)
        {
            if (server == null) throw new ArgumentNullException(nameof(server));
            CredentialService credentials = server.Components.Credentials;
            Credential personal = await credentials.CreateAsync(tenantId, userId, CredentialKindEnum.Personal, "test-admin", null, null, token).ConfigureAwait(false);
            Credential session = await credentials.OpenSessionAsync(tenantId, userId, CredentialClientEnum.Dashboard, null, token).ConfigureAwait(false);
            return new TestAdmin
            {
                Token = personal.BearerToken!,
                Session = session.BearerToken!,
                Elevation = server.Components.Elevation.Issue(session.Id).Elevation
            };
        }

        /// <summary>
        /// Create a token of the default administrator straight in the database of an Admiral that may not run yet.
        /// </summary>
        /// <param name="settings">Settings of the Admiral; its data directory holds the master key.</param>
        /// <param name="harborId">Harbor the token is for, or null for a personal token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The token.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public static async Task<string> CreateTokenAsync(ArmadaSettings settings, string? harborId = null, CancellationToken token = default)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            using (DatabaseDriver database = DatabaseDriverFactory.Create(settings.Database, quiet))
            {
                CredentialService credentials = new CredentialService(database, new SecretProtector(MasterKeyProvider.ForSettings(settings)));
                Credential created = await credentials.CreateAsync(Constants.DefaultTenantId, Constants.DefaultUserId,
                    harborId != null ? CredentialKindEnum.Harbor : CredentialKindEnum.Personal, "test", harborId, null, token).ConfigureAwait(false);
                return created.BearerToken!;
            }
        }

        /// <summary>
        /// A personal token that is not stored yet.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <returns>The credential, with its token.</returns>
        public static Credential NewCredential(string tenantId, string userId)
        {
            return new Credential(tenantId, userId) { BearerToken = CredentialTokens.Create(CredentialKindEnum.Personal) };
        }

        /// <summary>
        /// Send the elevated session with every request of a client.
        /// </summary>
        /// <param name="client">Client.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="client"/> is null.</exception>
        public void SignIn(HttpClient client)
        {
            if (client == null) throw new ArgumentNullException(nameof(client));
            client.DefaultRequestHeaders.Remove(ElevationService.HeaderName);
            client.DefaultRequestHeaders.Remove("X-Token");
            client.DefaultRequestHeaders.Add("X-Token", Session);
            client.DefaultRequestHeaders.Add(ElevationService.HeaderName, Elevation);
        }

        #endregion
    }
}
