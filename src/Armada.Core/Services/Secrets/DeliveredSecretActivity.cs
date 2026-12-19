namespace Armada.Core.Services.Secrets
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Takes delivered values out of an activity of a run before it is shown or broadcast (AG-8.7).
    /// </summary>
    public static class DeliveredSecretActivity
    {
        /// <summary>
        /// Clean an activity in place.
        /// </summary>
        /// <param name="activity">Activity.</param>
        /// <exception cref="ArgumentNullException">Thrown when activity is null.</exception>
        public static void Redact(RuntimeActivity activity)
        {
            ArgumentNullException.ThrowIfNull(activity);
            if (DeliveredSecrets.Current.IsEmpty) return;
            activity.Summary = DeliveredSecrets.Redact(activity.Summary);
            activity.Description = DeliveredSecrets.Redact(activity.Description);
            activity.Detail = DeliveredSecrets.Redact(activity.Detail);
        }
    }
}
