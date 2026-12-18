namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A piece of work in the reach of a freeze.
    /// </summary>
    public class FreezableWorkItem
    {
        /// <summary>
        /// What kind of work it is.
        /// </summary>
        public FreezableWorkKindEnum Kind { get; set; } = FreezableWorkKindEnum.Mission;

        /// <summary>
        /// Id of the work.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Its status.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// True when it runs now, so a freeze with cancel stops it. Otherwise a freeze keeps it from starting or landing.
        /// </summary>
        public bool Running { get; set; } = false;

        /// <summary>
        /// Employee that does it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
