namespace Armada.Tui.Screens
{
    using System;
    using Armada.Tui.Screens.Publishing;

    /// <summary>
    /// Registers the Vault sections and the registries with the screen factory.
    /// </summary>
    public static class PublishingScreens
    {
        /// <summary>
        /// Register each screen.
        /// </summary>
        /// <param name="screens">Screen factory.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screens"/> is null.</exception>
        public static void Register(ScreenFactory screens)
        {
            ArgumentNullException.ThrowIfNull(screens);
            screens.Register("VaultSectionsScreen", (m, c) => new VaultSectionsScreen(m, c));
            screens.Register("RegistriesScreen", (m, c) => new RegistriesScreen(m, c));
            screens.Register("RegistryScreen", (m, c) => new RegistryScreen(m, c));
        }
    }
}
