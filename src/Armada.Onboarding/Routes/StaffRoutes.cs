namespace Armada.Onboarding.Routes
{
    using System;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Staff back office: codes, accounts, support and the audit log.
    /// </summary>
    public static class StaffRoutes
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

            routes.Get("/staff/codes", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Codes.ListAsync(ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/staff/codes", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Codes.CreateAsync(ctx.Body<CodeCreateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Delete("/staff/codes/{id}", RouteAccessEnum.Staff, async ctx =>
            {
                await s.Codes.DeactivateAsync(ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Get("/staff/accounts", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Staff.ListAccountsAsync(ctx.Query("search"), ctx.QueryInt("pageNumber", 1), ctx.QueryInt("pageSize", 25), ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/staff/accounts/{id}", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Staff.GetAccountAsync(ctx.Parameter("id"), ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/staff/accounts/{id}/state", RouteAccessEnum.Staff, async ctx =>
            {
                await s.Staff.SetStateAsync(ctx.Parameter("id"), ctx.Body<AccountStateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return await s.Staff.GetAccountAsync(ctx.Parameter("id"), ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/staff/accounts/{id}/plan", RouteAccessEnum.Staff, async ctx =>
            {
                await s.Staff.SetPlanAsync(ctx.Parameter("id"), ctx.Body<PlanChangeRequest>().PlanName, ctx.Actor, ctx.Token).ConfigureAwait(false);
                return await s.Staff.GetAccountAsync(ctx.Parameter("id"), ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/staff/support/cases", RouteAccessEnum.Staff, async ctx =>
            {
                string? status = ctx.Query("status");
                SupportCaseStatusEnum? filter = null;
                if (status != null)
                {
                    if (!Enum.TryParse<SupportCaseStatusEnum>(status, true, out SupportCaseStatusEnum parsed)) throw OnboardingException.BadRequest("Unknown status " + status + ".");
                    filter = parsed;
                }

                return await s.Support.ListAsync(ctx.RequiredSession, filter, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/staff/support/cases/{id}", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Support.GetAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/staff/support/cases/{id}", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Support.StaffUpdateAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Body<StaffCaseUpdateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/staff/support/cases/{id}/messages", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Support.AddMessageAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Body<SupportMessageRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/staff/support/cases/{id}/attachments/{attachmentId}", RouteAccessEnum.Staff, ctx => SupportRoutes.SendAttachmentAsync(ctx, s));

            routes.Get("/staff/audit", RouteAccessEnum.Staff, async ctx =>
            {
                return await s.Staff.ListAuditAsync(ctx.Query("accountId"), ctx.QueryInt("pageNumber", 1), ctx.QueryInt("pageSize", 50), ctx.Token).ConfigureAwait(false);
            });
        }
    }
}
