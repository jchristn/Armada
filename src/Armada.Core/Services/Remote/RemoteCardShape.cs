namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The parts of an A2A Agent Card that Armada shows and compares, read from the card's JSON.
    /// </summary>
    public class RemoteCardShape
    {
        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Description.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Version.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Where it is reached.
        /// </summary>
        public List<RemoteCardInterface> SupportedInterfaces { get; set; } = new List<RemoteCardInterface>();

        /// <summary>
        /// What it can do.
        /// </summary>
        public RemoteCardCapabilities? Capabilities { get; set; } = null;

        /// <summary>
        /// Skills.
        /// </summary>
        public List<RemoteCardSkill> Skills { get; set; } = new List<RemoteCardSkill>();

        /// <summary>
        /// Media types it reads.
        /// </summary>
        public List<string> DefaultInputModes { get; set; } = new List<string>();

        /// <summary>
        /// Media types it returns.
        /// </summary>
        public List<string> DefaultOutputModes { get; set; } = new List<string>();

        /// <summary>
        /// Signatures.
        /// </summary>
        public List<RemoteCardSignature> Signatures { get; set; } = new List<RemoteCardSignature>();
    }
}
