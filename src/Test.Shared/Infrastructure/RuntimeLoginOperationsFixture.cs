namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// The Admiral side of runtime login operations over a test database: the login service, a host (scripted, or real
    /// host operations from <see cref="RuntimeLoginHostTestKit"/>), no Harbor links, and the captain changes Verify made.
    /// </summary>
    public sealed class RuntimeLoginOperationsFixture
    {
        #region Public-Members

        /// <summary>
        /// Database.
        /// </summary>
        public DatabaseDriver Database { get; }

        /// <summary>
        /// Login service.
        /// </summary>
        public RuntimeLoginService Logins { get; }

        /// <summary>
        /// The scripted host, when no other host was given.
        /// </summary>
        public ScriptedRuntimeLoginHandler Host { get; } = new ScriptedRuntimeLoginHandler();

        /// <summary>
        /// Settings the operations read.
        /// </summary>
        public RuntimeLoginSettings Settings { get; }

        /// <summary>
        /// The operations.
        /// </summary>
        public RuntimeLoginOperations Operations { get; }

        /// <summary>
        /// Captain changes reported by Verify.
        /// </summary>
        public List<RuntimeLoginGateResult> Changed { get; } = new List<RuntimeLoginGateResult>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Create the fixture.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="host">The Admiral host's operations, or null for <see cref="Host"/>.</param>
        /// <param name="settings">Settings, or null for defaults.</param>
        /// <param name="harbors">Harbor links, or null for none.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public RuntimeLoginOperationsFixture(DatabaseDriver database, IHarborRuntimeLoginHandler? host = null, RuntimeLoginSettings? settings = null, HarborConnectionManager? harbors = null)
        {
            Database = database ?? throw new ArgumentNullException(nameof(database));
            LoggingModule logging = RuntimeLoginTestKit.QuietLogging();
            Settings = settings ?? new RuntimeLoginSettings();
            Logins = new RuntimeLoginService(database, logging);
            Operations = new RuntimeLoginOperations(Logins, database, Settings, host ?? Host, harbors, logging);
            Operations.OnCaptainsChanged = (login, result) => { lock (Changed) Changed.Add(result); return Task.CompletedTask; };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A new tenant.
        /// </summary>
        /// <param name="name">Name prefix.</param>
        /// <returns>The tenant id.</returns>
        public async Task<string> NewTenantAsync(string name)
        {
            TenantMetadata tenant = await Database.Tenants.CreateAsync(new TenantMetadata(name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8))).ConfigureAwait(false);
            return tenant.Id;
        }

        /// <summary>
        /// A new idle Claude Code captain, bound to a login when one is given.
        /// </summary>
        /// <param name="tenant">Tenant.</param>
        /// <param name="name">Captain name.</param>
        /// <param name="loginId">Login, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored captain.</returns>
        public async Task<Captain> NewCaptainAsync(string tenant, string name, string? loginId, CancellationToken token = default)
        {
            Captain captain = await Database.Captains.CreateAsync(new Captain(name, AgentRuntimeEnum.ClaudeCode) { TenantId = tenant }, token).ConfigureAwait(false);
            if (loginId != null) captain = await Logins.BindCaptainAsync(tenant, captain.Id, loginId, token).ConfigureAwait(false);
            return (await Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false))!;
        }

        #endregion
    }
}
