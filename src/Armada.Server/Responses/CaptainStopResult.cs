namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to stopping a captain.
    /// </summary>
    public class CaptainStopResult
    {
        /// <summary>
        /// Always stopped.
        /// </summary>
        public string Status { get; set; } = "";
    }
}
