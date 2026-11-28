namespace Armada.Core.Harbor
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginDiscoverRequest"/> (wire type
    /// <c>runtimeLoginDiscoverResult</c>). The server removes the candidates it already tracks.
    /// </summary>
    public class HarborRuntimeLoginDiscoverResult : HarborRuntimeLoginReply
    {
        #region Public-Members

        /// <summary>
        /// Candidates found on the host, each probed.
        /// </summary>
        public List<RuntimeLoginCandidate> Candidates { get; set; } = new List<RuntimeLoginCandidate>();

        #endregion
    }
}
