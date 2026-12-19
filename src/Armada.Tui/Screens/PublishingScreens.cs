namespace Armada.Tui.Screens
{
    using System;
    using Armada.Tui.Screens.Publishing;

    /// <summary>
    /// Registers the Vault sections, the registries and chat with the screen factory.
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
            screens.Register("ChatConnectionsScreen", (m, c) => new ChatSetup.ChatConnectionsScreen(m, c));
            screens.Register("ChatConnectionScreen", (m, c) => new ChatSetup.ChatConnectionScreen(m, c));
            screens.Register("RegistriesScreen", (m, c) => new RegistriesScreen(m, c));
            screens.Register("RegistryScreen", (m, c) => new RegistryScreen(m, c));
        }
    }
}
