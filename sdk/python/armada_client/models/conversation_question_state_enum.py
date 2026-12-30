from ..enums import OpenStrEnum


class ConversationQuestionStateEnum(OpenStrEnum):
    ANSWERED = "Answered"
    DISMISSED = "Dismissed"
    OPEN = "Open"
    SUPERSEDED = "Superseded"
