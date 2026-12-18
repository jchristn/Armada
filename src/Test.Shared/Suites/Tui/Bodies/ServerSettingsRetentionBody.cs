namespace Test.Shared.Suites.Tui.Bodies
{
    /// <summary>
    /// Retention group of PUT /api/v1/settings; nullable so an absent field reads as null (the production defaults would mask it).
    /// </summary>
    public class ServerSettingsRetentionBody
    {
        #region Public-Members

        /// <summary>
        /// Job retention days.
        /// </summary>
        public int? JobRetentionDays { get; set; } = null;

        /// <summary>
        /// Conversation archive days.
        /// </summary>
        public int? ConversationArchiveAfterDays { get; set; } = null;

        #endregion
    }
}
