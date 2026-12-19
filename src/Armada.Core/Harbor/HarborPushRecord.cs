namespace Armada.Core.Harbor
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What a Harbor wrote down about one push before it began and when it ended. The Harbor never begins a push it has a record of.
    /// </summary>
    public class HarborPushRecord
    {
        /// <summary>The publish intent and its attempt.</summary>
        public string PushId { get; set; } = "";

        /// <summary>How it stands.</summary>
        public HarborPushStateEnum State { get; set; } = HarborPushStateEnum.Running;

        /// <summary>When it began, or was closed.</summary>
        public DateTime StartedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>Until when a command of it may run although the Harbor stopped.</summary>
        public DateTime DeadlineUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When it ended.</summary>
        public DateTime? EndedUtc { get; set; } = null;

        /// <summary>The files or images that arrived.</summary>
        public List<string> Parts { get; set; } = new List<string>();
    }
}
