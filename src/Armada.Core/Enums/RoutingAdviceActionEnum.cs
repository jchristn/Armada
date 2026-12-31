namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a dispatch did about work that looks meant for another employee.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RoutingAdviceActionEnum
    {
        /// <summary>
        /// The work went to the employee with the better duty.
        /// </summary>
        Rerouted,

        /// <summary>
        /// The work stayed where it was, with a warning.
        /// </summary>
        Warned
    }
}
