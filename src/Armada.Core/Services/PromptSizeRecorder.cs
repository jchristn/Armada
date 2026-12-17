namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Records the size of the instructions a stage is launched with (R17-5.6): on the mission
    /// (<see cref="Mission.PromptChars"/>, <see cref="Mission.PromptTokens"/>) and as a <c>mission.prompt_sized</c>
    /// event with the size of each section, which the black box carries. Recording never fails a launch.
    /// </summary>
    internal sealed class PromptSizeRecorder
    {
        #region Public-Members

        /// <summary>Event type recorded for each composed instructions file.</summary>
        internal const string PromptSizedEvent = "mission.prompt_sized";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly string _Header = "[PromptSizeRecorder] ";
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        internal PromptSizeRecorder(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Internal-Methods

        internal async Task RecordAsync(Mission mission, Captain? captain, InstructionsComposition composition, long toolSchemaTokens, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (composition == null) throw new ArgumentNullException(nameof(composition));

            int chars = composition.Text.Length;
            long tokens = composition.EstimatedTokens;
            mission.PromptChars = chars;
            mission.PromptTokens = tokens;
            _Logging.Info(_Header + "mission " + mission.Id + " (" + (mission.EmployeeName ?? "Worker") + ") instructions: " + chars + " chars, about "
                + tokens + " tokens; largest sections: " + String.Join(", ", composition.Sections.OrderByDescending(s => s.Chars).Take(3).Select(s => s.Name + " " + s.Chars)));

            try
            {
                await _Database.Missions.RecordPromptSizeAsync(mission.Id, chars, tokens, token).ConfigureAwait(false);
                PromptSizeRecord record = new PromptSizeRecord
                {
                    EmployeeName = mission.EmployeeName,
                    Runtime = captain?.Runtime.ToString(),
                    Chars = chars,
                    EstimatedTokens = tokens,
                    ToolSchemaTokens = Math.Max(0, toolSchemaTokens),
                    Sections = composition.Sections
                };
                ArmadaEvent evt = new ArmadaEvent(PromptSizedEvent, "Instructions: " + chars + " chars, about " + tokens + " tokens");
                evt.TenantId = mission.TenantId;
                evt.UserId = mission.UserId;
                evt.EntityType = "mission";
                evt.EntityId = mission.Id;
                evt.CaptainId = captain?.Id ?? mission.CaptainId;
                evt.MissionId = mission.Id;
                evt.VesselId = mission.VesselId;
                evt.VoyageId = mission.VoyageId;
                evt.Payload = JsonSerializer.Serialize(record);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record the prompt size of mission " + mission.Id + ": " + ex.Message);
            }
        }

        #endregion
    }
}
