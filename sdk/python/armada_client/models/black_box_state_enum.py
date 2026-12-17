from ..enums import OpenStrEnum


class BlackBoxStateEnum(OpenStrEnum):
    ANALYZED = "Analyzed"
    CAPTURED = "Captured"
    DELETING = "Deleting"
    ENRICHED = "Enriched"
    ENRICHMENT_FAILED = "EnrichmentFailed"
    OBJECT_MISSING = "ObjectMissing"
    UNKNOWN = "Unknown"
