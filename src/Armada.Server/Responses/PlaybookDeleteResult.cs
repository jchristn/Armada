namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply to deleting a playbook.
    /// </summary>
    public class PlaybookDeleteResult
    {
        /// <summary>
        /// Always deleted.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// The playbook.
        /// </summary>
        public string PlaybookId { get; set; } = "";
    }
}
