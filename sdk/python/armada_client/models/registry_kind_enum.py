from ..enums import OpenStrEnum


class RegistryKindEnum(OpenStrEnum):
    GIT_HUB_RELEASES = "GitHubReleases"
    NPM = "Npm"
    NU_GET = "NuGet"
    OCI = "Oci"
    OPEN_VSX = "OpenVsx"
    PY_PI = "PyPi"
    VS_CODE_MARKETPLACE = "VsCodeMarketplace"
