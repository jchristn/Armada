namespace Armada.Server
{
    /// <summary>Reads only the <c>RuntimeLogins</c> group of a settings update, as sent.</summary>
    public sealed class RuntimeLoginSettingsPatchRequest
    {
        /// <summary>Sent members of the group, or null when the group was not sent.</summary>
        public RuntimeLoginSettingsPatch? RuntimeLogins { get; set; }
    }
}
