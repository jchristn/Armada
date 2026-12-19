from ..enums import OpenStrEnum


class ReleaseConditionEnum(OpenStrEnum):
    APPROVED_VERSION = "ApprovedVersion"
    ARTIFACT_HASHES = "ArtifactHashes"
    COMMAND_POLICY = "CommandPolicy"
    NOT_DRY_RUN = "NotDryRun"
    PUBLISHING_HOST = "PublishingHost"
    PUBLISH_AUTHORITY = "PublishAuthority"
    PUBLISH_INTENT = "PublishIntent"
    REGISTRY_GRANT = "RegistryGrant"
    REGISTRY_USABLE = "RegistryUsable"
    SEPARATE_EMPLOYEES = "SeparateEmployees"
    VERIFY_PASS = "VerifyPass"
