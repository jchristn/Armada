from ..enums import OpenStrEnum


class CheckRunTypeEnum(OpenStrEnum):
    ABBREVIATED_UNIT_TEST = "AbbreviatedUnitTest"
    BUILD = "Build"
    CHANGELOG = "Changelog"
    CUSTOM = "Custom"
    DEPLOY = "Deploy"
    DEPLOYMENT_VERIFICATION = "DeploymentVerification"
    E2_E_TEST = "E2ETest"
    HEALTH_CHECK = "HealthCheck"
    INTEGRATION_TEST = "IntegrationTest"
    LINT = "Lint"
    MIGRATION = "Migration"
    PACKAGE = "Package"
    PERFORMANCE = "Performance"
    PUBLISH_ARTIFACT = "PublishArtifact"
    RELEASE_VERSIONING = "ReleaseVersioning"
    ROLLBACK = "Rollback"
    ROLLBACK_VERIFICATION = "RollbackVerification"
    SECURITY_SCAN = "SecurityScan"
    SMOKE_TEST = "SmokeTest"
    UNIT_TEST = "UnitTest"
