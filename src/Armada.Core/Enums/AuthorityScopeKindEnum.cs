namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What one scope row of an authority item names.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AuthorityScopeKindEnum
    {
        /// <summary>A fleet id (flt_). Covers every vessel in the fleet.</summary>
        Fleet,

        /// <summary>A vessel id (vsl_).</summary>
        Vessel,

        /// <summary>A workspace kind.</summary>
        WorkspaceKind,

        /// <summary>A landing mode, a name of LandingModeEnum.</summary>
        LandingMode,

        /// <summary>A pipeline id or name.</summary>
        Pipeline,

        /// <summary>A captain id (cpt_).</summary>
        Captain,

        /// <summary>A runtime login id (rlg_).</summary>
        Login,

        /// <summary>A runtime, a name of AgentRuntimeEnum.</summary>
        Runtime,

        /// <summary>A model name.</summary>
        Model,

        /// <summary>A captain tier, a name of CaptainTierEnum.</summary>
        Tier,

        /// <summary>A duty, a name of DutyEnum.</summary>
        Duty,

        /// <summary>An employee id (emp_). Covers the employee and everyone below it.</summary>
        Subtree,

        /// <summary>A class of change to a definition.</summary>
        RetuneClass,

        /// <summary>A package registry.</summary>
        Registry,

        /// <summary>A place outsiders read.</summary>
        Channel,

        /// <summary>An account that owns repositories.</summary>
        Account,

        /// <summary>A repository visibility.</summary>
        Visibility,

        /// <summary>A tool server.</summary>
        ToolServer,

        /// <summary>A tool of a tool server.</summary>
        Tool,

        /// <summary>A remote employee.</summary>
        RemoteEmployee
    }
}
