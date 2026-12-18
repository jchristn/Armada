from ..enums import OpenStrEnum


class WakeSourceEnum(OpenStrEnum):
    ESCALATION_ANSWER = "EscalationAnswer"
    EVENT = "Event"
    FINISHED_WORK = "FinishedWork"
    GIT_HUB = "GitHub"
    MANUAL = "Manual"
    MESSAGE = "Message"
    SCHEDULE = "Schedule"
    TASK = "Task"
    WEBHOOK = "Webhook"
