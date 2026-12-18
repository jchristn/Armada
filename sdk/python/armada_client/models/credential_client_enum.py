from ..enums import OpenStrEnum


class CredentialClientEnum(OpenStrEnum):
    CLI = "Cli"
    DASHBOARD = "Dashboard"
    HARBOR = "Harbor"
    MOBILE = "Mobile"
    TUI = "Tui"
    UNKNOWN = "Unknown"
    VS_CODE = "VSCode"
