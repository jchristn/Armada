namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a dispatch does when its text clearly asks for work of another duty than the one that would do it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DispatchRoutingModeEnum
    {
        /// <summary>
        /// Send work that names nobody to the employee with the better duty, and warn about everything else.
        /// </summary>
        RerouteAndWarn,

        /// <summary>
        /// Only warn. The work goes where it went without the check.
        /// </summary>
        WarnOnly,

        /// <summary>
        /// Do not look at the text.
        /// </summary>
        Off
    }
}
