namespace Armada.Helm.Infrastructure
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Severity of one line of the doctor's runtime login report.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RuntimeLoginDoctorLevelEnum
    {
        /// <summary>Signed in and nothing to do.</summary>
        Pass,
        /// <summary>Information (for example a login not verified yet).</summary>
        Info,
        /// <summary>Needs attention soon (expiring, unreachable host, verification error, shared account).</summary>
        Warn,
        /// <summary>Captains are on a signed-out or expired login.</summary>
        Fail
    }
}
