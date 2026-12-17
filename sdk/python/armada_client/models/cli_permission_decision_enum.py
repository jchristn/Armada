from ..enums import OpenStrEnum


class CliPermissionDecisionEnum(OpenStrEnum):
    ALLOW_AND_REMEMBER = "AllowAndRemember"
    ALLOW_FOR_CONVERSATION = "AllowForConversation"
    ALLOW_ONCE = "AllowOnce"
    DENY = "Deny"
