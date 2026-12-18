namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Who a report is for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReportAudienceEnum
    {
        /// <summary>
        /// The filer's manager and the people of that manager's office.
        /// </summary>
        Manager,

        /// <summary>
        /// Every manager above the filer and the people of their offices.
        /// </summary>
        Chain,

        /// <summary>
        /// The owner of the filer's root executive.
        /// </summary>
        Owner
    }
}
