namespace Test.Shared.Infrastructure
{
    using Armada.Core.Settings;

    /// <summary>
    /// The part of the GET/PUT /api/v1/settings response the settings tests read.
    /// </summary>
    public sealed class RetentionSettingsEnvelope
    {
        /// <summary>
        /// Retention settings group.
        /// </summary>
        public RetentionSettings? Retention { get; set; } = null;

        /// <summary>
        /// How the server serves its employees over A2A.
        /// </summary>
        public A2ASettings? A2A { get; set; } = null;
    }
}
