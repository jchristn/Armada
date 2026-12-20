namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// What can be done with a secret of the Vault: read about it, see its value for a short time after a reason, store a new one,
    /// replace its value and delete it. Use on the UI loop thread.
    /// </summary>
    public class SecretDialogs
    {
        #region Public-Members

        /// <summary>
        /// Most earlier reveals that are listed with a secret.
        /// </summary>
        public const int MaxEarlier = 5;

        /// <summary>
        /// Shows values and lists who saw them.
        /// </summary>
        public RevealDialogs Reveals { get; }

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public SecretDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            Reveals = new RevealDialogs(context);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// A kind of secret in English words.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>Label.</returns>
        public static string KindText(SecretKindEnum kind)
        {
            switch (kind)
            {
                case SecretKindEnum.SigningKey: return "Signing key";
                case SecretKindEnum.WebhookSecret: return "Webhook secret";
                case SecretKindEnum.PeerCredential: return "Credential of a peer";
                case SecretKindEnum.RegistryKey: return "Registry key";
                case SecretKindEnum.KeyPair: return "Key pair";
                default: return kind.ToString();
            }
        }

        /// <summary>
        /// Show everything known of a secret but its value: who wrote it, which tokens may show it, and who saw it.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="administrator">Whether the person administers the tenant, who sees the tokens and the reveals.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="secret"/> is null.</exception>
        public void Show(Secret secret, bool administrator)
        {
            ArgumentNullException.ThrowIfNull(secret);
            List<Reveal>? earlier = null;
            List<Credential> tokens = new List<Credential>();
            List<SecretGrant>? grants = null;
            PublishingNames names = new PublishingNames();
            ScreenOps.Run(_Context, async () =>
            {
                Secret? full = await _Context.Client.Secrets.GetAsync(secret.Id).ConfigureAwait(false);
                grants = await GrantsAsync(secret.Id).ConfigureAwait(false);
                await names.ReadAsync(_Context.Client).ConfigureAwait(false);
                if (!administrator) return full;
                earlier = await EarlierAsync(secret.Id).ConfigureAwait(false);
                if (full?.RevealScopes?.Count > 0) tokens = await TokensAsync().ConfigureAwait(false);
                return full;
            }, full =>
            {
                if (full != null) ScreenOps.ShowViewer(_Context, _Context.Loc.T("Secret") + ": " + full.Name, Details(full, tokens, earlier, administrator, grants, names), full.Name, "Name");
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// Ask why, then show the value for a short time with who saw it before.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="secret"/> is null.</exception>
        public FormModal Reveal(Secret secret)
        {
            ArgumentNullException.ThrowIfNull(secret);
            List<Reveal>? earlier = null;
            return Reveals.Ask("Show secret", "Secret", secret.Name, "Whoever has this value can use what it opens. Share it only over a safe channel.", async reason =>
            {
                earlier = await EarlierAsync(secret.Id).ConfigureAwait(false);
                return (await _Context.Client.Secrets.RevealAsync(secret.Id, reason).ConfigureAwait(false))?.Value;
            }, () => Before(earlier));
        }

        /// <summary>
        /// Store a new secret.
        /// </summary>
        /// <param name="saved">Called after it was stored.</param>
        /// <returns>The form.</returns>
        public FormModal Create(Action? saved = null)
        {
            FormFields fields = new FormFields(_Context);
            InputField name = fields.Line("Name", "", null, "nuget-key");
            SelectField<string> kind = fields.Choose("Kind", nameof(SecretKindEnum.Token), new[] { SecretKindEnum.Token, SecretKindEnum.RegistryKey, SecretKindEnum.Password, SecretKindEnum.WebhookSecret, SecretKindEnum.File, SecretKindEnum.KeyPair, SecretKindEnum.Other }
                .Select(k => new SelectOption<string>(k.ToString(), _Context.Loc.T(KindText(k)))));
            SelectField<string> place = fields.Choose("Where the value is kept", nameof(SecretProviderEnum.Stored), Places());
            SelectField<string> harbor = fields.Choose("Harbor", "", new[] { fields.Option("", "The Admiral") });
            InputField value = fields.Line("Value", "", "At least 8 characters.");
            value.Masked = true;
            InputField key = fields.Line("Its name there", "", "The variable, the path, or the name in the other secret manager.");
            InputField field = fields.Line("Field in the answer (optional)", "");
            InputField days = fields.Line("Expires after days (optional)", "", "Armada tells you before it expires.", "30");
            InputField description = fields.Line("Description (optional)", "");
            void Follow()
            {
                value.Visible = place.Value == nameof(SecretProviderEnum.Stored);
                harbor.Visible = !value.Visible;
                key.Visible = !value.Visible && place.Value != nameof(Armada.Core.Models.Secret.LocationHarbor);
                field.Visible = key.Visible && place.Value != nameof(SecretProviderEnum.EnvironmentVariable) && place.Value != nameof(SecretProviderEnum.FilePath);
            }

            place.ValueChanged += (s, e) => Follow();
            Follow();
            ScreenOps.Quiet(_Context, () => _Context.Client.Harbors.ListAsync(), harbors =>
                harbor.Options = new[] { fields.Option("", "The Admiral") }.Concat((harbors ?? new List<Harbor>()).Select(h => new SelectOption<string>(h.Id, h.Name))).ToList());
            FormModal modal = fields.Dialog("Store a secret", "Store", _Context.Loc.T("The value is kept encrypted on the Admiral. Lists and logs never show it."));
            modal.SubmitAsync = async () =>
            {
                if (!Secret.IsValidName(name.Value.Trim())) return "Enter a name of letters, digits, dots, dashes and underscores.";
                bool onHarbor = place.Value == nameof(Armada.Core.Models.Secret.LocationHarbor);
                if (value.Visible && value.Value.Length == 0) return "Enter the value.";
                if (value.Visible && value.Value.Length < Secret.MinValueLength) return "The value needs at least 8 characters.";
                if (onHarbor && String.IsNullOrEmpty(harbor.Value)) return "Choose the Harbor that keeps it.";
                if (key.Visible && String.IsNullOrWhiteSpace(key.Value)) return "Enter its name there.";
                if (!SecretText.TryDays(days.Value, _Context.Clock.UtcNow, out DateTime? expires)) return "Enter the days as a whole number from 1 to 3650, or leave it empty.";
                await _Context.Client.Secrets.CreateAsync(new SecretWriteRequest
                {
                    Name = name.Value.Trim(),
                    Kind = Enum.Parse<SecretKindEnum>(kind.Value ?? nameof(SecretKindEnum.Token)),
                    Description = EntityUi.Blank(description.Value),
                    Value = value.Visible ? value.Value : null,
                    Provider = value.Visible || onHarbor ? null : Enum.Parse<SecretProviderEnum>(place.Value!),
                    HarborId = value.Visible ? null : EntityUi.Blank(harbor.Value),
                    ReferenceKey = key.Visible ? key.Value.Trim() : null,
                    ReferenceField = field.Visible ? EntityUi.Blank(field.Value) : null,
                    ExpiresUtc = expires
                }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result => Stored(result, place.Value == nameof(Armada.Core.Models.Secret.LocationHarbor) ? "The name is stored. Enter the value in the Harbor app on that computer." : "The secret is stored.", saved));
            return modal;
        }

        /// <summary>
        /// Replace the value of a secret. What uses the secret by name gets the new value.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="saved">Called after it was replaced.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="secret"/> is null.</exception>
        public FormModal Replace(Secret secret, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(secret);
            FormFields fields = new FormFields(_Context);
            InputField value = fields.Line("New value", "", "At least 8 characters.");
            value.Masked = true;
            InputField days = fields.Line("Expires after days (optional)", "", "Empty: it does not expire. The old date is forgotten.", "30");
            FormModal modal = fields.Dialog("Replace the value", "Replace", secret.Name + "\n" + _Context.Loc.T("What uses this secret gets the new value from now on. The old value is gone. Who may use it stays as it is."));
            modal.SubmitAsync = async () =>
            {
                if (value.Value.Length == 0) return "Enter the value.";
                if (value.Value.Length < Secret.MinValueLength) return "The value needs at least 8 characters.";
                if (!SecretText.TryDays(days.Value, _Context.Clock.UtcNow, out DateTime? expires)) return "Enter the days as a whole number from 1 to 3650, or leave it empty.";
                await _Context.Client.Secrets.UpdateAsync(secret.Id, new SecretWriteRequest { Value = value.Value, ExpiresUtc = expires }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result => Stored(result, "The value is replaced.", saved));
            return modal;
        }

        /// <summary>
        /// Delete a secret after a confirmation.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="deleted">Called after it was deleted.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="secret"/> is null.</exception>
        public ConfirmDialog Delete(Secret secret, Action? deleted = null)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ConfirmDialog confirm = _Context.Confirm("Delete this secret?", _Context.Loc.T("{{name}} is deleted with its value. Whatever uses it stops working. This cannot be undone.", LocalizationArgs.Of("name", secret.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.Secrets.DeleteAsync(secret.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "The secret is deleted.");
                    deleted?.Invoke();
                }, "The secret could not be deleted."), "Delete");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Whether the Admiral itself keeps the value. Any other value is shown and replaced where it is kept, and the person is told so.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="secret"/> is null.</exception>
        public bool KeptHere(Secret secret)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (secret.Location == Secret.LocationAdmiral) return true;
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, secret.Location == Secret.LocationHarbor
                ? "The Admiral does not have this value. Show or replace it in the Harbor app on the computer that keeps it."
                : "The Admiral does not have this value. Change it where it is kept.");
            return false;
        }

        #endregion

        #region Private-Methods

        private void Stored(object? result, string said, Action? saved)
        {
            if (!(result is bool ok) || !ok) return;
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, said);
            saved?.Invoke();
        }

        private LinkDetailView Details(Secret secret, List<Credential> tokens, List<Reveal>? earlier, bool administrator, List<SecretGrant>? grants, PublishingNames names)
        {
            LinkDetailView view = new LinkDetailView();
            view.Row("Kind", _Context.Loc.T(KindText(secret.Kind)));
            view.Row("Description", EntityUi.Dash(secret.Description));
            if (KeptHere(secret)) view.Row("Value", secret.HasValue ? secret.ValuePreview ?? _Context.Loc.T("Stored") : _Context.Loc.T("None"), t => t.Code);
            view.Row("Where the value is", SecretText.Where(_Context.Loc, secret, names.Harbors) + (String.IsNullOrEmpty(secret.ReferenceKey) ? "" : ": " + secret.ReferenceKey + (String.IsNullOrEmpty(secret.ReferenceField) ? "" : ", " + secret.ReferenceField)));
            string ends = SecretText.Ends(_Context.Loc, secret, _Context.Clock.UtcNow, out StatusSeverityEnum severity);
            view.Row("Expires", secret.ExpiresUtc.HasValue ? ends + " (" + EntityUi.Date(_Context, secret.ExpiresUtc) + ")" : _Context.Loc.T("No end is set"), PublishingText.Style(severity));
            view.Row("Value written by", _Context.Names.Person(secret.ValueSetByUserId) ?? "-");
            view.Row("Value written", EntityUi.Date(_Context, secret.ValueSetUtc));
            view.Row("Last shown", secret.LastRevealedUtc.HasValue ? EntityUi.Date(_Context, secret.LastRevealedUtc) : _Context.Loc.T("Never"));
            view.Row("Created", EntityUi.Date(_Context, secret.CreatedUtc));
            view.Row("ID", secret.Id, t => t.Code);
            view.Section("Who may use it");
            if (grants == null) view.Row("", _Context.Loc.T("The list could not be loaded."), t => t.Error);
            else if (grants.Count == 0) view.Row("", _Context.Loc.T("Nobody yet. Armada itself uses it only where its settings name it."), t => t.Muted);
            foreach (SecretGrant grant in grants ?? new List<SecretGrant>())
                view.Row(SecretText.Grantee(_Context.Loc, grant), SecretText.Scopes(_Context.Loc, grant.Scopes, names.Vessels, names.Registries) + ". " + SecretText.Containment(_Context.Loc, grant.Containment));
            List<SecretValueChange> changes = (secret.ValueChanges ?? new List<SecretValueChange>()).OrderByDescending(c => c.SetUtc).Take(MaxEarlier).ToList();
            if (changes.Count > 1)
            {
                view.Section("Value written before");
                foreach (SecretValueChange change in changes) view.Row(EntityUi.Date(_Context, change.SetUtc), _Context.Names.Person(change.SetByUserId) ?? SecretText.Host(_Context.Loc, change.HarborId, names.Harbors));
            }

            if (!administrator) return view;
            view.Section("Tokens that may show it");
            if (secret.RevealScopes == null || secret.RevealScopes.Count == 0) view.Row("", _Context.Loc.T("None. Only a person who administers this tenant can see the value."), t => t.Muted);
            foreach (SecretRevealScope scope in secret.RevealScopes ?? new List<SecretRevealScope>())
            {
                Credential? token = tokens.FirstOrDefault(c => c.Id == scope.CredentialId);
                string given = _Context.Loc.T("allowed by {{person}} on {{date}}", LocalizationArgs.Of("person", _Context.Names.Person(scope.ScopedByUserId) ?? "-", "date", EntityUi.Date(_Context, scope.ScopedUtc)));
                view.Row(String.IsNullOrEmpty(token?.Name) ? scope.CredentialId : token.Name, scope.Suspended ? given + " (" + _Context.Loc.T("Paused") + ")" : given);
            }

            view.Section("Shown before");
            if (earlier == null) view.Row("", _Context.Loc.T("The list could not be loaded."), t => t.Error);
            else if (earlier.Count == 0) view.Row("", _Context.Loc.T("Never"), t => t.Muted);
            foreach (Reveal reveal in (earlier ?? new List<Reveal>()).Take(MaxEarlier)) view.Row(EntityUi.Date(_Context, reveal.CreatedUtc), Who(reveal) + ": " + reveal.Reason);
            if (earlier?.Count > MaxEarlier) view.Row("", _Context.Loc.T("And {{count}} more, under Reveals.", LocalizationArgs.Of("count", earlier.Count - MaxEarlier)), t => t.Muted);
            return view;
        }

        private string Before(List<Reveal>? earlier)
        {
            string title = _Context.Loc.T("Shown before") + ": ";
            if (earlier == null) return title + _Context.Loc.T("The list could not be loaded.");
            if (earlier.Count == 0) return title + _Context.Loc.T("Never");
            return title + "\n" + String.Join("\n", earlier.Take(MaxEarlier).Select(r => EntityUi.Date(_Context, r.CreatedUtc) + "  " + Who(r) + ": " + r.Reason));
        }

        private string Who(Reveal reveal)
        {
            string person = _Context.Names.Person(reveal.RevealedByUserId) ?? reveal.RevealedByUserId;
            return String.IsNullOrEmpty(reveal.TokenId) ? person : _Context.Loc.T("a token of {{person}}", LocalizationArgs.Of("person", person));
        }

        private IEnumerable<SelectOption<string>> Places()
        {
            yield return new SelectOption<string>(nameof(SecretProviderEnum.Stored), _Context.Loc.T("On the Admiral, encrypted"));
            yield return new SelectOption<string>(nameof(Armada.Core.Models.Secret.LocationHarbor), _Context.Loc.T("Only on one Harbor"), _Context.Loc.T("You enter the value on that computer."));
            foreach (SecretProviderEnum provider in new[] { SecretProviderEnum.EnvironmentVariable, SecretProviderEnum.FilePath, SecretProviderEnum.AwsSecretsManager, SecretProviderEnum.AzureKeyVaultSecret, SecretProviderEnum.HashiCorpVault, SecretProviderEnum.OnePassword })
                yield return new SelectOption<string>(provider.ToString(), _Context.Loc.T(SecretText.Provider(provider)), _Context.Loc.T("Read there when it is needed."));
        }

        private async Task<List<SecretGrant>?> GrantsAsync(string secretId)
        {
            try
            {
                return await ArmadaPaging.ReadAllAsync(new SecretGrantQuery { SecretId = secretId }, (q, ct) => _Context.Client.SecretGrants.EnumerateAsync(q, ct)).ConfigureAwait(false);
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        // Newest first. A list that cannot be read is said so and stops nothing.
        private async Task<List<Reveal>?> EarlierAsync(string secretId)
        {
            try
            {
                List<Reveal> all = await ArmadaPaging.ReadAllAsync(new EnumerationQuery(), (q, ct) => _Context.Client.Credentials.EnumerateRevealsAsync(q, ct)).ConfigureAwait(false);
                return all.Where(r => r.SubjectKind == Core.Models.Reveal.SecretKind && r.SubjectId == secretId).OrderByDescending(r => r.CreatedUtc).ToList();
            }
            catch (ArmadaApiException)
            {
                return null;
            }
        }

        private async Task<List<Credential>> TokensAsync()
        {
            try
            {
                return (await ArmadaPaging.ReadWholeAsync(new PagedQuery(), _Context.Client.Credentials.ListAsync).ConfigureAwait(false))?.Objects ?? new List<Credential>();
            }
            catch (ArmadaApiException)
            {
                // Tokens are shown by id.
                return new List<Credential>();
            }
        }

        #endregion
    }
}
