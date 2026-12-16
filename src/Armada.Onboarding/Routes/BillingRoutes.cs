namespace Armada.Onboarding.Routes
{
    using System;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Subscription, payment methods, billing details and invoices. These work for restricted sessions so a suspended
    /// account can pay.
    /// </summary>
    public static class BillingRoutes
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

            routes.Get("/subscription", RouteAccessEnum.User, async ctx =>
            {
                Account account = await ctx.AccountAsync().ConfigureAwait(false);
                return await s.Billing.GetViewAsync(account, s.Sessions.AdmiralToken(ctx.RequiredSession), ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/subscription/change", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                PlanChangeRequest body = ctx.Body<PlanChangeRequest>();
                return await s.Billing.ChangePlanAsync(await ctx.AccountAsync().ConfigureAwait(false), body.PlanName, ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/subscription/cancel", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.SetCancelAsync(await ctx.AccountAsync().ConfigureAwait(false), true, ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/subscription/resume", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.SetCancelAsync(await ctx.AccountAsync().ConfigureAwait(false), false, ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/payment-methods", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.ListPaymentMethodsAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/payment-methods/setup", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.CreateSetupAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/payment-methods/{id}/default", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await s.Billing.SetDefaultPaymentMethodAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Delete("/payment-methods/{id}", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await s.Billing.DetachPaymentMethodAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });

            routes.Get("/billing/details", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.GetBillingDetailsAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Token).ConfigureAwait(false);
            });

            routes.Put("/billing/details", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.UpdateBillingDetailsAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Body<BillingDetails>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/invoices", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Billing.ListInvoicesAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Token).ConfigureAwait(false);
            });
        }
    }
}
