namespace Armada.Core.Services
{
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    internal sealed class CaptainEligibilityContext
    {
        public string RoutingEmployeeName { get; set; } = "";
        public HashSet<string> ExcludedAuthors { get; set; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Captains this stage was rerouted away from for time, with the reason (R17-4.5).
        /// </summary>
        public Dictionary<string, string> StageExclusions { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// The only captains the mission may use, or null for no limit.
        /// </summary>
        public HashSet<string>? AllowedCaptainIds { get; set; } = null;
        public bool UsageFallbackAuthorized { get; set; }
        public bool UsageFallbackRequired { get; set; }
        public bool TieredUpToRequestedCaptain { get; set; } = false;
        public bool StrictCaptainOverride { get; set; } = false;
        public bool InactiveRequestedCaptain { get; set; } = false;
        public string? DefaultCaptainId { get; set; } = null;
        public Employee? Employee { get; set; } = null;
        public WorkerEnvelopeGate? EnvelopeGate { get; set; } = null;
        public Dictionary<string, string> ContextExclusions { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public JudgeStrengthPolicyEnum JudgePolicy { get; set; } = JudgeStrengthPolicyEnum.Off;
        public CaptainTierEnum? JudgeRequiredTier { get; set; } = null;

        /// <summary>Why a captain's measured detection rate is too low for the reviewed work, by captain id. Empty while no minimum is set.</summary>
        public Dictionary<string, string> DetectionRefusals { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
        public HashSet<string> SameFamilyAsAuthors { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Captains on the login or the model of a captain that authored the work a verifier reviews (AG-6.4). A verifier off
        /// this set is preferred when one is free.
        /// </summary>
        public HashSet<string> SharesLoginOrModelWithAuthors { get; } = new HashSet<string>(StringComparer.Ordinal);
        public Dictionary<string, EmployeeOutcomeScore> OutcomeScores { get; } = new Dictionary<string, EmployeeOutcomeScore>(StringComparer.Ordinal);

        /// <summary>
        /// Observed stage duration p50 in milliseconds for the routing employee, by captain, for captains with enough
        /// completed stages of it (R17-5.17). Empty when none have.
        /// </summary>
        public Dictionary<string, long> StageSpeeds { get; set; } = new Dictionary<string, long>(StringComparer.Ordinal);
        public CaptainRoutingResolution Routing { get; set; } = new CaptainRoutingResolution();
        public Dictionary<string, RuntimeLoginRoutingFact> LoginFacts { get; set; } = new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal);
        public DateTime EvaluatedUtc { get; set; } = DateTime.UtcNow;
    }
}
