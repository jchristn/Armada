namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;

    /// <summary>
    /// REST routes for a person's delivery preferences (AG-5.12): how each tier and kind of Needs You item reaches them, and
    /// their quiet hours. Each person reads and sets their own; an employee's run has none.
    /// </summary>
    public class DeliveryPreferenceRoutes
    {
        #region Private-Members

        private const string _Tag = "Inbox";
        private readonly DeliveryPreferenceService _Preferences;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="preferences">Preference service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public DeliveryPreferenceRoutes(DeliveryPreferenceService preferences, JsonSerializerOptions jsonOptions)
        {
            _Preferences = preferences ?? throw new ArgumentNullException(nameof(preferences));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Authentication delegate.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Get("/api/v1/inbox/preferences", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
                await _Preferences.ReadAsync(PersonOf(ctx), req.Http.Token).ConfigureAwait(false)),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Get your delivery preferences")
                .WithDescription("How each tier and kind of Needs You item reaches you: PushNow, HeldForBrief or InAppOnly. Every tier is listed; IsDefault marks one you did not choose (a push for the first two tiers, the brief for notices). A kind's choice wins over its tier's. QuietHours, in your own time zone, hold pushes; only the first tier breaks them, and only when FirstTierBreaks is true. A phone's own category switches still apply after these."))
                .WithResponse(200, OpenApiJson.For<DeliveryPreferences>("Your preferences")));

            app.Put("/api/v1/inbox/preferences", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                string userId = PersonOf(ctx);
                DeliveryPreferences body = RouteCalls.ReadBody<DeliveryPreferences>(req, _JsonOptions) ?? throw new ArgumentException("A JSON body with Tiers, Kinds and QuietHours is required.");
                return await _Preferences.ReplaceAsync(ctx.TenantId ?? Armada.Core.Constants.DefaultTenantId, userId, body, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Set your delivery preferences")
                .WithDescription("Replaces your choices: a tier left out or marked IsDefault follows the default, a kind left out follows its tier, and QuietHours null removes them. Kind is a Needs You kind such as proposal, review, cli_permission or model_alert; TimeZone is an IANA name; Start and End are HH:mm, and a start after the end spans midnight.")
                .WithRequestBody(OpenApiJson.BodyFor<DeliveryPreferences>("Tiers, kinds and quiet hours", true)))
                .WithResponse(200, OpenApiJson.For<DeliveryPreferences>("Your preferences as stored")));
        }

        #endregion

        #region Private-Methods

        private static string PersonOf(AuthContext ctx)
        {
            if (!String.IsNullOrEmpty(ctx.EmployeeId) || String.IsNullOrEmpty(ctx.UserId))
                throw new UnauthorizedAccessException("Delivery preferences belong to a person; an employee's run has none.");
            return ctx.UserId;
        }

        #endregion
    }
}
