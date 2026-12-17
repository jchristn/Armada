namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to deleting a battery pack.
    /// </summary>
    public class BatteryPackDeleteResult
    {
        /// <summary>
        /// Always true.
        /// </summary>
        public bool Deleted { get; set; } = false;
    }
}
