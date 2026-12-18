from ..enums import OpenStrEnum


class PostIncidentsEnumerateStatus(OpenStrEnum):
    CLOSED = "Closed"
    MITIGATED = "Mitigated"
    MONITORING = "Monitoring"
    OPEN = "Open"
    ROLLEDBACK = "RolledBack"
