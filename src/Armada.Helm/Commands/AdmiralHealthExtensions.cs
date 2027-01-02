namespace Armada.Helm.Commands
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;

    /// <summary>
    /// The health question the commands ask before they do anything else.
    /// </summary>
    public static class AdmiralHealthExtensions
    {
        /// <summary>
        /// True when the Admiral answers its health route with a success status, whatever the body says. Never throws for an
        /// Admiral that is down, slow or broken.
        /// </summary>
        /// <param name="client">Client of the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when healthy.</returns>
        /// <exception cref="ArgumentNullException">client is null.</exception>
        public static async Task<bool> HealthCheckAsync(this ArmadaClient client, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(client);
            try
            {
                await client.Status.GetHealthAsync(token).ConfigureAwait(false);
                return true;
            }
            catch (ArmadaApiException ex)
            {
                // A success status with a body that could not be read still says that the Admiral answers.
                return ex.StatusCode >= 200 && ex.StatusCode < 300;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
