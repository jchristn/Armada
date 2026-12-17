from ..enums import OpenStrEnum


class CliPermissionFallbackReasonEnum(OpenStrEnum):
    NO_SESSION_TOKEN = "NoSessionToken"
    REMOTE_HARBOR = "RemoteHarbor"
    RUNTIME_UNSUPPORTED = "RuntimeUnsupported"
