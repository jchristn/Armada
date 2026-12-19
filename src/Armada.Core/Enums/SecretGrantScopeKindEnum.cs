namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a secret grant is limited to (AG-8.4).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SecretGrantScopeKindEnum
    {
        /// <summary>
        /// A vessel by id, or * for every vessel of the tenant and work without one.
        /// </summary>
        Vessel,

        /// <summary>
        /// A registry by id. The value is then delivered only to a run that publishes there.
        /// </summary>
        Registry,

        /// <summary>
        /// A duty by name.
        /// </summary>
        Duty
    }
}
