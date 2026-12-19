from ..enums import OpenStrEnum


class SecretGranteeKindEnum(OpenStrEnum):
    EMPLOYEE = "Employee"
    TOOL_SERVER = "ToolServer"
    WORKFLOW_PROFILE = "WorkflowProfile"
