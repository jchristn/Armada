namespace Armada.Core.Services.Publishing
{
    using Armada.Core.Enums;

    /// <summary>
    /// What came of sending one post.
    /// </summary>
    internal sealed class OutwardSend
    {
        internal OutwardPostStateEnum State { get; private init; } = OutwardPostStateEnum.Failed;

        internal string? Url { get; private init; } = null;

        internal string? Message { get; private init; } = null;

        internal static OutwardSend Posted(string? url)
        {
            return new OutwardSend { State = OutwardPostStateEnum.Posted, Url = url };
        }

        internal static OutwardSend Failed(string message)
        {
            return new OutwardSend { State = OutwardPostStateEnum.Failed, Message = message };
        }

        // The request left and no clear answer came back, so it is never sent again by itself.
        internal static OutwardSend Unconfirmed(string message)
        {
            return new OutwardSend { State = OutwardPostStateEnum.Unconfirmed, Message = message + " The post may have been made: look before posting again." };
        }
    }
}
