namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// One secret the Admiral keeps on a Harbor, as that Harbor is told about it.
    /// </summary>
    public class HarborHeldSecretInfo
    {
        /// <summary>
        /// Secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Kind.
        /// </summary>
        public SecretKindEnum Kind { get; set; } = SecretKindEnum.Token;

        /// <summary>
        /// What it is for, or null.
        /// </summary>
        public string? Description { get; set; } = null;
    }
}
