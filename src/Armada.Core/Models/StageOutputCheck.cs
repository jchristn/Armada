namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A check an employee declares for its results (AG-6.13).
    /// </summary>
    public class StageOutputCheck
    {

        /// <summary>
        /// Most checks one employee may declare.
        /// </summary>
        public const int MaxPerEmployee = 8;

        /// <summary>
        /// The longest limit of <see cref="StageOutputCheckKindEnum.LengthWithin"/>.
        /// </summary>
        public const int MaxLimit = 1000000;

        /// <summary>
        /// What is checked.
        /// </summary>
        public StageOutputCheckKindEnum Kind { get; set; } = StageOutputCheckKindEnum.SchemaValid;

        /// <summary>
        /// The limit, for <see cref="StageOutputCheckKindEnum.LengthWithin"/>: the most characters.
        /// </summary>
        public int? Limit { get; set; } = null;
    }
}
