namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Takes delivered secret values out of the tags and the status of a span before it is exported (AG-8.7). It is added before the
    /// exporter, and listeners are told of a finished span in the order they were added.
    /// </summary>
    internal sealed class SecretTagListener : IDisposable
    {
        private readonly ActivityListener _Listener;

        internal SecretTagListener()
        {
            _Listener = new ActivityListener { ShouldListenTo = source => true, ActivityStopped = Clean };
            ActivitySource.AddActivityListener(_Listener);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Listener.Dispose();
        }

        internal static void Clean(Activity activity)
        {
            foreach (KeyValuePair<string, object?> tag in activity.TagObjects.ToList())
            {
                if (!(tag.Value is string text)) continue;
                string clean = DeliveredSecrets.Redact(text, out bool redacted);
                if (redacted) activity.SetTag(tag.Key, clean);
            }

            activity.DisplayName = DeliveredSecrets.Redact(activity.DisplayName);
            if (activity.StatusDescription != null) activity.SetStatus(activity.Status, DeliveredSecrets.Redact(activity.StatusDescription));
        }
    }
}
