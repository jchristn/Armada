namespace Armada.DemoSeed.Organization
{
    /// <summary>
    /// A column of a table the seeder writes.
    /// </summary>
    internal sealed class DemoColumn
    {
        /// <summary>
        /// Name.
        /// </summary>
        internal string Name { get; set; } = "";

        /// <summary>
        /// Whether a row must give it a value.
        /// </summary>
        internal bool Required { get; set; } = false;
    }
}
