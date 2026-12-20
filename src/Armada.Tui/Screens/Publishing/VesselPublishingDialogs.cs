namespace Armada.Tui.Screens.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// How a vessel is released: the name of its tags, the files that hold its version, the changelog and the command that tries the published package.
    /// </summary>
    public class VesselPublishingDialogs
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
        public VesselPublishingDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the settings, then show the form.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="vesselName">Its name.</param>
        public void Open(string vesselId, string vesselName)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Releases.GetVesselSettingsAsync(vesselId), settings =>
            {
                if (settings != null) Form(vesselName, settings);
            }, "The settings could not be loaded.");
        }

        /// <summary>
        /// Change the release settings of a vessel.
        /// </summary>
        /// <param name="vesselName">Vessel.</param>
        /// <param name="settings">Settings as they are.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="settings"/> is null.</exception>
        public FormModal Form(string vesselName, VesselReleaseSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            FormFields fields = new FormFields(_Context);
            InputField tag = fields.Line("Name of a tag", settings.TagPattern, "{version} stands for the number.");
            TextAreaField places = fields.Area("Where the version is written", String.Join("\n", settings.Locations.Select(l => l.Path + " = " + l.Pattern)), 4, "One on a line: file = pattern. The first group of the pattern is the version.");
            InputField changelog = fields.Line("Changelog (optional)", settings.ChangelogPath, null, "CHANGELOG.md");
            InputField smoke = fields.Line("Command that tries the published package (optional)", settings.SmokeCommand);
            ToggleField guard = fields.Toggle("Only a release changes the version", settings.GuardVersions, "Other missions that change it are refused.");
            FormModal modal = fields.Dialog("Release settings", "Save", vesselName);
            modal.SubmitAsync = async () =>
            {
                if (!tag.Value.Contains("{version}", StringComparison.Ordinal)) return "The name of a tag needs {version} in it.";
                List<VersionLocation> locations = new List<VersionLocation>();
                foreach (string line in places.Value.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0))
                {
                    int cut = line.IndexOf(" = ", StringComparison.Ordinal);
                    if (cut <= 0) return _Context.Loc.T("Write this line as file = pattern: {{line}}", LocalizationArgs.Of("line", line));
                    string path = line.Substring(0, cut).Trim();
                    locations.Add(new VersionLocation { VesselId = settings.VesselId, Ordinal = locations.Count, Path = path, Pattern = line.Substring(cut + 3).Trim(), Description = settings.Locations.FirstOrDefault(l => l.Path == path)?.Description });
                }

                await _Context.Client.Releases.UpdateVesselSettingsAsync(settings.VesselId, new VesselReleaseSettings
                {
                    VesselId = settings.VesselId, TenantId = settings.TenantId, TagPattern = tag.Value.Trim(), SmokeCommand = EntityUi.Blank(smoke.Value), ChangelogPath = EntityUi.Blank(changelog.Value), GuardVersions = guard.Value, Locations = locations
                }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
            });
            return modal;
        }

        #endregion
    }
}
