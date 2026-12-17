from ..enums import OpenStrEnum


class CliPermissionDecisionSourceEnum(OpenStrEnum):
    ALLOW_RULE = "AllowRule"
    APPROVER = "Approver"
    CANCELLED = "Cancelled"
    CONVERSATION_BYPASS = "ConversationBypass"
    DELIVERY_FAILED = "DeliveryFailed"
    DENY_RULE = "DenyRule"
    TIMEOUT = "Timeout"
