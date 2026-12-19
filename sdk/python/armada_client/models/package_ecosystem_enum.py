from ..enums import OpenStrEnum


class PackageEcosystemEnum(OpenStrEnum):
    CONTAINER_IMAGE = "ContainerImage"
    NPM = "Npm"
    NU_GET = "NuGet"
    PY_PI = "PyPi"
