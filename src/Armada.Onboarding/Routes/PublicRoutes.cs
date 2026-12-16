namespace Armada.Onboarding.Routes
{
    using System;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Routes anyone can call: health, configuration, sign-up, sign-in, password reset, invitations, Harbor downloads,
    /// plans and the payment webhook.
    /// </summary>
    public static class PublicRoutes
    {
        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="routes">Registrar.</param>
        /// <exception cref="ArgumentNullException">The registrar is null.</exception>
        public static void Register(RouteRegistrar routes)
        {
            ArgumentNullException.ThrowIfNull(routes);
            OnboardingServices s = routes.Services;

            routes.Get("/health", RouteAccessEnum.Public, async ctx =>
            {
                try
                {
                    await s.Context.Database.Runner.ScalarLongAsync("SELECT 1", null, ctx.Token).ConfigureAwait(false);
                    return new HealthStatus { Status = "Healthy", Version = Armada.Core.Constants.ProductVersion };
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    s.Context.Logging.Warn("[PublicRoutes] health check: database unavailable: " + e.Message);
                    return ctx.Status(503, new HealthStatus { Status = "Unhealthy", Version = Armada.Core.Constants.ProductVersion });
                }
            });

            routes.Get("/config", RouteAccessEnum.Public, ctx => Task.FromResult<object?>(new PortalConfig
            {
                SignupMode = s.Context.Settings.SignupMode,
                BillingEnabled = s.Context.Payments.Enabled,
                PaymentPublishableKey = s.Context.Payments.Enabled ? s.Context.Payments.PublishableKey : null,
                AppStoreUrl = s.Context.Settings.AppStoreUrl,
                PlayStoreUrl = s.Context.Settings.PlayStoreUrl,
                SupportEmail = s.Context.Settings.SupportEmail,
                DefaultAdmiralUrl = s.Context.Admirals.Default.DisplayUrl,
                ReleasesUrl = "https://github.com/" + s.Context.Settings.GitHubRepository + "/releases",
                DeletionGraceDays = s.Context.Settings.DeletionGraceDays
            }));

            routes.Post("/codes/check", RouteAccessEnum.Public, async ctx =>
            {
                CodeCheckRequest body = ctx.Body<CodeCheckRequest>();
                return await s.Codes.CheckAsync(body.Code, body.Email, ctx.IpAddress, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/signup", RouteAccessEnum.Public, async ctx =>
            {
                MessageResult result = await s.Signup.SignupAsync(ctx.Body<SignupRequest>(), ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return ctx.Status(202, result);
            });

            routes.Post("/signup/resend", RouteAccessEnum.Public, async ctx =>
            {
                await s.Signup.ResendAsync(ctx.Body<EmailRequest>().Email, ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return ctx.Status(202);
            });

            routes.Post("/signup/verify", RouteAccessEnum.Public, async ctx =>
            {
                SessionIssue issue = await s.Signup.VerifyAsync(ctx.Body<TokenRequest>().Token, ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return await SessionRoutes.IssueAsync(ctx, s, issue).ConfigureAwait(false);
            });

            routes.Post("/password/forgot", RouteAccessEnum.Public, async ctx =>
            {
                await s.Accounts.ForgotPasswordAsync(ctx.Body<EmailRequest>().Email, ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return ctx.Status(202);
            });

            routes.Post("/password/reset", RouteAccessEnum.Public, async ctx =>
            {
                await s.Accounts.ResetPasswordAsync(ctx.Body<PasswordResetRequest>(), ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Post("/account/email/verify", RouteAccessEnum.Public, async ctx =>
            {
                await s.Accounts.VerifyEmailChangeAsync(ctx.Body<TokenRequest>().Token, ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Get("/invitations/lookup", RouteAccessEnum.Public, async ctx =>
            {
                return await s.Users.LookupAsync(ctx.Query("token"), ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/invitations/accept", RouteAccessEnum.Public, async ctx =>
            {
                SessionIssue issue = await s.Users.AcceptAsync(ctx.Body<InvitationAcceptRequest>(), ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                return await SessionRoutes.IssueAsync(ctx, s, issue).ConfigureAwait(false);
            });

            routes.Get("/harbor/downloads", RouteAccessEnum.Public, async ctx =>
            {
                return await s.Harbor.GetAsync(ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/plans", RouteAccessEnum.Public, async ctx =>
            {
                bool staff = ctx.Session != null && ctx.Session.Kind == SessionKindEnum.Staff;
                return await s.Plans.ListAsync(staff, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/webhooks/payments", RouteAccessEnum.Public, async ctx =>
            {
                string? signature = ctx.Request.Http.Request.Headers.Get("Stripe-Signature");
                bool handled = await s.Billing.HandleWebhookAsync(ctx.RawBody(), signature, ctx.Token).ConfigureAwait(false);
                return new MessageResult { Message = handled ? "Handled." : "Ignored." };
            });
        }
    }
}
