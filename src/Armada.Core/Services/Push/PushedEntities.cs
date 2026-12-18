namespace Armada.Core.Services.Push
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The phones each item was pushed to, so that a push answered on another device can be withdrawn (AG-5.12). Kept in memory,
    /// newest items first out of a bounded set; an item pushed before a restart is not withdrawn.
    /// </summary>
    public sealed class PushedEntities
    {
        #region Public-Members

        /// <summary>
        /// Most items remembered.
        /// </summary>
        public const int MaxEntities = 5000;

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly Dictionary<string, Dictionary<string, PushDevice>> _Shown = new Dictionary<string, Dictionary<string, PushDevice>>(StringComparer.Ordinal);
        private readonly Queue<string> _Order = new Queue<string>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Remember the phones an item was pushed to.
        /// </summary>
        /// <param name="entityId">Item id.</param>
        /// <param name="devices">Phones.</param>
        public void Record(string? entityId, IEnumerable<PushDevice> devices)
        {
            if (String.IsNullOrEmpty(entityId) || devices == null) return;
            lock (_Lock)
            {
                if (!_Shown.TryGetValue(entityId, out Dictionary<string, PushDevice>? shown))
                {
                    shown = new Dictionary<string, PushDevice>(StringComparer.Ordinal);
                    _Shown[entityId] = shown;
                    _Order.Enqueue(entityId);
                    while (_Order.Count > MaxEntities) _Shown.Remove(_Order.Dequeue());
                }

                foreach (PushDevice device in devices) shown[device.Id] = device;
            }
        }

        /// <summary>
        /// The phones an item was pushed to, forgotten as they are returned.
        /// </summary>
        /// <param name="entityId">Item id.</param>
        /// <returns>The phones.</returns>
        public List<PushDevice> Take(string entityId)
        {
            lock (_Lock)
            {
                if (!_Shown.Remove(entityId, out Dictionary<string, PushDevice>? shown)) return new List<PushDevice>();
                return shown.Values.ToList();
            }
        }

        /// <summary>
        /// The data-only message that clears an item's push on a phone.
        /// </summary>
        /// <param name="device">Phone.</param>
        /// <param name="entityId">Item id.</param>
        /// <returns>The message.</returns>
        /// <exception cref="ArgumentNullException">Thrown when device is null.</exception>
        public static PushMessage Withdrawal(PushDevice device, string entityId)
        {
            ArgumentNullException.ThrowIfNull(device);
            PushMessage message = new PushMessage();
            message.To = device.ExpoPushToken;
            message.Title = String.Empty;
            message.Body = String.Empty;
            message.Sound = null;
            message.Data.Kind = PushNotificationKinds.Withdrawn;
            message.Data.EntityId = entityId;
            message.Data.DeviceId = String.IsNullOrEmpty(device.Id) ? null : device.Id;
            return message;
        }

        #endregion
    }
}
