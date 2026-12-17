from ..enums import OpenStrEnum


class VesselHealthSortEnum(OpenStrEnum):
    AHEAD_OF_DEFAULT = "AheadOfDefault"
    BEHIND_DEFAULT = "BehindDefault"
    BRANCH_COUNT = "BranchCount"
    CI_STATUS = "CiStatus"
    DEPENDENCY_STATUS = "DependencyStatus"
    DIVERGENCE = "Divergence"
    EVALUATED_UTC = "EvaluatedUtc"
    FLEET_NAME = "FleetName"
    IS_DIRTY = "IsDirty"
    LAST_COMMIT_UTC = "LastCommitUtc"
    OUTDATED_COUNT = "OutdatedCount"
    OUTDATED_MAJOR_COUNT = "OutdatedMajorCount"
    OVERALL_STATUS = "OverallStatus"
    STALE_BRANCH_COUNT = "StaleBranchCount"
    TEST_INFRA_STATUS = "TestInfraStatus"
    VESSEL_NAME = "VesselName"
    VULNERABLE_COUNT = "VulnerableCount"
