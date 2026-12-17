from ..enums import OpenStrEnum


class RuntimeLoginModeEnum(OpenStrEnum):
    API_KEY = "ApiKey"
    CONFIG_DIRECTORY = "ConfigDirectory"
    HOST_DEFAULT = "HostDefault"
