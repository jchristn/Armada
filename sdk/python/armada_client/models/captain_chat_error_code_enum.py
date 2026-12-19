from ..enums import OpenStrEnum


class CaptainChatErrorCodeEnum(OpenStrEnum):
    CONTEXT_WINDOW_TOO_SMALL = "ContextWindowTooSmall"
    HARBOR_LAUNCH_FAILED = "HarborLaunchFailed"
    HARBOR_REQUIRED = "HarborRequired"
    RUNTIME_NOT_INSTALLED = "RuntimeNotInstalled"
