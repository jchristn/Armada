from ..enums import OpenStrEnum


class VesselHealthCriterionEnum(OpenStrEnum):
    ARMADA_READINESS = "ArmadaReadiness"
    BRANCHES = "Branches"
    COMMIT_RECENCY = "CommitRecency"
    CONTINUOUS_INTEGRATION = "ContinuousIntegration"
    DEPENDENCIES = "Dependencies"
    GIT_DIVERGENCE = "GitDivergence"
    MISSION_OUTCOMES = "MissionOutcomes"
    OVERALL = "Overall"
    TEST_INFRASTRUCTURE = "TestInfrastructure"
    VULNERABILITIES = "Vulnerabilities"
    WORKING_TREE = "WorkingTree"
