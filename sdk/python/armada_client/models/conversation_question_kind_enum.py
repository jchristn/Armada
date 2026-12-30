from ..enums import OpenStrEnum


class ConversationQuestionKindEnum(OpenStrEnum):
    MULTI_CHOICE = "MultiChoice"
    OPEN_TEXT = "OpenText"
    SINGLE_CHOICE = "SingleChoice"
    YES_NO = "YesNo"
