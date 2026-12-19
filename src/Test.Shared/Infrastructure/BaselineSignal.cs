namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// A signal as a 1.x server returned it. 2.0.0 carries each one over as an event.
    /// </summary>
    public sealed class BaselineSignal
    {
        /// <summary>Signal id.</summary>
        public string Id { get; set; } = "";
    }
}
