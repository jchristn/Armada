namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Loads what <see cref="StageTimeResolver"/> needs for a stage run (the employee and the captain's model endpoint) and
    /// resolves its effective time settings (R17-4.2). Used by the launcher, which hands the first-response timeout to
    /// the runtime (R17-4.3), and by the health loop, which enforces the budget (R17-4.4, R17-4.5).
    /// </summary>
    public sealed class StageTimeLookup
    {
        #region Public-Members

        /// <summary>
        /// Launch environment variable carrying the resolved first-response timeout in milliseconds (R17-4.3). The API
        /// endpoint runtime reads it, in process or on a Harbor; it is absent when nothing is set.
        /// </summary>
        public const string FirstResponseTimeoutEnvironmentVariable = "ARMADA_FIRST_RESPONSE_TIMEOUT_MS";

        #endregion

        #region Private-Members

        private readonly string _Header = "[StageTimeLookup] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public StageTimeLookup(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Resolve the effective time settings of a stage run on a captain.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <param name="captain">The captain running it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The effective settings; unset when a lookup fails, so a read error never imposes a deadline.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<StageTimeSettings> ResolveAsync(Mission mission, Captain? captain, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            Employee? employee = null;
            ModelEndpoint? endpoint = null;
            try
            {
                if (!String.IsNullOrWhiteSpace(mission.EmployeeName) || mission.EmployeeId != null)
                    employee = await new StageEmployeeResolver(_Database).ReadForMissionAsync(mission, token).ConfigureAwait(false);
                if (captain != null && !String.IsNullOrWhiteSpace(captain.ModelEndpointId))
                    endpoint = await _Database.ModelEndpoints.ReadAsync(captain.ModelEndpointId!, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                _Logging.Warn(_Header + "could not read the employee or endpoint of mission " + mission.Id + ": " + e.Message);
            }
            return StageTimeResolver.Resolve(_Settings, mission, employee, captain, endpoint);
        }

        /// <summary>
        /// Read the first-response timeout a launch was given, if any, within the documented range.
        /// </summary>
        /// <param name="environment">Launch environment, or null.</param>
        /// <returns>The timeout in milliseconds, or null.</returns>
        public static int? ReadFirstResponseTimeout(IReadOnlyDictionary<string, string>? environment)
        {
            if (environment == null || !environment.TryGetValue(FirstResponseTimeoutEnvironmentVariable, out string? text)) return null;
            if (!Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) return null;
            if (value < StageTimeLimits.MinFirstResponseTimeoutMs || value > StageTimeLimits.MaxFirstResponseTimeoutMs) return null;
            return value;
        }

        #endregion
    }
}
