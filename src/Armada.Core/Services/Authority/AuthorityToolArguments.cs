namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The tool arguments that decide which authority a call needs, whatever the tool.
    /// </summary>
    internal sealed class AuthorityToolArguments
    {
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private static readonly string[] _PlaceFields = { "parentEmployeeId", "ownerUserId", "scope", "shared" };

        private static readonly Dictionary<string, RetuneClassEnum> _ClassFields = new Dictionary<string, RetuneClassEnum>(StringComparer.OrdinalIgnoreCase)
        {
            { "promptTemplateName", RetuneClassEnum.Instructions },
            { "instructions", RetuneClassEnum.Instructions },
            { "additionalInstructions", RetuneClassEnum.Instructions },
            { "description", RetuneClassEnum.Instructions },
            { "skillIds", RetuneClassEnum.Skills },
            { "duties", RetuneClassEnum.Duties },
            { "routing", RetuneClassEnum.Routing },
            { "defaultCaptainId", RetuneClassEnum.Routing },
            { "captainPriorities", RetuneClassEnum.Routing },
            { "ladder", RetuneClassEnum.Routing },
            { "selectionStrategy", RetuneClassEnum.Routing },
            { "priorityAvailability", RetuneClassEnum.Routing },
            { "priorityExhaustion", RetuneClassEnum.Routing },
            { "firstResponseTimeoutMs", RetuneClassEnum.Routing },
            { "stageBudgetMinutes", RetuneClassEnum.Routing },
            { "overrunAction", RetuneClassEnum.Routing },
            { "turnSettings", RetuneClassEnum.WakeTuning },
            { "maxFiles", RetuneClassEnum.Envelope },
            { "maxSteps", RetuneClassEnum.Envelope },
            { "maxContextTokens", RetuneClassEnum.Envelope },
            { "capabilities", RetuneClassEnum.Envelope },
            { "acceptMeasured", RetuneClassEnum.Envelope }
        };

        public string? VesselId { get; set; } = null;

        public string? MissionId { get; set; } = null;

        public string? VoyageId { get; set; } = null;

        public string? EntryId { get; set; } = null;

        public string? PipelineId { get; set; } = null;

        public string? Pipeline { get; set; } = null;

        public string? RequestedCaptainId { get; set; } = null;

        public CaptainTarget? CaptainTarget { get; set; } = null;

        public CaptainTierEnum? Tier { get; set; } = null;

        public WorkspaceKindEnum? WorkspaceKind { get; set; } = null;

        public List<CaptainAssignmentOverride>? CaptainAssignments { get; set; } = null;

        public List<AuthorityToolMission>? Missions { get; set; } = null;

        public RunApprovalOptions? ApprovalOptions { get; set; } = null;

        public LandingModeEnum? LandingMode { get; set; } = null;

        public string? EmployeeId { get; set; } = null;

        public string? Name { get; set; } = null;

        public string? ParentEmployeeId { get; set; } = null;

        public string? SuccessorId { get; set; } = null;

        public List<DutyEnum>? Duties { get; set; } = null;

        public string? DefaultCaptainId { get; set; } = null;

        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        public List<EmployeeCaptainPriority>? Ladder { get; set; } = null;

        public RetuneRouting? Routing { get; set; } = null;

        public string? TemplateId { get; set; } = null;

        public string? RepoUrl { get; set; } = null;

        // The account and visibility of a repository the call creates (scaffold_vessel).
        public string? Account { get; set; } = null;

        public string? Visibility { get; set; } = null;

        public string? DeploymentId { get; set; } = null;

        public string? RequestId { get; set; } = null;

        public string? ProposalId { get; set; } = null;

        // An inbox item, whose id is that of the proposal, deployment, mission or request behind it.
        public string? ItemId { get; set; } = null;

        public string? ConversationId { get; set; } = null;

        public string? StandingOrderId { get; set; } = null;

        // Whether the call would move an employee, give it another owner or change who sees it. Set to null counts too.
        [JsonIgnore]
        public bool ChangesPlace { get; private set; } = false;

        // The retune classes the call names, by the fields it sends.
        [JsonIgnore]
        public List<RetuneClassEnum> RetuneClasses { get; private set; } = new List<RetuneClassEnum>();

        internal static AuthorityToolArguments? Read(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return new AuthorityToolArguments();
            try
            {
                AuthorityToolArguments? args = JsonSerializer.Deserialize<AuthorityToolArguments>(json, _Options);
                if (args == null) return null;
                Dictionary<string, object?> named = JsonSerializer.Deserialize<Dictionary<string, object?>>(json, _Options) ?? new Dictionary<string, object?>();
                args.ChangesPlace = named.Keys.Any(k => _PlaceFields.Contains(k, StringComparer.OrdinalIgnoreCase));
                args.RetuneClasses = named.Keys.Where(k => _ClassFields.ContainsKey(k)).Select(k => _ClassFields[k]).Distinct().OrderBy(c => c).ToList();
                args.ReadItem();
                return args;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private void ReadItem()
        {
            if (String.IsNullOrEmpty(ItemId)) return;
            if (ItemId.StartsWith(Constants.AskActionProposalIdPrefix, StringComparison.Ordinal)) ProposalId = ItemId;
            else if (ItemId.StartsWith(Constants.DeploymentIdPrefix, StringComparison.Ordinal)) DeploymentId = ItemId;
            else if (ItemId.StartsWith(Constants.MissionIdPrefix, StringComparison.Ordinal)) MissionId = ItemId;
            else if (ItemId.StartsWith(Constants.CliPermissionRequestIdPrefix, StringComparison.Ordinal)) RequestId = ItemId;
        }
    }
}
