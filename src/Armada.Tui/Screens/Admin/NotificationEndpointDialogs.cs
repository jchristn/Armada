namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Dialogs that add, change, test and delete a notification webhook. Not thread-safe; use on the UI thread.
    /// </summary>
    public class NotificationEndpointDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public NotificationEndpointDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask for a new webhook, or for changes to one.
        /// </summary>
        /// <param name="endpoint">Webhook to change, or null for a new one.</param>
        /// <param name="saved">Called once it is stored.</param>
        /// <returns>The dialog.</returns>
        public FormModal Open(NotificationEndpoint? endpoint = null, Action? saved = null)
        {
            NotificationEndpoint now = endpoint ?? new NotificationEndpoint();
            FormFields fields = new FormFields(_Context);
            InputField name = fields.Line("Name", now.Name);
            InputField url = fields.Line("Address", now.Url, "Where Armada posts to, such as a chat or a pager.", "https://");
            MultiSelectField<string> events = fields.ChooseMany("What should it hear about?", now.Events.Where(e => e != NotificationEventCatalog.All),
                NotificationEventCatalog.Events.Select(e => new SelectOption<string>(e.Name, e.Name, _Context.Loc.T(e.Description))));
            events.Placeholder = "All events";
            SelectField<string> severity = fields.Choose("How much?", now.MinSeverity.ToString(), fields.Options<NotificationEventSeverityEnum>(NotificationText.From));
            InputField cooldown = fields.Line("Seconds before it repeats itself", now.CooldownSeconds.ToString(CultureInfo.InvariantCulture), "The same news about the same thing is not sent again within this time.");
            InputField credential = fields.Line("Secret from the Vault (optional)", "", endpoint?.CredentialSecretId == null ? "Its name; sent as a bearer token." : "One is set. Leave this empty to keep it, or enter a dash to remove it.");
            NotificationEndpointWriteResult? written = null;
            FormModal modal = fields.Dialog(endpoint == null ? "New webhook" : "Change the webhook", endpoint == null ? "Create" : "Save", _Context.Loc.T("Armada posts a signed message here when something happens."));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (!Uri.TryCreate(url.Value.Trim(), UriKind.Absolute, out Uri? address) || (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps)) return "Enter an address that starts with https:// or http://.";
                if (!Int32.TryParse(cooldown.Value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) || seconds > 86400) return "Enter the seconds as a whole number from 0 to 86400.";
                string? secret = EntityUi.Blank(credential.Value);
                NotificationEndpointRequest request = new NotificationEndpointRequest
                {
                    Name = name.Value.Trim(),
                    Url = url.Value.Trim(),
                    Events = events.Values.Count == 0 ? new List<string> { NotificationEventCatalog.All } : events.Values.ToList(),
                    MinSeverity = Enum.Parse<NotificationEventSeverityEnum>(severity.Value ?? nameof(NotificationEventSeverityEnum.Info)),
                    CooldownSeconds = seconds,
                    CredentialSecret = secret == "-" ? "" : secret
                };
                written = endpoint == null
                    ? await _Context.Client.NotificationEndpoints.CreateAsync(request).ConfigureAwait(false)
                    : await _Context.Client.NotificationEndpoints.UpdateAsync(endpoint.Id, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, endpoint == null ? "The webhook is on." : "Saved.");
                saved?.Invoke();
                ShowSecret(written);
            });
            return modal;
        }

        /// <summary>
        /// Turn a webhook on or off.
        /// </summary>
        /// <param name="endpoint">Webhook.</param>
        /// <param name="saved">Called once it is done.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoint"/> is null.</exception>
        public void Switch(NotificationEndpoint endpoint, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            ScreenOps.Run(_Context, () => _Context.Client.NotificationEndpoints.UpdateAsync(endpoint.Id, new NotificationEndpointRequest { Active = !endpoint.Active }), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, endpoint.Active ? "The webhook is off." : "The webhook is on.");
                saved?.Invoke();
            }, "The change could not be saved.");
        }

        /// <summary>
        /// Send a test message and say what came back.
        /// </summary>
        /// <param name="endpoint">Webhook.</param>
        /// <param name="sent">Called once it is done.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoint"/> is null.</exception>
        public void Test(NotificationEndpoint endpoint, Action? sent = null)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            ScreenOps.Run(_Context, () => _Context.Client.NotificationEndpoints.TestAsync(endpoint.Id), result =>
            {
                sent?.Invoke();
                if (result == null) return;
                if (result.Delivered) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The test message arrived.");
                else ScreenOps.ShowText(_Context, "The test message did not arrive", Describe(result.Delivery));
            }, "The test message could not be sent.");
        }

        /// <summary>
        /// Make a new signing secret, shown once.
        /// </summary>
        /// <param name="endpoint">Webhook.</param>
        /// <param name="saved">Called once it is done.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoint"/> is null.</exception>
        public ConfirmDialog Rotate(NotificationEndpoint endpoint, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            ConfirmDialog confirm = _Context.Confirm("Make a new signing secret?", _Context.Loc.T("Armada signs with the new secret at once. The receiver refuses its messages until it has it."), () =>
                ScreenOps.Run(_Context, () => _Context.Client.NotificationEndpoints.UpdateAsync(endpoint.Id, new NotificationEndpointRequest { RotateSecret = true }), written =>
                {
                    saved?.Invoke();
                    ShowSecret(written);
                }, "The change could not be saved."), "Make a new one");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Delete a webhook.
        /// </summary>
        /// <param name="endpoint">Webhook.</param>
        /// <param name="deleted">Called once it is done.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoint"/> is null.</exception>
        public ConfirmDialog Delete(NotificationEndpoint endpoint, Action? deleted = null)
        {
            ArgumentNullException.ThrowIfNull(endpoint);
            ConfirmDialog confirm = _Context.Confirm("Delete this webhook?", _Context.Loc.T("{{name}} hears nothing more, and the record of what it was sent is deleted too. This cannot be undone.", LocalizationArgs.Of("name", endpoint.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.NotificationEndpoints.DeleteAsync(endpoint.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The webhook is deleted.");
                    deleted?.Invoke();
                }, "The webhook could not be deleted."), "Delete");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// A delivery as text: what became of it and what was sent.
        /// </summary>
        /// <param name="delivery">Delivery.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="delivery"/> is null.</exception>
        public string Describe(NotificationDelivery delivery)
        {
            ArgumentNullException.ThrowIfNull(delivery);
            StringBuilder text = new StringBuilder();
            Line(text, "State", _Context.Loc.T(NotificationText.State(delivery.State)));
            Line(text, "Event", delivery.EventName);
            if (!String.IsNullOrEmpty(delivery.SubjectId)) Line(text, "About", delivery.SubjectId);
            Line(text, "Attempts", _Context.Loc.FormatNumber(delivery.Attempts));
            if (delivery.StatusCode.HasValue) Line(text, "Answer", delivery.StatusCode.Value.ToString(CultureInfo.InvariantCulture));
            if (!String.IsNullOrEmpty(delivery.Error)) Line(text, "Error", delivery.Error);
            Line(text, "Created", EntityUi.Date(_Context, delivery.CreatedUtc));
            if (delivery.NextAttemptUtc.HasValue && delivery.State == NotificationDeliveryStateEnum.Pending) Line(text, "Tries again", EntityUi.Date(_Context, delivery.NextAttemptUtc));
            if (!String.IsNullOrEmpty(delivery.Payload)) text.Append('\n').Append(_Context.Loc.T("Payload")).Append(":\n\n").Append(delivery.Payload);
            return text.ToString().TrimEnd();
        }

        #endregion

        #region Private-Methods

        // Stays open until the person closes it: the server never shows the secret again.
        private void ShowSecret(NotificationEndpointWriteResult? written)
        {
            if (String.IsNullOrEmpty(written?.SigningSecret)) return;
            string text = _Context.Loc.T("The receiver checks Armada's signature with this secret. It is not shown again. Press y to copy it.") + "\n\n" + written.SigningSecret;
            ScreenOps.ShowViewer(_Context, "Signing secret", new JsonOrTextViewer(text), written.SigningSecret, "Signing secret");
        }

        private void Line(StringBuilder text, string label, string? value)
        {
            text.Append(_Context.Loc.T(label)).Append(": ").Append(EntityUi.Dash(value)).Append('\n');
        }

        #endregion
    }
}
