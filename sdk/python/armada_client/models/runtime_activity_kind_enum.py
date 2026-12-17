from ..enums import OpenStrEnum


class RuntimeActivityKindEnum(OpenStrEnum):
    TEXT = "Text"
    THINKING = "Thinking"
    TOOL_CALL = "ToolCall"
