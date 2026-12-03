namespace Armada.Core.Models
{
    /// <summary>
    /// One section of a stage's instructions and its size (R17-5.6).
    /// </summary>
    public sealed class PromptSectionSize
    {
        #region Public-Members

        /// <summary>Section name, for example "mission", "prior stage output" or "output contract".</summary>
        public string Name { get; set; } = "";

        /// <summary>Characters the section takes in the composed instructions.</summary>
        public int Chars { get; set; } = 0;

        /// <summary>Whether the section was trimmed to fit the reader's budget.</summary>
        public bool Trimmed { get; set; } = false;

        #endregion
    }
}
