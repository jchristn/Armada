namespace Armada.Proxy.Services
{
    using System.Threading.Channels;

    /// <summary>
    /// A relayed A2A exchange: the pieces of its answer that arrived and were not yet passed on.
    /// </summary>
    internal sealed class A2AStream
    {
        private const int _MaxWaiting = 1024;

        internal A2AStream(string instanceId)
        {
            InstanceId = instanceId;
            Parts = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(_MaxWaiting) { SingleReader = true, FullMode = BoundedChannelFullMode.Wait });
        }

        internal string InstanceId { get; }

        internal Channel<byte[]> Parts { get; }
    }
}
