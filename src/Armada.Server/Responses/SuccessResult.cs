namespace Armada.Server.Responses
{
    /// <summary>
    /// Reply of a delete that has nothing else to say.
    /// </summary>
    public class SuccessResult
    {
        /// <summary>
        /// True when the entity was deleted.
        /// </summary>
        public bool Success { get; set; } = false;
    }
}
