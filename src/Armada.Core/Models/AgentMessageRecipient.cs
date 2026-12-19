namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One recipient of a message: an employee or a person.
    /// </summary>
    public class AgentMessageRecipient
    {
        /// <summary>
        /// Recipient row ID (emr_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AgentMessageRecipientIdPrefix, 24);

        /// <summary>
        /// Message ID.
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// The employee it went to.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The person it went to.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Name of the recipient. Filled in on reading.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Where it was filed in the employee's inbox.
        /// </summary>
        public string? InboxItemId { get; set; } = null;

        /// <summary>
        /// When a turn of the employee took it up. A message to a person is delivered when it is sent.
        /// </summary>
        public DateTime? DeliveredUtc { get; set; } = null;
    }
}
