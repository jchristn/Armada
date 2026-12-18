namespace Armada.Onboarding.Routes
{
    using System;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// The signed-in person's account, users, invitations and credentials.
    /// </summary>
    public static class AccountRoutes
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

            routes.Put("/account/profile", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                PortalSession session = await s.Accounts.UpdateProfileAsync(ctx.RequiredSession, ctx.Body<ProfileUpdateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return await s.Sessions.InfoAsync(session, ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/account/password", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                await s.Accounts.ChangePasswordAsync(ctx.RequiredSession, ctx.Body<PasswordChangeBody>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Post("/account/email", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                await s.Accounts.RequestEmailChangeAsync(ctx.RequiredSession, ctx.Body<EmailChangeRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(202);
            });

            routes.Get("/users", RouteAccessEnum.TenantAdminUnrestricted, async ctx =>
            {
                return await s.Users.ListAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/users/{id}", RouteAccessEnum.TenantAdminUnrestricted, async ctx =>
            {
                return await s.Users.UpdateAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Body<UserUpdateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/invitations", RouteAccessEnum.TenantAdminUnrestricted, async ctx =>
            {
                return await s.Users.ListInvitationsAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/invitations", RouteAccessEnum.TenantAdminUnrestricted, async ctx =>
            {
                return await s.Users.InviteAsync(ctx.RequiredSession, ctx.Body<InvitationCreateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Delete("/invitations/{id}", RouteAccessEnum.TenantAdminUnrestricted, async ctx =>
            {
                await s.Users.RevokeAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Get("/executives", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                return await s.Executives.ReadAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/credentials", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                return await s.Credentials.ListAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/credentials", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                return await s.Credentials.CreateAsync(ctx.RequiredSession, ctx.Body<CredentialCreateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Delete("/credentials/{id}", RouteAccessEnum.UserUnrestricted, async ctx =>
            {
                await s.Credentials.DeleteAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });
        }
    }
}
