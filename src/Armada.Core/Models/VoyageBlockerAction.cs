namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A suggested action for a voyage blocker (R17-6.1): the endpoint that carries it out.
    /// </summary>
    public sealed class VoyageBlockerAction
    {
        /// <summary>The action.</summary>
        public VoyageBlockerActionEnum Kind { get; set; } = VoyageBlockerActionEnum.RestartStage;

        /// <summary>HTTP method of the endpoint, for example POST.</summary>
        public string Method { get; set; } = "POST";

        /// <summary>Path of the endpoint, for example /api/v1/missions/msn_x/retry-landing.</summary>
        public string Path { get; set; } = "";

        /// <summary>What the action does, in English.</summary>
        public string Summary { get; set; } = "";
    }
}
