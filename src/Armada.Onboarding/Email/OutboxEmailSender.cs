namespace Armada.Onboarding.Email
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Writes each message as an .eml file to a folder (development and tests) and keeps the last messages in memory.
    /// Thread-safe.
    /// </summary>
    public class OutboxEmailSender : IEmailSender
    {
        /// <summary>
        /// Folder the .eml files go to.
        /// </summary>
        public string Directory { get; }

        /// <summary>
        /// Address written as From.
        /// </summary>
        public string From { get; }

        private readonly List<EmailMessage> _Sent = new List<EmailMessage>();
        private readonly object _Lock = new object();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="directory">Folder.</param>
        /// <param name="from">From address.</param>
        /// <exception cref="ArgumentNullException">The folder is empty.</exception>
        public OutboxEmailSender(string directory, string from)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            Directory = directory;
            From = from ?? "no-reply@localhost";
            System.IO.Directory.CreateDirectory(directory);
        }

        /// <summary>
        /// Messages sent so far, oldest first.
        /// </summary>
        /// <returns>Copy of the list.</returns>
        public List<EmailMessage> Sent()
        {
            lock (_Lock) return new List<EmailMessage>(_Sent);
        }

        /// <inheritdoc />
        public async Task SendAsync(EmailMessage message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            StringBuilder eml = new StringBuilder();
            eml.Append("From: ").Append(From).Append("\r\n");
            eml.Append("To: ").Append(message.To).Append("\r\n");
            eml.Append("Subject: ").Append(message.Subject).Append("\r\n");
            eml.Append("Date: ").Append(DateTime.UtcNow.ToString("r", CultureInfo.InvariantCulture)).Append("\r\n");
            eml.Append("X-Armada-Template: ").Append(message.Template).Append("\r\n");
            eml.Append("Content-Type: text/plain; charset=utf-8\r\n\r\n");
            eml.Append(message.Body.Replace("\n", "\r\n"));
            string name = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".eml";
            await File.WriteAllTextAsync(Path.Combine(Directory, name), eml.ToString(), token).ConfigureAwait(false);
            lock (_Lock)
            {
                _Sent.Add(message);
                if (_Sent.Count > 1000) _Sent.RemoveAt(0);
            }
        }
    }
}
