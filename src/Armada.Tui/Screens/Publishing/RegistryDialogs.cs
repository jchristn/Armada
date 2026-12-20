namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Releases;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Add, change and remove a registry and its packages, and ask it about a version. Nothing here publishes anything.
    /// </summary>
    public class RegistryDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public RegistryDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a registry, or change one.
        /// </summary>
        /// <param name="registry">Registry, or null for a new one.</param>
        /// <param name="saved">Called with the stored registry, or null.</param>
        /// <returns>The form.</returns>
        public FormModal Open(PackageRegistry? registry = null, Action<PackageRegistry>? saved = null)
        {
            PackageRegistry now = registry ?? new PackageRegistry();
            bool open = true;
            FormFields fields = new FormFields(_Context);
            InputField name = fields.Line("Name", now.Name, null, "nuget");
            SelectField<string> kind = fields.Choose("Kind", now.Kind.ToString(), Enum.GetValues<RegistryKindEnum>().Select(k => new SelectOption<string>(k.ToString(), PublishingText.Kind(_Context.Loc, k), _Context.Loc.T(RegistryKindRules.For(k).Permanence))));
            InputField url = fields.Line("Address", now.Url, null, "https://api.nuget.org/v3/index.json");
            InputField publishUrl = fields.Line("Address to publish to (optional)", now.PublishUrl, "Only when it is another one.");
            SelectField<string> secret = fields.Choose("Key", now.SecretId, KeyOptions(new List<Secret>(), now), "A secret of the Vault of the kind Registry key.");
            InputField reach = fields.Line("What the key can do", now.KeyReach, "In your words, for example: push My.Library only. Armada cannot read it from the key.");
            InputField keyPage = fields.Line("Page where the key is made (optional)", now.KeyPageUrl, "Armada knows it for the public registries.");
            ToggleField brokered = fields.Toggle("Armada pushes by itself", now.Brokered, "The agent never has the key. Choose this where you can.");
            ToggleField enabled = fields.Toggle("In use", now.Enabled, "Off: no release publishes there.");
            PackageRegistry? stored = null;
            FormModal modal = fields.Dialog(registry == null ? "Add a registry" : "Change the registry", registry == null ? "Add" : "Save", _Context.Loc.T("A registry says where packages go. Nothing is published by adding one."));
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (String.IsNullOrWhiteSpace(url.Value)) return "Enter its address.";
                PackageRegistry wanted = new PackageRegistry
                {
                    Id = now.Id,
                    Name = name.Value.Trim(),
                    Kind = Enum.Parse<RegistryKindEnum>(kind.Value ?? nameof(RegistryKindEnum.NuGet)),
                    Url = url.Value.Trim(),
                    PublishUrl = EntityUi.Blank(publishUrl.Value),
                    SecretId = EntityUi.Blank(secret.Value),
                    KeyReach = EntityUi.Blank(reach.Value),
                    KeyPageUrl = EntityUi.Blank(keyPage.Value),
                    Brokered = brokered.Value,
                    Enabled = enabled.Value,
                    Packages = now.Packages
                };
                stored = registry == null ? await _Context.Client.Registries.CreateAsync(wanted).ConfigureAwait(false) : await _Context.Client.Registries.UpdateAsync(registry.Id, wanted).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                open = false;
                Stored(result, stored, saved);
            });
            ScreenOps.Quiet(_Context, () => PublishingNames.SecretsAsync(_Context.Client), secrets =>
            {
                if (!open) return;
                string? chosen = secret.Value;
                modal.Form.Fill(() =>
                {
                    secret.Options = KeyOptions(secrets, now);
                    secret.SetValue(chosen ?? "");
                });
            });
            return modal;
        }

        /// <summary>
        /// Name a package that a vessel publishes there, or change one.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package, or null for a new one.</param>
        /// <param name="vessels">Vessels.</param>
        /// <param name="saved">Called with the stored registry, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> or <paramref name="vessels"/> is null.</exception>
        public FormModal Package(PackageRegistry registry, RegistryPackage? package, IReadOnlyDictionary<string, string> vessels, Action<PackageRegistry>? saved = null)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(vessels);
            RegistryPackage now = package ?? new RegistryPackage { RegistryId = registry.Id };
            FormFields fields = new FormFields(_Context);
            SelectField<string> vessel = fields.Choose("Vessel", now.VesselId, vessels.OrderBy(v => v.Value, StringComparer.OrdinalIgnoreCase).Select(v => new SelectOption<string>(v.Key, v.Value)));
            InputField name = fields.Line("Package", now.Package, null, "My.Library");
            InputField pattern = fields.Line("Files to publish", now.ArtifactPattern, "A pattern in the output of the build.", "*.nupkg");
            InputField publish = fields.Line("Publish command (optional)", now.PublishCommand, "Empty: the usual one of this kind of registry.");
            InputField install = fields.Line("Install command (optional)", now.InstallCommand, "Armada installs the published version with it, to see that it works.");
            InputField withdraw = fields.Line("Withdraw command (optional)", now.WithdrawCommand);
            PackageRegistry? stored = null;
            FormModal modal = fields.Dialog(package == null ? "Add a package" : "Change the package", "Save", registry.Name);
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrEmpty(vessel.Value)) return "Choose the vessel that publishes it.";
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter the name of the package.";
                PackageRegistry wanted = Copy(registry);
                if (package != null) wanted.Packages.RemoveAll(p => p.VesselId == package.VesselId && p.Package == package.Package);
                wanted.Packages.Add(new RegistryPackage
                {
                    RegistryId = registry.Id,
                    VesselId = vessel.Value!,
                    Package = name.Value.Trim(),
                    ArtifactPattern = EntityUi.Blank(pattern.Value) ?? "*",
                    PublishCommand = EntityUi.Blank(publish.Value),
                    InstallCommand = EntityUi.Blank(install.Value),
                    WithdrawCommand = EntityUi.Blank(withdraw.Value),
                    Platforms = now.Platforms
                });
                stored = await _Context.Client.Registries.UpdateAsync(registry.Id, wanted).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result => Stored(result, stored, saved));
            return modal;
        }

        /// <summary>
        /// Take a package off a registry after a yes. What is published stays.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="package">Package.</param>
        /// <param name="saved">Called with the stored registry, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> or <paramref name="package"/> is null.</exception>
        public ConfirmDialog RemovePackage(PackageRegistry registry, RegistryPackage package, Action<PackageRegistry>? saved = null)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(package);
            PackageRegistry wanted = Copy(registry);
            wanted.Packages.RemoveAll(p => p.VesselId == package.VesselId && p.Package == package.Package);
            ConfirmDialog confirm = _Context.Confirm("Remove this package?", _Context.Loc.T("Armada publishes {{package}} to {{registry}} no more. What is published there stays.", LocalizationArgs.Of("package", package.Package, "registry", registry.Name)), () =>
                ScreenOps.Run(_Context, () => _Context.Client.Registries.UpdateAsync(registry.Id, wanted), stored => Stored(true, stored, saved), "The change could not be saved."), "Remove");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Remove a registry after a yes. What is published there stays, and so does the key.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <param name="removed">Called after it is removed, or null.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> is null.</exception>
        public ConfirmDialog Remove(PackageRegistry registry, Action? removed = null)
        {
            ArgumentNullException.ThrowIfNull(registry);
            ConfirmDialog confirm = _Context.Confirm("Remove this registry?", _Context.Loc.T("No release publishes to {{registry}} any more. What is published there stays, and its key stays in the Vault.", LocalizationArgs.Of("registry", registry.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.Registries.DeleteAsync(registry.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The registry is removed.");
                    removed?.Invoke();
                }, "The registry could not be removed."), "Remove");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Ask the registry whether it has a version. It changes nothing there.
        /// </summary>
        /// <param name="registry">Registry.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="registry"/> is null.</exception>
        public FormModal Probe(PackageRegistry registry)
        {
            ArgumentNullException.ThrowIfNull(registry);
            FormFields fields = new FormFields(_Context);
            InputField package = fields.Line("Package", registry.Packages.FirstOrDefault()?.Package, null, "My.Library");
            InputField version = fields.Line("Version", "", null, "1.4.0");
            RegistryProbeResult? answer = null;
            FormModal modal = fields.Dialog("Ask about a version", "Ask", registry.Name + "\n" + _Context.Loc.T("Armada asks the registry what it has. This changes nothing there."));
            if (registry.Packages.Count > 0) fields.Form.Scope.Focus(version);
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(package.Value)) return "Enter the name of the package.";
                if (String.IsNullOrWhiteSpace(version.Value)) return "Enter the version.";
                answer = await _Context.Client.Registries.ProbeAsync(registry.Id, new RegistryProbeRequest { Package = package.Value.Trim(), Version = version.Value.Trim() }).ConfigureAwait(false);
                return answer == null ? "The registry gave no clear answer. Try again later." : null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok && answer != null) Show(registry, answer);
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private static PackageRegistry Copy(PackageRegistry registry)
        {
            return new PackageRegistry
            {
                Id = registry.Id, Name = registry.Name, Kind = registry.Kind, Url = registry.Url, PublishUrl = registry.PublishUrl, KeyPageUrl = registry.KeyPageUrl, SecretId = registry.SecretId, KeyReach = registry.KeyReach,
                Brokered = registry.Brokered, Enabled = registry.Enabled, Packages = registry.Packages.ToList()
            };
        }

        private List<SelectOption<string>> KeyOptions(List<Secret> secrets, PackageRegistry now)
        {
            List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", _Context.Loc.T("No key")) };
            options.AddRange(secrets.Where(s => s.Kind == SecretKindEnum.RegistryKey).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).Select(s => new SelectOption<string>(s.Id, s.Name, s.Description ?? "")));
            if (!String.IsNullOrEmpty(now.SecretId) && options.All(o => o.Value != now.SecretId)) options.Add(new SelectOption<string>(now.SecretId, now.Key?.SecretName ?? now.SecretId));
            return options;
        }

        private void Stored(object? result, PackageRegistry? stored, Action<PackageRegistry>? saved)
        {
            if (!(result is bool ok) || !ok) return;
            ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
            if (stored != null) saved?.Invoke(stored);
        }

        private void Show(PackageRegistry registry, RegistryProbeResult answer)
        {
            LinkDetailView view = new LinkDetailView();
            StatusSeverityEnum severity = answer.State == RegistryVersionStateEnum.Present ? StatusSeverityEnum.Success : answer.State == RegistryVersionStateEnum.Absent ? StatusSeverityEnum.Info : StatusSeverityEnum.Warning;
            view.Row("Answer", _Context.Loc.T(PublishingText.Answer(answer.State)), PublishingText.Style(severity));
            view.Row("Registry", registry.Name);
            view.Row("Package", answer.Package);
            view.Row("Version", answer.Version);
            if (answer.PackageExists.HasValue) view.Row("The package", _Context.Loc.T(answer.PackageExists.Value ? "It is known there." : "Its name is not known there yet."));
            if (answer.RemovedForever) view.Row("The number", _Context.Loc.T("It was deleted, and the number cannot be used again."), t => t.Warning);
            if (!String.IsNullOrEmpty(answer.Digest)) view.Row("Digest", answer.Digest, t => t.Code);
            foreach (RegistryFile file in answer.Files) view.Row("File", file.Name);
            view.Row("Asked with the key", _Context.Loc.T(answer.UsedCredential ? "Yes" : "No"));
            if (!String.IsNullOrEmpty(answer.Message)) view.Row("What the registry said", answer.Message);
            view.Row("Asked", EntityUi.Date(_Context, answer.CheckedUtc));
            ScreenOps.ShowViewer(_Context, answer.Package + " " + answer.Version, view, _Context.Loc.T(PublishingText.Answer(answer.State)), "Answer");
        }

        #endregion
    }
}
