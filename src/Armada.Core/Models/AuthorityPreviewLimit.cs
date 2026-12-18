namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// What an authority is limited to, in one sentence, with the catalog key a client words it by.
    /// </summary>
    public class AuthorityPreviewLimit
    {
        /// <summary>
        /// The sentence in English.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// Catalog key of the sentence.
        /// </summary>
        public string TextKey { get; set; } = "";

        /// <summary>
        /// Values of the sentence, or null when it has none.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The values of one sentence")]
        public Dictionary<string, string>? TextParams { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public AuthorityPreviewLimit()
        {
        }

        /// <summary>
        /// Instantiate from a sentence.
        /// </summary>
        /// <param name="message">The sentence.</param>
        /// <exception cref="ArgumentNullException">Thrown when the message is null.</exception>
        public AuthorityPreviewLimit(ServerMessage message)
        {
            ArgumentNullException.ThrowIfNull(message);
            Text = message.Text;
            TextKey = message.Key;
            TextParams = message.CopyParams();
        }
    }
}
