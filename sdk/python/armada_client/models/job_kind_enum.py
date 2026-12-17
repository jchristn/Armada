from ..enums import OpenStrEnum


class JobKindEnum(OpenStrEnum):
    CLEANUP = "Cleanup"
    FLEET_CATEGORIZATION = "FleetCategorization"
    GENERIC = "Generic"
    REPORT = "Report"
    SYNC = "Sync"
    USAGE_PROBE = "UsageProbe"
    VESSEL_DISCOVERY = "VesselDiscovery"
    VESSEL_IMPORT = "VesselImport"
