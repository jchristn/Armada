from ..enums import OpenStrEnum


class ModelEndpointAuthTypeEnum(OpenStrEnum):
    BASIC = "Basic"
    BEARER = "Bearer"
    HEADER = "Header"
    NONE = "None"
    PROVIDER_DEFAULT = "ProviderDefault"
    QUERY_PARAMETER = "QueryParameter"
