namespace Armada.Onboarding.Email
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Sends transactional email.
    /// </summary>
    public interface IEmailSender
    {
        /// <summary>
        /// Send a message.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SendAsync(EmailMessage message, CancellationToken token = default);
    }
}
