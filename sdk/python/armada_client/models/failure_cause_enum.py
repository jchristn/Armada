from ..enums import OpenStrEnum


class FailureCauseEnum(OpenStrEnum):
    CAPABILITY = "Capability"
    CONTEXT = "Context"
    INSTRUCTION_FOLLOWING = "InstructionFollowing"
    MIXED = "Mixed"
    NONE = "None"
    NOT_THE_MODEL = "NotTheModel"
    OWNERSHIP_VIOLATION = "OwnershipViolation"
    PROTOCOL = "Protocol"
    TOOL_USE = "ToolUse"
    UNKNOWN = "Unknown"
