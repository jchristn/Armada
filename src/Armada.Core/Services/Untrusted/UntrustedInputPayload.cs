namespace Armada.Core.Services.Untrusted
{
    using System.Collections.Generic;

    /// <summary>
    /// Payload of <see cref="UntrustedInputRecorder.EventType"/> (AG-6.11).
    /// </summary>
    public sealed class UntrustedInputPayload
    {
        /// <summary>
        /// Where the run was given them: instructions, prompt or tool_servers.
        /// </summary>
        public string Where { get; set; } = "";

        /// <summary>
        /// What they are: block labels or tool server names.
        /// </summary>
        public List<string> Sources { get; set; } = new List<string>();
    }
}
