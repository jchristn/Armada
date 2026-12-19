namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;

    /// <summary>
    /// What one employee does in one run.
    /// </summary>
    public sealed class ScenarioPart
    {
        /// <summary>
        /// The employee, by name.
        /// </summary>
        public string Who { get; set; } = "";

        /// <summary>
        /// Text its prompt holds, when the run must be told from others of the same employee.
        /// </summary>
        public string? When { get; set; } = null;

        /// <summary>
        /// What it does, in order.
        /// </summary>
        public List<ScenarioAct> Do { get; set; } = new List<ScenarioAct>();
    }
}
