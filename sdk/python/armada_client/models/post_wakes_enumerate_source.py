from ..enums import OpenStrEnum


class PostWakesEnumerateSource(OpenStrEnum):
    ESCALATIONANSWER = "EscalationAnswer"
    EVENT = "Event"
    FINISHEDWORK = "FinishedWork"
    GITHUB = "GitHub"
    MANUAL = "Manual"
    MESSAGE = "Message"
    SCHEDULE = "Schedule"
    TASK = "Task"
    WEBHOOK = "Webhook"
