namespace Armada.Core.Models
{
    /// <summary>
    /// What to import as a template: a markdown file with front matter, or the name of a library entry.
    /// </summary>
    public class EmployeeTemplateImportRequest
    {
        /// <summary>
        /// Text of a markdown file with front matter, in the shape of the files in examples/employee-templates.
        /// </summary>
        public string? Markdown { get; set; } = null;

        /// <summary>
        /// Name of a library entry, for example software-engineer. Used when Markdown is empty.
        /// </summary>
        public string? LibraryName { get; set; } = null;

        /// <summary>
        /// Name to store it under, when it should differ from the one in the file.
        /// </summary>
        public string? Name { get; set; } = null;
    }
}
