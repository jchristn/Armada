namespace Armada.Core.Models
{
    /// <summary>
    /// How many runtime logins one host has, and how many of them are signed in, for the summary route. Not thread safe.
    /// </summary>
    public class RuntimeLoginHostCount
    {
        /// <summary>
        /// Harbor the logins live on (hbr_ prefix), or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Host label: the Harbor's name, or "Admiral" for the Admiral host.
        /// </summary>
        public string HostName { get; set; } = "Admiral";

        /// <summary>
        /// Logins on this host.
        /// </summary>
        public int Count { get; set; } = 0;

        /// <summary>
        /// Those whose status is SignedIn.
        /// </summary>
        public int SignedIn { get; set; } = 0;
    }
}
