namespace Armada.Core.Services
{
    /// <summary>
    /// A mission does not fit in the context window of its captain's model. The captain may still do smaller work, so it is not
    /// taken out of the pool.
    /// </summary>
    public sealed class ModelWindowTooSmallException : MissionLaunchConfigurationException
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="message">What does not fit, and what to change.</param>
        public ModelWindowTooSmallException(string message) : base(message) { }
    }
}
