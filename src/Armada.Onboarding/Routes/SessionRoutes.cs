namespace Armada.Onboarding.Routes
{
    using System;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Session routes: read, sign in (users and staff), sign out.
    /// </summary>
    public static class SessionRoutes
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

            routes.Get("/session", RouteAccessEnum.Public, async ctx =>
            {
                if (ctx.Session == null) return s.Sessions.Anonymous();
                return await s.Sessions.InfoAsync(ctx.Session, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/session/login", RouteAccessEnum.Public, async ctx =>
            {
                SessionIssue issue = await s.SignIn.LoginAsync(ctx.Body<LoginRequest>(), ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                await EndCurrentAsync(ctx, s).ConfigureAwait(false);
                return await IssueAsync(ctx, s, issue).ConfigureAwait(false);
            });

            routes.Post("/staff/session/login", RouteAccessEnum.Public, async ctx =>
            {
                SessionIssue issue = await s.SignIn.StaffLoginAsync(ctx.Body<StaffLoginRequest>(), ctx.IpAddress, ctx.Token).ConfigureAwait(false);
                await EndCurrentAsync(ctx, s).ConfigureAwait(false);
                return await IssueAsync(ctx, s, issue).ConfigureAwait(false);
            });

            // Sign-out works for users and staff, and for a session that already ended (it only clears the cookie).
            routes.Post("/session/logout", RouteAccessEnum.Public, async ctx =>
            {
                if (ctx.Session != null)
                {
                    RequireCsrf(ctx);
                    await s.Sessions.LogoutAsync(ctx.Session, ctx.Token).ConfigureAwait(false);
                }

                ctx.SetCookie(s.Sessions.ClearCookie());
                return ctx.Status(204);
            });

            routes.Post("/session/logout-all", RouteAccessEnum.User, async ctx =>
            {
                await s.Sessions.LogoutAllAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
                await s.Context.Audit.WriteAsync(ctx.RequiredSession.AccountId, ctx.Actor, "session.logout-all", null, ctx.Token).ConfigureAwait(false);
                ctx.SetCookie(s.Sessions.ClearCookie());
                return ctx.Status(204);
            });
        }

        /// <summary>
        /// Set the cookie for a new session and return its session info.
        /// </summary>
        /// <param name="ctx">Request.</param>
        /// <param name="services">Services.</param>
        /// <param name="issue">New session.</param>
        /// <returns>Session info.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static async Task<object?> IssueAsync(RequestContext ctx, OnboardingServices services, SessionIssue issue)
        {
            ArgumentNullException.ThrowIfNull(ctx);
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(issue);
            ctx.SetCookie(services.Sessions.Cookie(issue.Token, issue.Session.ExpiresUtc));
            return await services.Sessions.InfoAsync(issue.Session, ctx.Token).ConfigureAwait(false);
        }

        private static async Task EndCurrentAsync(RequestContext ctx, OnboardingServices services)
        {
            if (ctx.Session != null) await services.Sessions.LogoutAsync(ctx.Session, ctx.Token).ConfigureAwait(false);
        }

        private static void RequireCsrf(RequestContext ctx)
        {
            string? sent = ctx.Request.Http.Request.Headers.Get(RouteRegistrar.CsrfHeader);
            if (!SecretHasher.FixedEquals(sent, ctx.RequiredSession.CsrfToken)) throw OnboardingException.Forbidden("Missing or wrong CSRF token. Reload the page and try again.");
        }
    }
}
