namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Which runtimes are installed on the Admiral host (1.6.0), in the same shape a Harbor advertises its runtimes in
    /// <see cref="Harbor.Capabilities"/>: one entry per runtime, named by its <c>AgentRuntimeEnum</c> name, with
    /// <see cref="HarborCapability.Available"/> and a detail (the resolved path, or why it is missing). Detected with the
    /// same rules a Harbor uses (<c>HarborRuntimeDetector</c>), so a wizard can treat both hosts alike.
    /// </summary>
    public class AdmiralRuntimeInventory
    {
        #region Public-Members

        /// <summary>
        /// Every runtime with its install state. The CLI harnesses (Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, Pi
        /// and Antigravity) are looked up on the Admiral's PATH; a runtime with no CLI (ApiEndpoint) is always available.
        /// Never null.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<HarborCapability> Runtimes
        {
            get => _Runtimes;
            set => _Runtimes = value ?? new List<HarborCapability>();
        }

        /// <summary>
        /// When the detection ran (UTC).
        /// </summary>
        public DateTime CheckedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private List<HarborCapability> _Runtimes = new List<HarborCapability>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate an empty inventory.
        /// </summary>
        public AdmiralRuntimeInventory()
        {
        }

        #endregion
    }
}
