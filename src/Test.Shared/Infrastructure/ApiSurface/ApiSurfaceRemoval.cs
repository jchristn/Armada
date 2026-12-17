namespace Test.Shared.Infrastructure.ApiSurface
{
    using Armada.Core.Enums;

    /// <summary>
    /// A name that is in one surface and not in a later one, in the form <see cref="Armada.Core.ApiSurface.RetiredSurface"/>
    /// lists it.
    /// </summary>
    public sealed class ApiSurfaceRemoval
    {
        /// <summary>
        /// Surface kind.
        /// </summary>
        public RetiredSurfaceKindEnum Kind { get; set; } = RetiredSurfaceKindEnum.Route;

        /// <summary>
        /// Removed name.
        /// </summary>
        public string Name { get; set; } = "";
    }
}
