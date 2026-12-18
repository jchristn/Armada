namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An operation on the organization tree.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum TreeOperationKindEnum
    {
        /// <summary>
        /// The employee moves under another manager, or becomes a root.
        /// </summary>
        Move,

        /// <summary>
        /// The employee is retired and its reports move on.
        /// </summary>
        Retire,

        /// <summary>
        /// A retired employee comes back.
        /// </summary>
        Restore
    }
}
