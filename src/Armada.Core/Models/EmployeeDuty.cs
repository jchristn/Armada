namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One duty of an employee, with what Armada expects of a stage that carries it.
    /// </summary>
    public class EmployeeDuty
    {
        #region Public-Members

        /// <summary>
        /// The duty.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.General;

        /// <summary>
        /// What the stage has to submit, or null for a free-form result.
        /// </summary>
        public StageSubmissionKindEnum? OutputContract { get; set; } = null;

        /// <summary>
        /// Sections the result has to hold.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> RequiredSections { get; set; } = new List<string>();

        /// <summary>
        /// Armada tools the stage may call.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Tools { get; set; } = new List<string>();

        /// <summary>
        /// Whether the stage verifies the work of others.
        /// </summary>
        public bool Verifies { get; set; } = false;

        /// <summary>
        /// What the stage runs as.
        /// </summary>
        public DutyRunKindEnum RunsAs { get; set; } = DutyRunKindEnum.Mission;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeDuty()
        {
        }

        /// <summary>
        /// Instantiate from a row of the duty catalog.
        /// </summary>
        /// <param name="definition">The row.</param>
        /// <exception cref="ArgumentNullException">Thrown when definition is null.</exception>
        public EmployeeDuty(DutyDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            Duty = definition.Duty;
            OutputContract = definition.OutputContract;
            RequiredSections = definition.RequiredSections.ToList();
            Tools = definition.ToolScope.ToList();
            Verifies = definition.Verifies;
            RunsAs = definition.RunsAs;
        }

        #endregion
    }
}
