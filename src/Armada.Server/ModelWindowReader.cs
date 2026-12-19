namespace Armada.Server
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Reads the context window a captain's model is served with, and refuses a launch that cannot fit in it.
    /// </summary>
    internal sealed class ModelWindowReader
    {
        #region Private-Members

        private readonly string _Header = "[ModelWindowReader] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        internal ModelWindowReader(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Why a turn cannot run on a captain's model, or null when it can, or when its window is unknown.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <param name="runtime">Runtime that would start.</param>
        /// <param name="prompt">The prompt.</param>
        /// <param name="listTokens">Tokens of the Armada tools it is sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal or null.</returns>
        internal async Task<string?> RefusalAsync(Captain captain, IAgentRuntime runtime, string prompt, long listTokens, CancellationToken token)
        {
            ModelEndpoint? endpoint = String.IsNullOrEmpty(captain.ModelEndpointId) ? null : await _Database.ModelEndpoints.ReadAsync(captain.ModelEndpointId, token).ConfigureAwait(false);
            HandoffReader reader = HandoffReaderResolver.Resolve(captain, endpoint);
            long? window = reader.ContextTokens > 0 ? reader.ContextTokens : await ReadMuxAsync(captain, runtime, token).ConfigureAwait(false);
            if (window == null) return null;
            long tools = (reader.CanReadFiles ? DutyToolScope.BuiltInToolSchemaTokens : 0) + (reader.HasMcpTools ? listTokens : 0);
            return ModelWindowGuard.Refusal(captain, window, CharacterRatioTokenEstimator.Default.CountTokens(prompt), tools);
        }

        /// <summary>
        /// Refuse a mission that cannot fit.
        /// </summary>
        /// <param name="launch">The launch.</param>
        /// <param name="logDirectory">Log directory, where the mission's instructions file is kept.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ModelWindowTooSmallException">Thrown when it does not fit.</exception>
        internal async Task RequireFitAsync(AgentLaunchContext launch, string logDirectory, CancellationToken token)
        {
            string prompt = launch.Instructions + await ReadInstructionsAsync(launch.Mission.Id, logDirectory, token).ConfigureAwait(false);
            string? refusal = await RefusalAsync(launch.Captain, launch.Runtime, prompt, ToolOffers.ContributorTokens, token).ConfigureAwait(false);
            if (refusal != null) throw new ModelWindowTooSmallException(refusal);
        }

        #endregion

        #region Private-Methods

        // The instructions file the harness reads by itself (CLAUDE.md and its like).
        private async Task<string> ReadInstructionsAsync(string missionId, string logDirectory, CancellationToken token)
        {
            try
            {
                string directory = Path.Combine(logDirectory, "instructions");
                string? file = Directory.Exists(directory) ? Directory.EnumerateFiles(directory, missionId + ".*").FirstOrDefault() : null;
                return file == null ? String.Empty : await File.ReadAllTextAsync(file, token).ConfigureAwait(false);
            }
            catch (IOException ex)
            {
                _Logging.Debug(_Header + "could not read the instructions of mission " + missionId + ": " + ex.Message);
                return String.Empty;
            }
        }

        // Only for a Mux started on this machine: the Mux of a Harbor has endpoints of its own.
        private async Task<long?> ReadMuxAsync(Captain captain, IAgentRuntime runtime, CancellationToken token)
        {
            if (captain.Runtime != AgentRuntimeEnum.Mux || runtime is not MuxRuntime) return null;
            try
            {
                string? name = CaptainRuntimeOptions.GetMuxOptions(captain)?.Endpoint;
                if (String.IsNullOrWhiteSpace(name)) return null;
                string? directory = await MuxProbeDirectory.ResolveAsync(_Database, captain, false, token).ConfigureAwait(false);
                MuxEndpointShowResult shown = await new MuxCliService(_Logging).ShowEndpointAsync(name, directory, token).ConfigureAwait(false);
                return shown.Endpoint?.ContextWindow > 0 ? shown.Endpoint.ContextWindow : null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // An unknown window refuses nothing; Mux itself says what is wrong with the endpoint.
                _Logging.Debug(_Header + "could not read the window of captain " + captain.Id + ": " + ex.Message);
                return null;
            }
        }

        #endregion
    }
}
