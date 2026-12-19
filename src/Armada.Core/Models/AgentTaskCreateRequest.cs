namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What a person asks one employee: a question that becomes an agent task (<c>POST /api/v1/agent-tasks</c>). It is how
    /// a person sends work to a remote employee, which holds no conversations in Armada.
    /// </summary>
    public class AgentTaskCreateRequest
    {
        /// <summary>
        /// The employee, by id (emp_) or name.
        /// </summary>
        public string Employee { get; set; } = String.Empty;

        /// <summary>
        /// What to do or answer.
        /// </summary>
        public string Text { get; set; } = String.Empty;

        /// <summary>
        /// Short title. Null takes the first line of the text.
        /// </summary>
        public string? Title { get; set; } = null;
    }
}
