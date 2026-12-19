from ..enums import OpenStrEnum


class PostEmployeesByIdInboxEnumerateKind(OpenStrEnum):
    ASSIGNMENT = "Assignment"
    COMPLETIONNOTICE = "CompletionNotice"
    CONSULTTICKET = "ConsultTicket"
    ESCALATION = "Escalation"
    ESCALATIONANSWER = "EscalationAnswer"
    FINDINGNOTICE = "FindingNotice"
    MESSAGE = "Message"
    NOTE = "Note"
