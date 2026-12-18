from ..enums import OpenStrEnum


class PostRunbooksEnumerateDefaultCheckType(OpenStrEnum):
    ABBREVIATEDUNITTEST = "AbbreviatedUnitTest"
    BUILD = "Build"
    CHANGELOG = "Changelog"
    CUSTOM = "Custom"
    DEPLOY = "Deploy"
    DEPLOYMENTVERIFICATION = "DeploymentVerification"
    E2ETEST = "E2ETest"
    HEALTHCHECK = "HealthCheck"
    INTEGRATIONTEST = "IntegrationTest"
    LINT = "Lint"
    MIGRATION = "Migration"
    PACKAGE = "Package"
    PERFORMANCE = "Performance"
    PUBLISHARTIFACT = "PublishArtifact"
    RELEASEVERSIONING = "ReleaseVersioning"
    ROLLBACK = "Rollback"
    ROLLBACKVERIFICATION = "RollbackVerification"
    SECURITYSCAN = "SecurityScan"
    SMOKETEST = "SmokeTest"
    UNITTEST = "UnitTest"
