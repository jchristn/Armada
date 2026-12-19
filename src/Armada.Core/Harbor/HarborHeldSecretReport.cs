namespace Armada.Core.Harbor
{
    using System.Collections.Generic;

    /// <summary>
    /// What a Harbor says about the secrets it holds (AG-8.1, AG-8.33): which have a value and since when, and the reveals a
    /// person made at that computer. Never a value. Sent after the handshake and whenever something changed; the Admiral answers
    /// with a <see cref="HarborHeldSecretList"/>.
    /// </summary>
    public class HarborHeldSecretReport : HarborMessage
    {
        /// <summary>
        /// The secrets with a value on that computer.
        /// </summary>
        public List<HarborHeldSecretState> Secrets { get; set; } = new List<HarborHeldSecretState>();

        /// <summary>
        /// Reveals the Admiral has not confirmed yet, oldest first.
        /// </summary>
        public List<HarborHeldSecretReveal> Reveals { get; set; } = new List<HarborHeldSecretReveal>();
    }
}
