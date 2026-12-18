namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Models;

    /// <summary>
    /// The executives of the signed-in person's tenant, for Getting started. The portal only reads them: creating one is a
    /// person's act on the Admiral, with fresh proof of presence, so the portal links to the dashboard for it.
    /// </summary>
    public class ExecutiveService
    {
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ExecutiveService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        /// <summary>
        /// Name the built-in executive and count the others the person can talk to.
        /// </summary>
        /// <param name="session">Unrestricted user session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executives.</returns>
        /// <exception cref="OnboardingException">403 for a restricted session, or on Admiral failure.</exception>
        public async Task<PortalExecutives> ReadAsync(PortalSession session, CancellationToken token = default)
        {
            string userToken = _Sessions.RequireAdmiralToken(session);
            try
            {
                return await _Context.GatewayFor(session).GetExecutivesAsync(userToken, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                throw OnboardingContext.Translate(e);
            }
        }
    }
}
