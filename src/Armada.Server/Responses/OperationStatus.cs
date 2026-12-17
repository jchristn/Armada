namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply of an operation that reports one status word.
    /// </summary>
    public class OperationStatus
    {
        /// <summary>
        /// What happened, for example restarting, shutting_down, processed or all_stopped.
        /// </summary>
        public string Status { get; set; } = "";
    }
}
