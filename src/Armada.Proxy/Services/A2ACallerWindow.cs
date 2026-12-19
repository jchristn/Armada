namespace Armada.Proxy.Services
{
    /// <summary>
    /// What one address asked for in the current minute, and how many of its requests are open.
    /// </summary>
    internal sealed class A2ACallerWindow
    {
        internal long Minute { get; set; } = 0;

        internal int Requests { get; set; } = 0;

        internal int Open { get; set; } = 0;
    }
}
