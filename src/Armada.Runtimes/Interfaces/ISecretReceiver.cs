namespace Armada.Runtimes.Interfaces
{
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// A runtime whose process can be handed the secrets of its run (AG-8.5).
    /// </summary>
    public interface ISecretReceiver
    {
        /// <summary>
        /// What the next launch hands its process, or null. The runtime disposes it when the process exits; a caller whose
        /// launch fails disposes it itself.
        /// </summary>
        SecretRunMaterial? SecretMaterial { get; set; }
    }
}
