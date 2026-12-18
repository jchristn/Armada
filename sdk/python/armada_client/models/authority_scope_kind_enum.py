from ..enums import OpenStrEnum


class AuthorityScopeKindEnum(OpenStrEnum):
    ACCOUNT = "Account"
    CAPTAIN = "Captain"
    CHANNEL = "Channel"
    DUTY = "Duty"
    FLEET = "Fleet"
    LANDING_MODE = "LandingMode"
    LOGIN = "Login"
    MODEL = "Model"
    PIPELINE = "Pipeline"
    REGISTRY = "Registry"
    REMOTE_EMPLOYEE = "RemoteEmployee"
    RETUNE_CLASS = "RetuneClass"
    RUNTIME = "Runtime"
    SUBTREE = "Subtree"
    TIER = "Tier"
    TOOL = "Tool"
    TOOL_SERVER = "ToolServer"
    VESSEL = "Vessel"
    VISIBILITY = "Visibility"
    WORKSPACE_KIND = "WorkspaceKind"
