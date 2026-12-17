from ..enums import OpenStrEnum


class CaptainChatErrorCodeEnum(OpenStrEnum):
    HARBOR_LAUNCH_FAILED = "HarborLaunchFailed"
    HARBOR_REQUIRED = "HarborRequired"
    RUNTIME_NOT_INSTALLED = "RuntimeNotInstalled"
