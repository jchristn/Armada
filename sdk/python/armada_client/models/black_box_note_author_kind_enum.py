from ..enums import OpenStrEnum


class BlackBoxNoteAuthorKindEnum(OpenStrEnum):
    AGENT = "Agent"
    ASK_ARMADA = "AskArmada"
    OPERATOR = "Operator"
    SYSTEM = "System"
    UNKNOWN = "Unknown"
