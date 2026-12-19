namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Releases (AG-8.9 to AG-8.15): how registries are asked, how long a push is given to appear and how often it may be tried.
    /// </summary>
    public class PublishingSettings
    {
        #region Public-Members

        /// <summary>
        /// Whether Armada talks only to registries on this computer. A probe connects to no other address, and no key is handed
        /// over and nothing is pushed when the address of the registry is not a loopback address or a folder. For tests and rehearsals.
        /// Default: false.
        /// </summary>
        public bool LoopbackOnly { get; set; } = false;

        /// <summary>
        /// Minutes after a push began during which a registry that does not list the version is not believed, because a push may
        /// still be on its way or not indexed yet. Nothing is pushed again before it is over. Minimum: 0. Default: 15.
        /// </summary>
        public int SettleMinutes
        {
            get => _SettleMinutes;
            set => _SettleMinutes = value >= 0 && value <= 1440 ? value : throw new ArgumentOutOfRangeException(nameof(SettleMinutes), "SettleMinutes must be 0 to 1440.");
        }

        /// <summary>
        /// Minutes Confirm keeps asking a registry for a version that was pushed before it asks a person. Minimum: 1. Default: 60.
        /// </summary>
        public int ConfirmMinutes
        {
            get => _ConfirmMinutes;
            set => _ConfirmMinutes = value >= 1 && value <= 10080 ? value : throw new ArgumentOutOfRangeException(nameof(ConfirmMinutes), "ConfirmMinutes must be 1 to 10080.");
        }

        /// <summary>
        /// Seconds before a registry is asked the second time. Each further wait is twice as long, up to five minutes.
        /// Minimum: 1. Default: 10.
        /// </summary>
        public int ProbeBackoffSeconds
        {
            get => _ProbeBackoffSeconds;
            set => _ProbeBackoffSeconds = value >= 1 && value <= 300 ? value : throw new ArgumentOutOfRangeException(nameof(ProbeBackoffSeconds), "ProbeBackoffSeconds must be 1 to 300.");
        }

        /// <summary>
        /// How many Publish missions one release may start before it asks a person. Minimum: 1. Default: 3.
        /// </summary>
        public int MaxPublishAttempts
        {
            get => _MaxPublishAttempts;
            set => _MaxPublishAttempts = value >= 1 && value <= 10 ? value : throw new ArgumentOutOfRangeException(nameof(MaxPublishAttempts), "MaxPublishAttempts must be 1 to 10.");
        }

        /// <summary>
        /// Minutes one release command may run. Minimum: 1. Default: 60.
        /// </summary>
        public int CommandMinutes
        {
            get => _CommandMinutes;
            set => _CommandMinutes = value >= 1 && value <= 1440 ? value : throw new ArgumentOutOfRangeException(nameof(CommandMinutes), "CommandMinutes must be 1 to 1440.");
        }

        /// <summary>
        /// Seconds one request to a registry may take. Minimum: 1. Default: 60.
        /// </summary>
        public int RequestSeconds
        {
            get => _RequestSeconds;
            set => _RequestSeconds = value >= 1 && value <= 600 ? value : throw new ArgumentOutOfRangeException(nameof(RequestSeconds), "RequestSeconds must be 1 to 600.");
        }

        #endregion

        #region Private-Members

        private int _SettleMinutes = 15;
        private int _ConfirmMinutes = 60;
        private int _ProbeBackoffSeconds = 10;
        private int _MaxPublishAttempts = 3;
        private int _CommandMinutes = 60;
        private int _RequestSeconds = 60;

        #endregion
    }
}
