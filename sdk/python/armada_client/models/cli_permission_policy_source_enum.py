from ..enums import OpenStrEnum


class CliPermissionPolicySourceEnum(OpenStrEnum):
    CAPTAIN = "Captain"
    CONVERSATION = "Conversation"
    DENY_RULE = "DenyRule"
    EMPLOYEE = "Employee"
    RUN_APPROVAL = "RunApproval"
    SERVER_DEFAULT = "ServerDefault"
