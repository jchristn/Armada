namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// An authority item that a tree operation takes away, and why.
    /// </summary>
    public class AuthorityChange
    {
        /// <summary>
        /// Item id (aui_).
        /// </summary>
        public string ItemId { get; set; } = "";

        /// <summary>
        /// Employee that holds it.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Its name.
        /// </summary>
        public string EmployeeName { get; set; } = "";

        /// <summary>
        /// Kind of authority.
        /// </summary>
        public AuthorityKindEnum Kind { get; set; } = AuthorityKindEnum.Dispatch;

        /// <summary>
        /// Why it goes.
        /// </summary>
        public string Reason { get; set; } = "";
    }
}
