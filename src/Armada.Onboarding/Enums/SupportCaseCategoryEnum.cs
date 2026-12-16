namespace Armada.Onboarding.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Category of a support case.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum SupportCaseCategoryEnum
    {
        /// <summary>
        /// Account and sign-in.
        /// </summary>
        Account,

        /// <summary>
        /// Billing and payments.
        /// </summary>
        Billing,

        /// <summary>
        /// Harbor installation and connection.
        /// </summary>
        Harbor,

        /// <summary>
        /// The mobile app.
        /// </summary>
        MobileApp,

        /// <summary>
        /// A defect.
        /// </summary>
        Bug,

        /// <summary>
        /// Anything else.
        /// </summary>
        Other
    }
}
