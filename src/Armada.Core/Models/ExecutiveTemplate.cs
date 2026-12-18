namespace Armada.Core.Models
{
    /// <summary>
    /// What an executive can be started from: a title, a description and instructions. A template carries no authority.
    /// </summary>
    public class ExecutiveTemplate
    {
        /// <summary>
        /// Id to send as Template when creating an executive.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name people pick it by, which is also the title it gives.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// What the executive is for.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Prompt template with its instructions.
        /// </summary>
        public string PromptTemplateName { get; set; } = "";
    }
}
