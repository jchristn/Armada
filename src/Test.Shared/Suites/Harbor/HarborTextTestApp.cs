namespace Test.Shared.Suites.Harbor
{
    using Avalonia;
    using Avalonia.Headless;

    /// <summary>
    /// The smallest Avalonia application, on the headless platform, for testing the Harbor app's translation hook.
    /// </summary>
    public sealed class HarborTextTestApp : Application
    {
        /// <summary>
        /// The builder <c>HeadlessUnitTestSession</c> starts.
        /// </summary>
        /// <returns>Builder.</returns>
        public static AppBuilder BuildAvaloniaApp()
        {
            return AppBuilder.Configure<HarborTextTestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = true });
        }
    }
}
