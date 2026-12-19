namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One finding of the plan validator or the fit check, naming the slice and the field (AG-6.2, AG-6.33).
    /// </summary>
    public class PlanSliceFinding
    {
        /// <summary>
        /// The slice, counted from 1 as in the plan.
        /// </summary>
        public int Slice { get; set; } = 0;

        /// <summary>
        /// The field, as a JSON path in the plan, for example <c>missions[3].employee</c>.
        /// </summary>
        public string Field { get; set; } = "";

        /// <summary>
        /// What is wrong.
        /// </summary>
        public PlanSliceFindingCodeEnum Code { get; set; } = PlanSliceFindingCodeEnum.UnknownEmployee;

        /// <summary>
        /// In plain words, with what to do about it.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// The finding as one line, the way the plan's errors are listed.
        /// </summary>
        /// <returns>The line.</returns>
        public override string ToString()
        {
            return "mission " + Slice + ": " + Field + ": " + Message;
        }
    }
}
