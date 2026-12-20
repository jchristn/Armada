namespace Armada.Core.Connectivity
{
    using System;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// The outcome of one stage of a <see cref="UrlProbe"/>.
    /// </summary>
    public class UrlProbeStep
    {
        #region Public-Members

        /// <summary>
        /// Which stage.
        /// </summary>
        public UrlProbeStepEnum Step { get; set; } = UrlProbeStepEnum.Parse;

        /// <summary>
        /// How it ended.
        /// </summary>
        public UrlProbeStepStatusEnum Status { get; set; } = UrlProbeStepStatusEnum.Passed;

        /// <summary>
        /// What happened, in a sentence (addresses, the TLS protocol and certificate, the HTTP status, or the error).
        /// </summary>
        public string Detail
        {
            get { return _Detail; }
            set { _Detail = value ?? String.Empty; }
        }

        /// <summary>
        /// <see cref="Detail"/> as a message a client words in its language (<see cref="UrlProbeMessages"/>), or null when
        /// the detail is only technical text (a TLS protocol, an HTTP status line) that reads the same in every language.
        /// </summary>
        public ServerMessage? DetailMessage { get; set; } = null;

        /// <summary>
        /// Time the stage took, in milliseconds.
        /// </summary>
        public long ElapsedMs { get; set; } = 0;

        #endregion

        #region Private-Members

        private string _Detail = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public UrlProbeStep()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="step">Stage.</param>
        /// <param name="status">Outcome.</param>
        /// <param name="detail">What happened.</param>
        /// <param name="elapsedMs">Time taken, in milliseconds.</param>
        public UrlProbeStep(UrlProbeStepEnum step, UrlProbeStepStatusEnum status, string detail, long elapsedMs)
        {
            Step = step;
            Status = status;
            Detail = detail;
            ElapsedMs = elapsedMs;
        }

        /// <summary>
        /// Instantiate with a worded detail; <see cref="Detail"/> is its English text.
        /// </summary>
        /// <param name="step">Stage.</param>
        /// <param name="status">Outcome.</param>
        /// <param name="detail">Detail.</param>
        /// <param name="elapsedMs">Time taken.</param>
        /// <exception cref="ArgumentNullException">detail is null.</exception>
        public UrlProbeStep(UrlProbeStepEnum step, UrlProbeStepStatusEnum status, ServerMessage detail, long elapsedMs)
            : this(step, status, (detail ?? throw new ArgumentNullException(nameof(detail))).Text, elapsedMs)
        {
            DetailMessage = detail;
        }

        #endregion
    }
}
