namespace Armada.Core.Services.Publishing
{
    /// <summary>
    /// One service of a compose file. With both an image and a build it names the image this repository builds.
    /// </summary>
    internal sealed class ComposeService
    {
        public string? Image { get; set; } = null;

        // A path or a table of options; only whether it is there matters.
        public object? Build { get; set; } = null;
    }
}
