namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The size of the instructions a stage was launched with (R17-5.6): the payload of the
    /// <c>mission.prompt_sized</c> event, which the black box carries in the mission's trail.
    /// </summary>
    public sealed class PromptSizeRecord
    {
        #region Public-Members

        /// <summary>The stage's employee.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>The captain's runtime.</summary>
        public string? Runtime { get; set; } = null;

        /// <summary>Characters in the instructions file.</summary>
        public int Chars { get; set; } = 0;

        /// <summary>Estimated tokens of the instructions file (the API runtime's character ratio).</summary>
        public long EstimatedTokens { get; set; } = 0;

        /// <summary>Estimated tokens of the tool schemas sent with every model turn (API endpoint captains), else 0.</summary>
        public long ToolSchemaTokens { get; set; } = 0;

        /// <summary>Each section's size, in file order.</summary>
        [CollectionBound(64, Reason = "At most one per instructions section")]
        public List<PromptSectionSize> Sections { get; set; } = new List<PromptSectionSize>();

        #endregion
    }
}
