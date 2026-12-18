namespace Armada.Core.Models
{
    /// <summary>
    /// Name the tool an employee is offered as. A null name goes back to employee_ and the handle.
    /// </summary>
    public class EmployeeToolRequest
    {
        /// <summary>
        /// The tool name: lower case letters, digits and underscores, at most 64, never beginning armada_.
        /// </summary>
        public string? ToolName { get; set; } = null;

        /// <summary>
        /// The description of the tool. Null takes the employee's.
        /// </summary>
        public string? Description { get; set; } = null;
    }
}
