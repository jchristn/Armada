namespace Armada.Core.Models
{
    /// <summary>
    /// The version a person lets the work of an objective write.
    /// </summary>
    public class ObjectiveVersionRequest
    {
        /// <summary>
        /// The version, such as 1.4.0.
        /// </summary>
        public string Version { get; set; } = "";
    }
}
