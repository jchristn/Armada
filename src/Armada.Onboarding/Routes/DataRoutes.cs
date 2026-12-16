namespace Armada.Onboarding.Routes
{
    using System;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;

    /// <summary>
    /// Data exports (streamed from the Admiral) and account deletion. These work for restricted sessions.
    /// </summary>
    public static class DataRoutes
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

            routes.Get("/data/exports", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await ctx.AccountAsync().ConfigureAwait(false);
                return await s.Data.ListExportsAsync(ctx.RequiredSession, ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/data/exports", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await ctx.AccountAsync().ConfigureAwait(false);
                return await s.Data.StartExportAsync(ctx.RequiredSession, ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Get("/data/exports/{id}/download", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await ctx.AccountAsync().ConfigureAwait(false);
                using (AdmiralDownload download = await s.Data.DownloadExportAsync(ctx.RequiredSession, ctx.Parameter("id"), ctx.Actor, ctx.Token).ConfigureAwait(false))
                {
                    ctx.Response.StatusCode = 200;
                    ctx.Response.ContentType = download.ContentType;
                    ctx.Response.Headers["Content-Disposition"] = "attachment; filename=\"" + download.FileName.Replace("\"", "") + "\"";
                    if (download.Length.HasValue)
                    {
                        await ctx.Response.Send(download.Length.Value, download.Content, ctx.Token).ConfigureAwait(false);
                    }
                    else
                    {
                        using (System.IO.MemoryStream buffer = new System.IO.MemoryStream())
                        {
                            await download.Content.CopyToAsync(buffer, ctx.Token).ConfigureAwait(false);
                            await ctx.Response.Send(buffer.ToArray(), ctx.Token).ConfigureAwait(false);
                        }
                    }
                }

                return null;
            });

            routes.Get("/data/deletion", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                return await s.Data.GetDeletionAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Token).ConfigureAwait(false);
            });

            routes.Post("/data/deletion", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                Account account = await ctx.AccountAsync().ConfigureAwait(false);
                return await s.Data.RequestDeletionAsync(ctx.RequiredSession, account, ctx.Body<DeletionCreateRequest>(), ctx.Actor, ctx.Token).ConfigureAwait(false);
            });

            routes.Delete("/data/deletion", RouteAccessEnum.TenantAdmin, async ctx =>
            {
                await s.Data.CancelDeletionAsync(await ctx.AccountAsync().ConfigureAwait(false), ctx.Actor, ctx.Token).ConfigureAwait(false);
                return ctx.Status(204);
            });
        }
    }
}
