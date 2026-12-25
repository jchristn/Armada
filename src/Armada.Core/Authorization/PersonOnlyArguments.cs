namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// The fields of a request body or of tool arguments that decide whether a call is the person's part of an operation that
    /// serves both kinds of act.
    /// </summary>
    public sealed class PersonOnlyArguments
    {
        private static readonly JsonSerializerOptions _Options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private string? _ParentEmployeeId = null;

        /// <summary>
        /// Decision on a command permission request.
        /// </summary>
        public string? Decision { get; set; } = null;

        /// <summary>
        /// Answer to an inbox item.
        /// </summary>
        public string? Option { get; set; } = null;

        /// <summary>
        /// The inbox item. On the route it is in the path, so it is null here.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Command permission policy of a captain.
        /// </summary>
        public string? Policy { get; set; } = null;

        /// <summary>
        /// Command permission policy of a conversation.
        /// </summary>
        public string? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// The person an executive answers to.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Manager of an employee. Null is a change too, so <see cref="MovesEmployee"/> says whether it was sent.
        /// </summary>
        public string? ParentEmployeeId
        {
            get => _ParentEmployeeId;
            set
            {
                _ParentEmployeeId = value;
                MovesEmployee = true;
            }
        }

        /// <summary>
        /// Whether the request names a manager, or takes it away.
        /// </summary>
        [JsonIgnore]
        public bool MovesEmployee { get; private set; } = false;

        /// <summary>
        /// Starting point of a new executive, in whatever form it was sent.
        /// </summary>
        public object? StartingPoint { get; set; } = null;

        /// <summary>
        /// Authority of a new executive.
        /// </summary>
        public List<object?>? Authority { get; set; } = null;

        /// <summary>
        /// Whether a manifest apply grants the authority the manifest asks for.
        /// </summary>
        public bool? GrantAuthority { get; set; } = null;

        /// <summary>
        /// Whether a new executive would get authority. Only the starting point that gives none, by its name, counts as none.
        /// </summary>
        [JsonIgnore]
        public bool GivesAuthority
        {
            get
            {
                if (Authority != null && Authority.Count > 0) return true;
                return StartingPoint != null && !String.Equals(StartingPoint.ToString(), nameof(ExecutiveStartingPointEnum.AskFirst), StringComparison.OrdinalIgnoreCase);
            }
        }

        /// <summary>
        /// What a command permission rule does.
        /// </summary>
        public string? Action { get; set; } = null;

        /// <summary>
        /// Version of a release.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Whether the call only asks what would change.
        /// </summary>
        public bool? DryRun { get; set; } = null;

        /// <summary>
        /// Whether a credential works. Turning one off takes a right away, which needs no proof.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Remote access settings. Only its presence is read.
        /// </summary>
        public object? RemoteControl { get; set; } = null;

        /// <summary>
        /// Settings for verifying employees. Only its presence is read.
        /// </summary>
        public object? Verification { get; set; } = null;

        /// <summary>
        /// Command permission settings. Only its presence is read.
        /// </summary>
        public object? Permissions { get; set; } = null;

        /// <summary>
        /// The vessel the Admiral rebuilds itself from. Only its presence is read.
        /// </summary>
        public string? SelfVesselId { get; set; } = null;

        /// <summary>
        /// Settings of the prices that cost budgets measure. Only its presence is read.
        /// </summary>
        public object? Weathertop { get; set; } = null;

        /// <summary>
        /// Black box settings: where the records of every tenant are kept and sent. Only its presence is read.
        /// </summary>
        public object? BlackBox { get; set; } = null;

        /// <summary>
        /// Runtime login settings: which host variables and key files reach a captain. Only its presence is read.
        /// </summary>
        public object? RuntimeLogins { get; set; } = null;

        /// <summary>
        /// Command a check runs instead of the one its workflow profile names.
        /// </summary>
        public string? CommandOverride { get; set; } = null;

        /// <summary>
        /// Read a body.
        /// </summary>
        /// <param name="json">JSON text, or null.</param>
        /// <returns>The fields, or null when the text is not a JSON object with these types, which counts as the person's part.</returns>
        public static PersonOnlyArguments? Read(string? json)
        {
            if (String.IsNullOrWhiteSpace(json)) return new PersonOnlyArguments();
            try
            {
                return JsonSerializer.Deserialize<PersonOnlyArguments>(json, _Options);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
