from ..enums import OpenStrEnum


class IncidentStatusEnum(OpenStrEnum):
    CLOSED = "Closed"
    MITIGATED = "Mitigated"
    MONITORING = "Monitoring"
    OPEN = "Open"
    ROLLED_BACK = "RolledBack"
