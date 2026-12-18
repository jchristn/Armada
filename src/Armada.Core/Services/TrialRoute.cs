namespace Armada.Core.Services
{
    using Armada.Core.Models;

    /// <summary>
    /// A running trial and the definition of the revision it tries, as the dispatch pass applies it.
    /// </summary>
    internal sealed class TrialRoute
    {
        internal RetuneTrial Trial { get; set; } = new RetuneTrial();

        internal EmployeeDefinition Definition { get; set; } = new EmployeeDefinition();
    }
}
