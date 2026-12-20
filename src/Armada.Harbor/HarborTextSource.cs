namespace Armada.Harbor
{
    /// <summary>
    /// The English text of one property of one control, and what <see cref="HarborText"/> shows for it now.
    /// </summary>
    public sealed class HarborTextSource
    {
        /// <summary>
        /// The English text the code set (the catalog key).
        /// </summary>
        public string English { get; set; } = "";

        /// <summary>
        /// The text shown in the active language.
        /// </summary>
        public string Shown { get; set; } = "";
    }
}
