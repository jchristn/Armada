namespace Armada.Onboarding.Settings
{
    using System;

    /// <summary>
    /// Outgoing email settings. With no SMTP host, messages are written as .eml files to <see cref="OutboxDirectory"/>.
    /// </summary>
    public class EmailSettings
    {
        /// <summary>
        /// SMTP host; empty writes messages to the outbox folder instead.
        /// </summary>
        public string? SmtpHost { get; set; } = null;

        /// <summary>
        /// SMTP port. Default 587, minimum 1, maximum 65535.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 65535.</exception>
        public int SmtpPort
        {
            get { return _SmtpPort; }
            set
            {
                if (value < 1 || value > 65535) throw new ArgumentOutOfRangeException(nameof(SmtpPort), "SmtpPort must be 1 to 65535.");
                _SmtpPort = value;
            }
        }

        /// <summary>
        /// SMTP user name, or null for no authentication.
        /// </summary>
        public string? SmtpUsername { get; set; } = null;

        /// <summary>
        /// SMTP password. Not written to the default settings file.
        /// </summary>
        public string? SmtpPassword { get; set; } = null;

        /// <summary>
        /// Use TLS (STARTTLS) for SMTP. Default true.
        /// </summary>
        public bool SmtpUseTls { get; set; } = true;

        /// <summary>
        /// From address. Default <c>no-reply@localhost</c>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string From
        {
            get { return _From; }
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(From));
                _From = value.Trim();
            }
        }

        /// <summary>
        /// Display name on outgoing mail. Default <c>Armada</c>.
        /// </summary>
        public string FromName { get; set; } = "Armada";

        /// <summary>
        /// Folder for .eml files when no SMTP host is set. Default <c>outbox</c> under the data directory.
        /// </summary>
        public string OutboxDirectory { get; set; } = "outbox";

        private int _SmtpPort = 587;
        private string _From = "no-reply@localhost";
    }
}
