namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where one dependent repository of a propagation stands (AG-8.16).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PropagationTargetStateEnum
    {
        /// <summary>Its batch has not started, or a freeze or a guard holds it.</summary>
        Waiting,

        /// <summary>Its update work was dispatched.</summary>
        Running,

        /// <summary>Its update work finished and landed as the vessel lands work.</summary>
        Updated,

        /// <summary>Its update work failed or was cancelled.</summary>
        Failed,

        /// <summary>There was nothing to dispatch: the vessel is gone, or the fleet action left it out.</summary>
        Skipped,

        /// <summary>Armada does not update it by itself. The reason says why.</summary>
        LeftForPerson
    }
}
