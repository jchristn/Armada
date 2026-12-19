namespace Armada.Core.Models
{
    /// <summary>
    /// A trigger as created or changed, with its signing secret when one was just made. The secret is shown here once and
    /// never again: the vault keeps it.
    /// </summary>
    public class TriggerWriteResult
    {
        /// <summary>
        /// The trigger.
        /// </summary>
        public Trigger Trigger { get; set; } = new Trigger();

        /// <summary>
        /// The new signing secret, or null when none was made. Store it where the sender signs with it.
        /// </summary>
        public string? SigningSecret { get; set; } = null;
    }
}
