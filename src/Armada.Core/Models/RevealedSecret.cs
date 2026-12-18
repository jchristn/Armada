namespace Armada.Core.Models
{
    /// <summary>
    /// The value of a secret, read back once (AG-4.2).
    /// </summary>
    public class RevealedSecret
    {
        /// <summary>
        /// Id of the reveal that was recorded.
        /// </summary>
        public string RevealId { get; set; } = "";

        /// <summary>
        /// Secret.
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Its value.
        /// </summary>
        public string Value { get; set; } = "";
    }
}
