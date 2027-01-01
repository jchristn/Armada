namespace Armada.Server
{
    /// <summary>Reads only the <c>Executives</c> group of a settings update, as sent.</summary>
    public sealed class ExecutiveSettingsPatchRequest
    {
        /// <summary>Sent members of the group, or null when the group was not sent.</summary>
        public ExecutiveSettingsPatch? Executives { get; set; }
    }
}
