namespace Armada.Core.Settings
{
    /// <summary>Minimal file envelope for detecting a settings file that predates revision 2.</summary>
    internal class UsageDefaultsFile
    {
        /// <summary>Persisted usage default revision.</summary>
        public UsageDefaultsRevision? UsageCapture { get; set; }
    }
}
