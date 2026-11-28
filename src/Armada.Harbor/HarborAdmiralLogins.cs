namespace Armada.Harbor
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// The Admiral's records of the logins it tracks on this Harbor, or why they could not be read.
    /// </summary>
    public class HarborAdmiralLogins
    {
        /// <summary>
        /// The records, or null when the Admiral could not be asked.
        /// </summary>
        public List<RuntimeLogin>? Logins { get; set; } = null;

        /// <summary>
        /// Why the records are missing, or null.
        /// </summary>
        public string? Note { get; set; } = null;
    }
}
