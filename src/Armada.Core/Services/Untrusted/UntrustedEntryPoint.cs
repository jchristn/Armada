namespace Armada.Core.Services.Untrusted
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One place where outside text enters a prompt or an agent's tool result (AG-2.28).
    /// </summary>
    public sealed class UntrustedEntryPoint
    {
        #region Public-Members

        /// <summary>
        /// Stable name, for example <c>mission.instructions</c>.
        /// </summary>
        public string Id { get; }

        /// <summary>
        /// The file that wraps the text, relative to <c>src</c>.
        /// </summary>
        public string File { get; }

        /// <summary>
        /// What outside text enters here.
        /// </summary>
        public string Carries { get; }

        /// <summary>
        /// Where the text comes from.
        /// </summary>
        public UntrustedSourceEnum Source { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="id">Stable name.</param>
        /// <param name="file">The file that wraps the text, relative to <c>src</c>.</param>
        /// <param name="source">Where the text comes from.</param>
        /// <param name="carries">What outside text enters here.</param>
        /// <exception cref="ArgumentNullException">Thrown when id, file or carries is null.</exception>
        public UntrustedEntryPoint(string id, string file, UntrustedSourceEnum source, string carries)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            File = file ?? throw new ArgumentNullException(nameof(file));
            Source = source;
            Carries = carries ?? throw new ArgumentNullException(nameof(carries));
        }

        #endregion
    }
}
