namespace Armada.Core.Models
{
    /// <summary>
    /// What a change of the master key did (AG-8.1). Never a key or a value.
    /// </summary>
    public class MasterKeyChange
    {
        /// <summary>
        /// Secrets encrypted again under the new key.
        /// </summary>
        public int Secrets { get; set; } = 0;

        /// <summary>
        /// Bearer tokens whose stored copy was encrypted again under the new key.
        /// </summary>
        public int Tokens { get; set; } = 0;

        /// <summary>
        /// Stored values that no key of this installation opens. They were unreadable before the change and still are.
        /// </summary>
        public int Unreadable { get; set; } = 0;

        /// <summary>
        /// Where the new key is.
        /// </summary>
        public string Location { get; set; } = "";
    }
}
