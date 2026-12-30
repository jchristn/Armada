namespace Test.Shared.Infrastructure
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Mints run tokens the way the server does, for suites that stand in for a captain's process.
    /// </summary>
    public static class RunTokenFixture
    {
        #region Public-Methods

        /// <summary>
        /// Start a turn in a conversation on a captain of its own.
        /// </summary>
        /// <param name="db">Database driver.</param>
        /// <param name="tenantId">Tenant of the conversation's owner.</param>
        /// <param name="userId">The conversation's owner.</param>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="employeeId">The employee that works in it, or null.</param>
        /// <param name="kind">Kind of turn.</param>
        /// <returns>The running turn.</returns>
        public static async Task<Turn> StartTurnAsync(DatabaseDriver db, string tenantId, string userId, string conversationId, string? employeeId = null, TurnKindEnum kind = TurnKindEnum.Message)
        {
            Captain captain = new Captain("turn-captain-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = tenantId, UserId = userId };
            captain = await db.Captains.CreateAsync(captain).ConfigureAwait(false);
            Turn turn = await new TurnService(db, Quiet()).CreateAsync(new Turn { TenantId = tenantId, UserId = userId, ConversationId = conversationId, CaptainId = captain.Id, EmployeeId = employeeId, Kind = kind }).ConfigureAwait(false);
            if (!await db.Turns.TryClaimAsync(turn.Id, captain.Id, 32, 64).ConfigureAwait(false)) throw new InvalidOperationException("The turn was not admitted.");
            return (await db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!;
        }

        /// <summary>
        /// Start a turn in a conversation and mint its token.
        /// </summary>
        /// <param name="db">Database driver.</param>
        /// <param name="tenantId">Tenant of the conversation's owner.</param>
        /// <param name="userId">The conversation's owner.</param>
        /// <param name="conversationId">Conversation.</param>
        /// <returns>The token.</returns>
        public static async Task<string> ForThreadAsync(DatabaseDriver db, string tenantId, string userId, string conversationId)
        {
            Turn turn = await StartTurnAsync(db, tenantId, userId, conversationId).ConfigureAwait(false);
            return (await new RunTokenService(db, Quiet()).MintForTurnAsync(turn, TimeSpan.FromMinutes(30)).ConfigureAwait(false)).Value;
        }

        /// <summary>
        /// Start a turn in a conversation of the shared end-to-end server and mint its token.
        /// </summary>
        /// <param name="fx">Server fixture.</param>
        /// <param name="owner">The conversation's owner.</param>
        /// <param name="conversationId">Conversation.</param>
        /// <returns>The token.</returns>
        public static async Task<string> ForThreadAsync(E2EServerFixture fx, E2ETenantUser owner, string conversationId)
        {
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            return await ForThreadAsync(db, owner.TenantId, owner.UserId, conversationId).ConfigureAwait(false);
        }

        /// <summary>
        /// Mint the token of a mission for the captain it is with.
        /// </summary>
        /// <param name="db">Database driver.</param>
        /// <param name="missionId">Mission.</param>
        /// <returns>The token.</returns>
        public static async Task<string> ForMissionAsync(DatabaseDriver db, string missionId)
        {
            Mission mission = (await db.Missions.ReadAsync(missionId).ConfigureAwait(false))!;
            Captain captain = (await db.Captains.ReadAsync(mission.CaptainId!).ConfigureAwait(false))!;
            return (await new RunTokenService(db, Quiet()).MintForMissionAsync(mission, captain, TimeSpan.FromMinutes(30)).ConfigureAwait(false))!.Value;
        }

        /// <summary>
        /// Mint the token of a mission of the shared end-to-end server.
        /// </summary>
        /// <param name="fx">Server fixture.</param>
        /// <param name="missionId">Mission.</param>
        /// <returns>The token.</returns>
        public static async Task<string> ForMissionAsync(E2EServerFixture fx, string missionId)
        {
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            return await ForMissionAsync(db, missionId).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static LoggingModule Quiet()
        {
            LoggingModule logging = LocalLogging.Create();
            return logging;
        }

        private static async Task<DatabaseDriver> OpenAsync(E2EServerFixture fx)
        {
            DatabaseSettings settings = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") };
            DatabaseDriver db = DatabaseDriverFactory.Create(settings, Quiet());
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        #endregion
    }
}
