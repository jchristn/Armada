namespace Armada.Core.Database
{
    /// <summary>
    /// The inputs of one workflow profile, in the legacy column and in the new one.
    /// </summary>
    internal sealed class StoredWorkflowInputs
    {
        internal string Id { get; init; } = "";

        internal string Legacy { get; init; } = "";

        internal string? Current { get; init; } = null;
    }
}
