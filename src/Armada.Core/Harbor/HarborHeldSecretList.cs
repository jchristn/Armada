namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// The secrets the Admiral keeps on a Harbor (AG-8.1, AG-8.33). Sent in answer to a report and when one is created, renamed
    /// or deleted.
    /// </summary>
    public class HarborHeldSecretList : HarborMessage
    {
        /// <summary>
        /// Every secret whose value belongs on that computer.
        /// </summary>
        public List<HarborHeldSecretInfo> Secrets { get; set; } = new List<HarborHeldSecretInfo>();

        /// <summary>
        /// Secrets a person deleted at the Admiral. Their values are deleted on that computer. A secret that is only absent from
        /// the list keeps its value there, unused, because the Admiral may have been restored from an older backup.
        /// </summary>
        public List<string> DeletedIds { get; set; } = new List<string>();

        /// <summary>
        /// The reveals (rvl_) the Admiral recorded, which the Harbor need not report again.
        /// </summary>
        public List<string> RecordedRevealIds { get; set; } = new List<string>();
    }
}
