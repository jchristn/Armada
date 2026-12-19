namespace Armada.DemoSeed.Organization
{
    /// <summary>
    /// One piece of finished work of the history.
    /// </summary>
    /// <param name="Vessel">Repository.</param>
    /// <param name="Title">Title.</param>
    /// <param name="Doubt">What the Judge doubted when it sent the work back.</param>
    public sealed record DemoTask(string Vessel, string Title, string Doubt);
}
