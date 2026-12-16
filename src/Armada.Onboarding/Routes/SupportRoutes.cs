namespace Armada.Onboarding.Routes
{
    using System;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Support cases for customers (restricted sessions included).
    /// </summary>
    public static class SupportRoutes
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

            routes.Get("/support/cases", RouteAccessEnum.User, async ctx =>
            {
                return await s.Support.ListAsync(ctx.RequiredSession, null, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/support/cases", RouteAccessEnum.User, async ctx =>
            {
                return await s.Support.CreateAsync(ctx.RequiredSession, ctx.Body<SupportCaseCreateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/support/cases/{id}", RouteAccessEnum.User, async ctx =>
            {
                return await s.Support.GetAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/support/cases/{id}/messages", RouteAccessEnum.User, async ctx =>
            {
                SupportMessageRequest body = ctx.Body<SupportMessageRequest>();
                body.Internal = false;
                return await s.Support.AddMessageAsync(ctx.RequiredSession, ctx.Parameter("id"), body, ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/support/cases/{id}/attachments", RouteAccessEnum.User, async ctx =>
            {
                return await s.Support.AttachAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Body<AttachmentUploadRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/support/cases/{id}/attachments/{attachmentId}", RouteAccessEnum.User, ctx => SendAttachmentAsync(ctx, s));

            routes.Post("/support/cases/{id}/close", RouteAccessEnum.User, async ctx =>
            {
                return await s.Support.CloseAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });
        }

        /// <summary>
        /// Send an attachment as a download.
        /// </summary>
        /// <param name="ctx">Request.</param>
        /// <param name="services">Services.</param>
        /// <returns>Null (the response is sent).</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static async Task<object?> SendAttachmentAsync(RequestContext ctx, OnboardingServices services)
        {
            ArgumentNullException.ThrowIfNull(ctx);
            ArgumentNullException.ThrowIfNull(services);
            SupportAttachment attachment = await services.Support.ReadAttachmentAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Parameter("attachmentId"), ctx.Token).ConfigureAwait(false);
            ctx.Response.StatusCode = 200;
            ctx.Response.ContentType = "application/octet-stream";
            ctx.Response.Headers["Content-Disposition"] = "attachment; filename=\"" + attachment.FileName.Replace("\"", "") + "\"";
            await ctx.Response.Send(attachment.Data!, ctx.Token).ConfigureAwait(false);
            return null;
        }
    }
}
