namespace Armada.Helm.Infrastructure
{
    /// <summary>
    /// Asks the person at the terminal for their password.
    /// </summary>
    public interface IElevationPrompt
    {
        /// <summary>
        /// Whether a person can answer.
        /// </summary>
        bool CanAsk { get; }

        /// <summary>
        /// Ask for the password.
        /// </summary>
        /// <param name="message">What to show.</param>
        /// <returns>The password, or null when none was entered.</returns>
        string? Ask(string message);
    }
}
