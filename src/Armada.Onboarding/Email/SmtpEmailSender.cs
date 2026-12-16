namespace Armada.Onboarding.Email
{
    using System;
    using System.Net;
    using System.Net.Mail;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Settings;

    /// <summary>
    /// Sends email over SMTP (STARTTLS when enabled). Thread-safe: each message uses its own client.
    /// </summary>
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Email settings with an SMTP host.</param>
        /// <exception cref="ArgumentNullException">The settings are null.</exception>
        /// <exception cref="ArgumentException">No SMTP host is set.</exception>
        public SmtpEmailSender(EmailSettings settings)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (String.IsNullOrWhiteSpace(settings.SmtpHost)) throw new ArgumentException("SmtpHost is required.", nameof(settings));
        }

        /// <inheritdoc />
        public async Task SendAsync(EmailMessage message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            using (SmtpClient client = new SmtpClient(_Settings.SmtpHost, _Settings.SmtpPort))
            using (MailMessage mail = new MailMessage())
            {
                client.EnableSsl = _Settings.SmtpUseTls;
                client.DeliveryMethod = SmtpDeliveryMethod.Network;
                if (!String.IsNullOrEmpty(_Settings.SmtpUsername)) client.Credentials = new NetworkCredential(_Settings.SmtpUsername, _Settings.SmtpPassword);
                mail.From = new MailAddress(_Settings.From, _Settings.FromName);
                mail.To.Add(new MailAddress(message.To));
                mail.Subject = message.Subject;
                mail.Body = message.Body;
                mail.BodyEncoding = Encoding.UTF8;
                mail.SubjectEncoding = Encoding.UTF8;
                mail.IsBodyHtml = false;
                await client.SendMailAsync(mail, token).ConfigureAwait(false);
            }
        }
    }
}
