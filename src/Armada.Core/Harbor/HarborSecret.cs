namespace Armada.Core.Harbor
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A secret a run on a Harbor is handed (AG-8.5): the value, when the Admiral holds it and its grant names this Harbor, or
    /// where this Harbor reads it itself. The link carries it in a launch or a command to a Harbor that advertises
    /// <see cref="HarborCapabilityFlags.SecretDelivery"/>. It is never logged or stored, and its text form shows no value.
    /// </summary>
    public class HarborSecret
    {
        /// <summary>
        /// The grant (sgr_), by which the Harbor reports what it delivered.
        /// </summary>
        public string GrantId { get; set; } = "";

        /// <summary>
        /// The tenant whose vault it belongs to.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The mission or the check run that is handed it.
        /// </summary>
        public string RunId { get; set; } = "";

        /// <summary>
        /// The secret's name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// How it is delivered.
        /// </summary>
        public SecretDeliveryModeEnum Mode { get; set; } = SecretDeliveryModeEnum.EnvironmentVariable;

        /// <summary>
        /// The variable that holds the value, or the path of the file.
        /// </summary>
        public string VariableName { get; set; } = "";

        /// <summary>
        /// Name of the file, or null.
        /// </summary>
        public string? FileName { get; set; } = null;

        /// <summary>
        /// The tool server of the run that gets it, or null when the run itself does.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// Whether it is a header of that server and not a variable.
        /// </summary>
        public bool IsHeader { get; set; } = false;

        /// <summary>
        /// Where the Harbor reads it, or null when <see cref="Value"/> is sent.
        /// </summary>
        public SecretReference? Reference { get; set; } = null;

        /// <summary>
        /// The value, or null when the Harbor reads it itself.
        /// </summary>
        public string? Value { get; set; } = null;

        /// <summary>
        /// The delivery without its value.
        /// </summary>
        /// <returns>Delivery.</returns>
        public SecretDelivery ToDelivery()
        {
            return new SecretDelivery
            {
                GrantId = GrantId, SecretName = Name, Mode = Mode, VariableName = VariableName, FileName = FileName, Reference = Reference ?? new SecretReference { Name = Name }, FromAdmiral = Reference == null,
                ToolServerId = ToolServerId, IsHeader = IsHeader
            };
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return Name + " as " + Mode + " " + VariableName;
        }
    }
}
