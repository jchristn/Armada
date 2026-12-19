namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A granted tool server a run did not get, and why (AG-6.10).
    /// </summary>
    public class ToolServerLaunchSkip
    {
        /// <summary>
        /// The server.
        /// </summary>
        public string ToolServerId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Why it was left out.
        /// </summary>
        public ToolServerLaunchSkipEnum Reason { get; set; } = ToolServerLaunchSkipEnum.HarnessCannot;

        /// <summary>
        /// The reason in words, for the mission log.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
