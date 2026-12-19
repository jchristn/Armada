from ..enums import OpenStrEnum


class FindingStateEnum(OpenStrEnum):
    ANSWERED = "Answered"
    CLOSED = "Closed"
    DISPUTED = "Disputed"
    OPEN = "Open"
    REOPENED = "Reopened"
