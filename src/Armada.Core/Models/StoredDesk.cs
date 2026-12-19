namespace Armada.Core.Models
{
    /// <summary>
    /// A desk as stored, and whether a record it reads changed since it was built.
    /// </summary>
    public class StoredDesk
    {
        /// <summary>
        /// The desk.
        /// </summary>
        public Desk Desk { get; set; } = new Desk();

        /// <summary>
        /// Whether a record it reads changed since it was built.
        /// </summary>
        public bool Stale { get; set; } = false;
    }
}
